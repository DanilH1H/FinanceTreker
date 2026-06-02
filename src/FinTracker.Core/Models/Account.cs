using FinTracker.Core.Common;
using FinTracker.Core.Enums;

namespace FinTracker.Core.Models;

public sealed class Account
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public AccountType Type { get; private set; }
    public string Currency { get; private set; } = "RUB";
    public decimal OpeningBalance { get; private set; }
    public string Color { get; private set; } = "#1976D2";
    public DateTime CreatedAt { get; private set; }
    public bool IsArchived { get; private set; }

    internal Account() { }

    public static Account Create(
        string name,
        AccountType type,
        decimal openingBalance,
        string currency,
        string color)
    {
        return new Account
        {
            Id = Guid.NewGuid(),
            Name = Guard.NotNullOrWhiteSpace(name, nameof(name), 100),
            Type = type,
            OpeningBalance = Guard.NonNegative(openingBalance, nameof(openingBalance)),
            Currency = string.IsNullOrWhiteSpace(currency) ? "RUB" : currency.Trim().ToUpperInvariant(),
            Color = Guard.HexColor(color, nameof(color)),
            CreatedAt = DateTime.UtcNow,
            IsArchived = false
        };
    }

    internal static Account Reconstruct(
        Guid id,
        string name,
        AccountType type,
        decimal openingBalance,
        string currency,
        string color,
        DateTime createdAt,
        bool isArchived)
    {
        return new Account
        {
            Id = id,
            Name = Guard.NotNullOrWhiteSpace(name, nameof(name), 100),
            Type = type,
            OpeningBalance = Guard.NonNegative(openingBalance, nameof(openingBalance)),
            Currency = string.IsNullOrWhiteSpace(currency) ? "RUB" : currency.Trim().ToUpperInvariant(),
            Color = Guard.HexColor(color, nameof(color)),
            CreatedAt = createdAt,
            IsArchived = isArchived
        };
    }

    public void Update(string name, AccountType type, string color, string currency)
    {
        Name = Guard.NotNullOrWhiteSpace(name, nameof(name), 100);
        Type = type;
        Color = Guard.HexColor(color, nameof(color));
        Currency = string.IsNullOrWhiteSpace(currency) ? Currency : currency.Trim().ToUpperInvariant();
    }

    public void SetOpeningBalance(decimal value)
    {
        OpeningBalance = Guard.NonNegative(value, nameof(value));
    }

    public void Archive() => IsArchived = true;
    public void Unarchive() => IsArchived = false;
}
