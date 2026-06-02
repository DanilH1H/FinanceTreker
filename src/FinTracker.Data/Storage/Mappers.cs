using FinTracker.Core.Enums;
using FinTracker.Core.Models;

namespace FinTracker.Data.Storage;

internal static class Mappers
{
    public static AccountDto ToDto(Account a) => new()
    {
        Id = a.Id,
        Name = a.Name,
        Type = (int)a.Type,
        Currency = a.Currency,
        OpeningBalance = a.OpeningBalance,
        Color = a.Color,
        CreatedAt = a.CreatedAt,
        IsArchived = a.IsArchived
    };

    public static Account ToDomain(AccountDto d) => Account.Reconstruct(
        id: d.Id,
        name: d.Name,
        type: (AccountType)d.Type,
        openingBalance: d.OpeningBalance,
        currency: d.Currency,
        color: d.Color,
        createdAt: d.CreatedAt,
        isArchived: d.IsArchived);

    public static CategoryDto ToDto(Category c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        Type = (int)c.Type,
        Color = c.Color,
        IsArchived = c.IsArchived
    };

    public static Category ToDomain(CategoryDto d) => Category.Reconstruct(
        id: d.Id,
        name: d.Name,
        type: (CategoryType)d.Type,
        color: d.Color,
        isArchived: d.IsArchived);

    public static TransactionDto ToDto(Transaction t) => new()
    {
        Id = t.Id,
        Date = t.Date,
        Amount = t.Amount,
        Type = (int)t.Type,
        AccountId = t.AccountId,
        CategoryId = t.CategoryId,
        Description = t.Description,
        CreatedAt = t.CreatedAt
    };

    public static Transaction ToDomain(TransactionDto d) => Transaction.Reconstruct(
        id: d.Id,
        date: d.Date,
        amount: d.Amount,
        type: (TransactionType)d.Type,
        accountId: d.AccountId,
        categoryId: d.CategoryId,
        description: d.Description,
        createdAt: d.CreatedAt);
}
