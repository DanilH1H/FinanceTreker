using FinTracker.Core.Enums;
using FinTracker.Core.Models;
using FinTracker.Core.Services;

namespace FinTracker.Tests.Core;

public class AnalyticsServiceTests
{
    private readonly AnalyticsService _svc = new();

    private (Account acc, Category inc, Category exp) Seed()
    {
        return (
            TestFactory.NewAccount("Основной", AccountType.DebitCard, 1000m),
            TestFactory.NewCategory("Зарплата", CategoryType.Income, "#43A047"),
            TestFactory.NewCategory("Продукты", CategoryType.Expense, "#E53935")
        );
    }

    [Fact]
    public void Summarize_FiltersByDate_AndSums()
    {
        var (acc, inc, exp) = Seed();
        var tx = new List<Transaction>
        {
            TestFactory.NewTx(new DateOnly(2026, 5, 30), 100m, TransactionType.Income, acc, inc),
            TestFactory.NewTx(new DateOnly(2026, 6, 1), 50m, TransactionType.Expense, acc, exp),
            TestFactory.NewTx(new DateOnly(2026, 6, 5), 30m, TransactionType.Expense, acc, exp),
            TestFactory.NewTx(new DateOnly(2026, 6, 10), 200m, TransactionType.Income, acc, inc),
        };

        var summary = _svc.Summarize(tx, new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30));
        Assert.Equal(200m, summary.TotalIncome);
        Assert.Equal(80m, summary.TotalExpense);
        Assert.Equal(120m, summary.NetChange);
        Assert.Equal(3, summary.TransactionCount);
    }

    [Fact]
    public void Summarize_Empty_ReturnsZeros()
    {
        var s = _svc.Summarize(Array.Empty<Transaction>(), new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30));
        Assert.Equal(0m, s.TotalIncome);
        Assert.Equal(0m, s.TotalExpense);
        Assert.Equal(0, s.TransactionCount);
    }

    [Fact]
    public void GroupByCategory_AggregatesCorrectly_OrderedByAmount()
    {
        var (acc, inc, exp) = Seed();
        var food = TestFactory.NewCategory("Кафе", CategoryType.Expense, "#FF9800");
        var tx = new List<Transaction>
        {
            TestFactory.NewTx(new DateOnly(2026, 6, 1), 100m, TransactionType.Expense, acc, exp),
            TestFactory.NewTx(new DateOnly(2026, 6, 2), 200m, TransactionType.Expense, acc, exp),
            TestFactory.NewTx(new DateOnly(2026, 6, 3), 50m, TransactionType.Expense, acc, food),
        };

        var groups = _svc.GroupByCategory(tx, new[] { exp, food }, TransactionType.Expense);
        Assert.Equal(2, groups.Count);
        Assert.Equal("Продукты", groups[0].CategoryName);
        Assert.Equal(300m, groups[0].Amount);
        Assert.Equal(2, groups[0].Count);
        Assert.Equal("Кафе", groups[1].CategoryName);
        Assert.Equal(50m, groups[1].Amount);
    }

    [Fact]
    public void GroupByCategory_MissingCategory_FallsBack()
    {
        var (acc, _, exp) = Seed();
        var orphanCatId = Guid.NewGuid();
        var tx = new List<Transaction>
        {
            TestFactory.NewTx(new DateOnly(2026, 6, 1), 100m, TransactionType.Expense, acc, exp)
        };
        // Replace the categoryId via Update? No - tx.CategoryId is set at creation.
        // Instead, create a tx with unknown category id:
        var tx2 = Transaction.Create(new DateOnly(2026, 6, 2), 50m, TransactionType.Expense, acc.Id, orphanCatId, "");
        tx.Add(tx2);

        var groups = _svc.GroupByCategory(tx, new[] { exp }, TransactionType.Expense);
        Assert.Contains(groups, g => g.CategoryName == "Без категории" && g.Amount == 50m);
    }

    [Fact]
    public void GroupByDay_FillsGaps()
    {
        var (acc, inc, exp) = Seed();
        var tx = new List<Transaction>
        {
            TestFactory.NewTx(new DateOnly(2026, 6, 1), 100m, TransactionType.Expense, acc, exp),
            TestFactory.NewTx(new DateOnly(2026, 6, 3), 50m, TransactionType.Income, acc, inc),
        };
        var days = _svc.GroupByDay(tx, new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 5));
        Assert.Equal(5, days.Count);
        Assert.Equal(100m, days[0].Expense);
        Assert.Equal(0m, days[1].Income);
        Assert.Equal(50m, days[2].Income);
    }

    [Fact]
    public void GroupByMonth_Last6Months_Has6Buckets()
    {
        var (acc, inc, exp) = Seed();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var list = new List<Transaction>
        {
            TestFactory.NewTx(today, 100m, TransactionType.Income, acc, inc)
        };
        var months = _svc.GroupByMonth(list, 6);
        Assert.Equal(6, months.Count);
    }

    [Fact]
    public void ComputeAccountBalances_IncludesOpeningAndDeltas()
    {
        var (acc, inc, exp) = Seed();
        var acc2 = TestFactory.NewAccount("Наличные", AccountType.Cash, 500m);
        var tx = new List<Transaction>
        {
            TestFactory.NewTx(new DateOnly(2026, 6, 1), 200m, TransactionType.Income, acc, inc),
            TestFactory.NewTx(new DateOnly(2026, 6, 2), 50m, TransactionType.Expense, acc, exp),
            TestFactory.NewTx(new DateOnly(2026, 6, 3), 30m, TransactionType.Expense, acc2, exp)
        };
        var balances = _svc.ComputeAccountBalances(new[] { acc, acc2 }, tx);
        Assert.Equal(2, balances.Count);
        var acc1Bal = balances.First(b => b.AccountId == acc.Id);
        Assert.Equal(1000m + 200m - 50m, acc1Bal.Balance);
        var acc2Bal = balances.First(b => b.AccountId == acc2.Id);
        Assert.Equal(500m - 30m, acc2Bal.Balance);
    }

    [Fact]
    public void ComputeAccountBalances_ExcludesArchived()
    {
        var (acc, inc, _) = Seed();
        acc.Archive();
        var balances = _svc.ComputeAccountBalances(new[] { acc }, Array.Empty<Transaction>());
        Assert.Empty(balances);
    }
}
