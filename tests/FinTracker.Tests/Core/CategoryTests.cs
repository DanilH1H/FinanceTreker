using FinTracker.Core.Enums;
using FinTracker.Core.Models;

namespace FinTracker.Tests.Core;

public class CategoryTests
{
    [Fact]
    public void Create_ValidData_Works()
    {
        var c = Category.Create("Продукты", CategoryType.Expense, "#E53935");
        Assert.Equal("Продукты", c.Name);
        Assert.Equal(CategoryType.Expense, c.Type);
        Assert.Equal("#E53935", c.Color);
        Assert.False(c.IsArchived);
    }

    [Fact]
    public void Create_BlankName_Throws()
    {
        Assert.Throws<ArgumentException>(() => Category.Create("", CategoryType.Expense, "#000000"));
    }

    [Fact]
    public void Archive_FlipsFlag()
    {
        var c = Category.Create("X", CategoryType.Income, "#000000");
        c.Archive();
        Assert.True(c.IsArchived);
    }
}
