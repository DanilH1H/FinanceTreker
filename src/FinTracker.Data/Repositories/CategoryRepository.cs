using FinTracker.Core.Enums;
using FinTracker.Core.Interfaces;
using FinTracker.Core.Models;
using FinTracker.Data.Storage;

namespace FinTracker.Data.Repositories;

public sealed class CategoryRepository : ICategoryRepository
{
    private readonly JsonFileStorage _storage;

    public CategoryRepository(JsonFileStorage storage)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
    }

    public Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct = default)
    {
        return _storage.ReadAsync(s => (IReadOnlyList<Category>)
            s.Categories.Select(Mappers.ToDomain).ToList(), ct);
    }

    public Task<IReadOnlyList<Category>> GetByTypeAsync(CategoryType type, CancellationToken ct = default)
    {
        return _storage.ReadAsync(s => (IReadOnlyList<Category>)
            s.Categories.Where(c => c.Type == (int)type).Select(Mappers.ToDomain).ToList(), ct);
    }

    public Task<Category?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return _storage.ReadAsync<Category?>(s =>
            s.Categories.Where(c => c.Id == id).Select(Mappers.ToDomain).FirstOrDefault(), ct);
    }

    public Task AddAsync(Category category, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(category);
        return _storage.MutateAsync(s =>
        {
            if (s.Categories.Any(c => c.Id == category.Id))
                throw new InvalidOperationException("Категория с таким идентификатором уже существует.");
            s.Categories.Add(Mappers.ToDto(category));
        }, ct);
    }

    public Task UpdateAsync(Category category, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(category);
        return _storage.MutateAsync(s =>
        {
            var idx = s.Categories.FindIndex(c => c.Id == category.Id);
            if (idx < 0)
                throw new InvalidOperationException("Категория не найдена.");
            s.Categories[idx] = Mappers.ToDto(category);
        }, ct);
    }

    public Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        return _storage.MutateAsync(s =>
        {
            s.Categories.RemoveAll(c => c.Id == id);
            s.Transactions.RemoveAll(t => t.CategoryId == id);
        }, ct);
    }
}
