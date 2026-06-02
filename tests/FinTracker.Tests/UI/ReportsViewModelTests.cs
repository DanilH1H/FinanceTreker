using FinTracker.Core.Enums;
using FinTracker.Core.Interfaces;
using FinTracker.Core.Services;
using FinTracker.UI.ViewModels;

namespace FinTracker.Tests.UI;

public class ReportsViewModelTests
{
    [Fact]
    public void UpdateData_PopulatesPieSeries()
    {
        var analytics = new AnalyticsService();
        var dateTime = new FixedDateTimeProvider(new DateOnly(2026, 6, 15));
        var vm = new ReportsViewModel(analytics, dateTime);

        var acc = TestFactory.NewAccount();
        var exp = TestFactory.NewCategory("Еда", CategoryType.Expense, "#E53935");
        var tx = TestFactory.NewTx(new DateOnly(2026, 6, 5), 100m, TransactionType.Expense, acc, exp);

        vm.UpdateData(new[] { tx }, new[] { exp });
        Assert.Single(vm.CategorySeries);
    }

    [Fact]
    public void SetThisMonth_SetsCurrentMonthRange()
    {
        var analytics = new AnalyticsService();
        var dateTime = new FixedDateTimeProvider(new DateOnly(2026, 6, 15));
        var vm = new ReportsViewModel(analytics, dateTime);

        vm.SetThisMonthCommand.Execute(null);
        Assert.Equal(new DateOnly(2026, 6, 1), vm.From);
        Assert.Equal(new DateOnly(2026, 6, 15), vm.To);
    }

    [Fact]
    public void SetLastMonth_SetsPreviousMonthRange()
    {
        var analytics = new AnalyticsService();
        var dateTime = new FixedDateTimeProvider(new DateOnly(2026, 6, 15));
        var vm = new ReportsViewModel(analytics, dateTime);

        vm.SetLastMonthCommand.Execute(null);
        Assert.Equal(new DateOnly(2026, 5, 1), vm.From);
        Assert.Equal(new DateOnly(2026, 5, 31), vm.To);
    }

    [Fact]
    public void PieType_ToggleRefillsSeries()
    {
        var analytics = new AnalyticsService();
        var dateTime = new FixedDateTimeProvider(new DateOnly(2026, 6, 15));
        var vm = new ReportsViewModel(analytics, dateTime);

        var acc = TestFactory.NewAccount();
        var exp = TestFactory.NewCategory("Еда", CategoryType.Expense);
        var inc = TestFactory.NewCategory("Зарплата", CategoryType.Income);
        var t1 = TestFactory.NewTx(new DateOnly(2026, 6, 5), 100m, TransactionType.Expense, acc, exp);
        var t2 = TestFactory.NewTx(new DateOnly(2026, 6, 6), 500m, TransactionType.Income, acc, inc);

        vm.UpdateData(new[] { t1, t2 }, new[] { exp, inc });
        Assert.Single(vm.CategorySeries);

        vm.PieType = CategoryType.Income;
        Assert.Single(vm.CategorySeries);
    }
}

internal sealed class FixedDateTimeProvider : IDateTimeProvider
{
    public FixedDateTimeProvider(DateOnly today) { Today = today; }
    public DateOnly Today { get; }
    public DateTime Now => Today.ToDateTime(TimeOnly.MinValue);
}
