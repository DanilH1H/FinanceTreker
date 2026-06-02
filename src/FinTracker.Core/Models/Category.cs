using FinTracker.Core.Common;
using FinTracker.Core.Enums;

namespace FinTracker.Core.Models;

public sealed class Category
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public CategoryType Type { get; private set; }
    public string Color { get; private set; } = "#1976D2";
    public bool IsArchived { get; private set; }

    internal Category() { }

    public static Category Create(string name, CategoryType type, string color)
    {
        return new Category
        {
            Id = Guid.NewGuid(),
            Name = Guard.NotNullOrWhiteSpace(name, nameof(name), 60),
            Type = type,
            Color = Guard.HexColor(color, nameof(color)),
            IsArchived = false
        };
    }

    internal static Category Reconstruct(Guid id, string name, CategoryType type, string color, bool isArchived)
    {
        return new Category
        {
            Id = id,
            Name = Guard.NotNullOrWhiteSpace(name, nameof(name), 60),
            Type = type,
            Color = Guard.HexColor(color, nameof(color)),
            IsArchived = isArchived
        };
    }

    public void Update(string name, string color)
    {
        Name = Guard.NotNullOrWhiteSpace(name, nameof(name), 60);
        Color = Guard.HexColor(color, nameof(color));
    }

    public void Archive() => IsArchived = true;
    public void Unarchive() => IsArchived = false;
}
