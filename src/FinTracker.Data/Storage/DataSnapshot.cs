namespace FinTracker.Data.Storage;

public sealed class DataSnapshot
{
    public int Version { get; set; } = 1;
    public List<AccountDto> Accounts { get; set; } = new();
    public List<CategoryDto> Categories { get; set; } = new();
    public List<TransactionDto> Transactions { get; set; } = new();
}

public sealed class AccountDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Type { get; set; }
    public string Currency { get; set; } = "RUB";
    public decimal OpeningBalance { get; set; }
    public string Color { get; set; } = "#1976D2";
    public DateTime CreatedAt { get; set; }
    public bool IsArchived { get; set; }
}

public sealed class CategoryDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Type { get; set; }
    public string Color { get; set; } = "#1976D2";
    public bool IsArchived { get; set; }
}

public sealed class TransactionDto
{
    public Guid Id { get; set; }
    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
    public int Type { get; set; }
    public Guid AccountId { get; set; }
    public Guid CategoryId { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
