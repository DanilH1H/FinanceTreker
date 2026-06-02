using FinTracker.Core.Enums;
using FinTracker.Core.Models;

namespace FinTracker.Tests.Core;

public class TransactionTests
{
    [Fact]
    public void Create_ValidData_Works()
    {
        var accId = Guid.NewGuid();
        var catId = Guid.NewGuid();
        var t = Transaction.Create(new DateOnly(2026, 6, 1), 500m, TransactionType.Expense, accId, catId, "Кофе");
        Assert.Equal(new DateOnly(2026, 6, 1), t.Date);
        Assert.Equal(500m, t.Amount);
        Assert.Equal(TransactionType.Expense, t.Type);
        Assert.Equal("Кофе", t.Description);
    }

    [Fact]
    public void Create_NonPositiveAmount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Transaction.Create(DateOnly.FromDateTime(DateTime.Today), 0m, TransactionType.Expense, Guid.NewGuid(), Guid.NewGuid(), ""));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Transaction.Create(DateOnly.FromDateTime(DateTime.Today), -10m, TransactionType.Expense, Guid.NewGuid(), Guid.NewGuid(), ""));
    }

    [Fact]
    public void Create_TrimsDescription()
    {
        var t = Transaction.Create(DateOnly.FromDateTime(DateTime.Today), 1m, TransactionType.Income, Guid.NewGuid(), Guid.NewGuid(), "  привет  ");
        Assert.Equal("привет", t.Description);
    }

    [Fact]
    public void Update_ChangesFields()
    {
        var t = Transaction.Create(DateOnly.FromDateTime(DateTime.Today), 1m, TransactionType.Expense, Guid.NewGuid(), Guid.NewGuid(), "a");
        t.Update(new DateOnly(2026, 1, 1), 99m, TransactionType.Income, Guid.NewGuid(), Guid.NewGuid(), "b");
        Assert.Equal(new DateOnly(2026, 1, 1), t.Date);
        Assert.Equal(99m, t.Amount);
        Assert.Equal(TransactionType.Income, t.Type);
        Assert.Equal("b", t.Description);
    }
}
