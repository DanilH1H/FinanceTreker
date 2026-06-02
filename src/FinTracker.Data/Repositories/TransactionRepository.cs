using FinTracker.Core.Interfaces;
using FinTracker.Core.Models;
using FinTracker.Data.Storage;

namespace FinTracker.Data.Repositories;

public sealed class TransactionRepository : ITransactionRepository
{
    private readonly JsonFileStorage _storage;

    public TransactionRepository(JsonFileStorage storage)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
    }

    public Task<IReadOnlyList<Transaction>> GetAllAsync(CancellationToken ct = default)
    {
        return _storage.ReadAsync(s => (IReadOnlyList<Transaction>)
            s.Transactions.Select(Mappers.ToDomain).ToList(), ct);
    }

    public Task<IReadOnlyList<Transaction>> GetInRangeAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        return _storage.ReadAsync(s => (IReadOnlyList<Transaction>)
            s.Transactions
                .Where(t => t.Date >= from && t.Date <= to)
                .OrderByDescending(t => t.Date)
                .ThenByDescending(t => t.CreatedAt)
                .Select(Mappers.ToDomain)
                .ToList(), ct);
    }

    public Task<Transaction?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return _storage.ReadAsync<Transaction?>(s =>
            s.Transactions.Where(t => t.Id == id).Select(Mappers.ToDomain).FirstOrDefault(), ct);
    }

    public Task AddAsync(Transaction transaction, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        return _storage.MutateAsync(s =>
        {
            if (s.Transactions.Any(t => t.Id == transaction.Id))
                throw new InvalidOperationException("Транзакция с таким идентификатором уже существует.");
            s.Transactions.Add(Mappers.ToDto(transaction));
        }, ct);
    }

    public Task UpdateAsync(Transaction transaction, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        return _storage.MutateAsync(s =>
        {
            var idx = s.Transactions.FindIndex(t => t.Id == transaction.Id);
            if (idx < 0)
                throw new InvalidOperationException("Транзакция не найдена.");
            s.Transactions[idx] = Mappers.ToDto(transaction);
        }, ct);
    }

    public Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        return _storage.MutateAsync(s =>
        {
            s.Transactions.RemoveAll(t => t.Id == id);
        }, ct);
    }
}
