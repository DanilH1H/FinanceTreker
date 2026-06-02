using FinTracker.Core.Enums;
using FinTracker.Core.Models;

namespace FinTracker.Tests.Core;

public class AccountTests
{
    [Fact]
    public void Create_ValidData_AssignsIdAndDefaults()
    {
        var acc = Account.Create("Карта", AccountType.DebitCard, 1000m, "RUB", "#1976D2");

        Assert.NotEqual(Guid.Empty, acc.Id);
        Assert.Equal("Карта", acc.Name);
        Assert.Equal(AccountType.DebitCard, acc.Type);
        Assert.Equal(1000m, acc.OpeningBalance);
        Assert.Equal("RUB", acc.Currency);
        Assert.Equal("#1976D2", acc.Color);
        Assert.False(acc.IsArchived);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => Account.Create(name, AccountType.Cash, 0m, "RUB", "#000000"));
    }

    [Fact]
    public void Create_NegativeBalance_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Account.Create("X", AccountType.Cash, -1m, "RUB", "#000000"));
    }

    [Fact]
    public void Create_BadColor_Throws()
    {
        Assert.Throws<ArgumentException>(() => Account.Create("X", AccountType.Cash, 0m, "RUB", "red"));
    }

    [Fact]
    public void Create_EmptyColor_DefaultsToBlue()
    {
        var acc = Account.Create("X", AccountType.Cash, 0m, "RUB", "");
        Assert.Equal("#1976D2", acc.Color);
    }

    [Fact]
    public void Archive_Unarchive_TogglesFlag()
    {
        var acc = Account.Create("X", AccountType.Cash, 0m, "RUB", "#000000");
        Assert.False(acc.IsArchived);
        acc.Archive();
        Assert.True(acc.IsArchived);
        acc.Unarchive();
        Assert.False(acc.IsArchived);
    }

    [Fact]
    public void Update_ChangesName()
    {
        var acc = Account.Create("Old", AccountType.Cash, 0m, "RUB", "#000000");
        acc.Update("New", AccountType.DebitCard, "#FF0000", "USD");
        Assert.Equal("New", acc.Name);
        Assert.Equal(AccountType.DebitCard, acc.Type);
        Assert.Equal("#FF0000", acc.Color);
        Assert.Equal("USD", acc.Currency);
    }
}
