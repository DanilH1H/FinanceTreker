using FinTracker.Core.Enums;
using FinTracker.Core.Models;

namespace FinTracker.Tests;

internal static class TestFactory
{
    public static Account NewAccount(string name = "Карта", AccountType type = AccountType.DebitCard, decimal balance = 0m, string color = "#1976D2")
        => Account.Create(name, type, balance, "RUB", color);

    public static Category NewCategory(string name = "Продукты", CategoryType type = CategoryType.Expense, string color = "#E53935")
        => Category.Create(name, type, color);

    public static Transaction NewTx(DateOnly date, decimal amount, TransactionType type, Account acc, Category cat, string desc = "")
        => Transaction.Create(date, amount, type, acc.Id, cat.Id, desc);
}
