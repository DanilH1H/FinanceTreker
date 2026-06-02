using FinTracker.Core.Common;
using FinTracker.Core.Enums;

namespace FinTracker.Core.Models;

public sealed class Transaction
{
    public Guid Id { get; private set; }
    public DateOnly Date { get; private set; }
    public decimal Amount { get; private set; }
    public TransactionType Type { get; private set; }
    public Guid AccountId { get; private set; }
    public Guid CategoryId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    internal Transaction() { }

    public static Transaction Create(
        DateOnly date,
        decimal amount,
        TransactionType type,
        Guid accountId,
        Guid categoryId,
        string description)
    {
        return new Transaction
        {
            Id = Guid.NewGuid(),
            Date = date,
            Amount = Guard.Positive(amount, nameof(amount)),
            Type = type,
            AccountId = accountId,
            CategoryId = categoryId,
            Description = (description ?? string.Empty).Trim(),
            CreatedAt = DateTime.UtcNow
        };
    }

    internal static Transaction Reconstruct(
        Guid id,
        DateOnly date,
        decimal amount,
        TransactionType type,
        Guid accountId,
        Guid categoryId,
        string description,
        DateTime createdAt)
    {
        return new Transaction
        {
            Id = id,
            Date = date,
            Amount = Guard.Positive(amount, nameof(amount)),
            Type = type,
            AccountId = accountId,
            CategoryId = categoryId,
            Description = (description ?? string.Empty).Trim(),
            CreatedAt = createdAt
        };
    }

    public void Update(
        DateOnly date,
        decimal amount,
        TransactionType type,
        Guid accountId,
        Guid categoryId,
        string description)
    {
        Date = date;
        Amount = Guard.Positive(amount, nameof(amount));
        Type = type;
        AccountId = accountId;
        CategoryId = categoryId;
        Description = (description ?? string.Empty).Trim();
    }
}
