using FinTracker.Core.Enums;
using FinTracker.Core.Interfaces;
using FinTracker.Core.Models;
using FinTracker.Data.Storage;

namespace FinTracker.Data.Repositories;

public sealed class AccountRepository : IAccountRepository
{
    private readonly JsonFileStorage _storage;

    public AccountRepository(JsonFileStorage storage)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
    }

    public Task<IReadOnlyList<Account>> GetAllAsync(CancellationToken ct = default)
    {
        return _storage.ReadAsync(s => (IReadOnlyList<Account>)
            s.Accounts.Select(Mappers.ToDomain).ToList(), ct);
    }

    public Task<Account?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return _storage.ReadAsync<Account?>(s =>
            s.Accounts.Where(a => a.Id == id).Select(Mappers.ToDomain).FirstOrDefault(), ct);
    }

    public Task AddAsync(Account account, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(account);
        return _storage.MutateAsync(s =>
        {
            if (s.Accounts.Any(a => a.Id == account.Id))
                throw new InvalidOperationException("Счёт с таким идентификатором уже существует.");
            s.Accounts.Add(Mappers.ToDto(account));
        }, ct);
    }

    public Task UpdateAsync(Account account, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(account);
        return _storage.MutateAsync(s =>
        {
            var idx = s.Accounts.FindIndex(a => a.Id == account.Id);
            if (idx < 0)
                throw new InvalidOperationException("Счёт не найден.");
            s.Accounts[idx] = Mappers.ToDto(account);
        }, ct);
    }

    public Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        return _storage.MutateAsync(s =>
        {
            s.Accounts.RemoveAll(a => a.Id == id);
            s.Transactions.RemoveAll(t => t.AccountId == id);
        }, ct);
    }
}
