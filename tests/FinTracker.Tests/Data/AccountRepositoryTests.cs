using FinTracker.Core.Enums;
using FinTracker.Data.Repositories;
using FinTracker.Data.Storage;

namespace FinTracker.Tests.Data;

public class AccountRepositoryTests : IDisposable
{
    private readonly string _testDir;
    private readonly string _path;
    private readonly JsonFileStorage _storage;
    private readonly AccountRepository _repo;

    public AccountRepositoryTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), "fintracker-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testDir);
        _path = Path.Combine(_testDir, "data.json");
        _storage = new JsonFileStorage(_path);
        _repo = new AccountRepository(_storage);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDir))
            Directory.Delete(_testDir, recursive: true);
    }

    [Fact]
    public async Task Add_ThenGetAll_Contains()
    {
        var acc = TestFactory.NewAccount("Test");
        await _repo.AddAsync(acc);

        var all = await _repo.GetAllAsync();
        Assert.Single(all);
        Assert.Equal("Test", all[0].Name);
    }

    [Fact]
    public async Task GetById_Existing_ReturnsAccount()
    {
        var acc = TestFactory.NewAccount("Test");
        await _repo.AddAsync(acc);

        var found = await _repo.GetByIdAsync(acc.Id);
        Assert.NotNull(found);
        Assert.Equal("Test", found!.Name);
    }

    [Fact]
    public async Task GetById_NotFound_ReturnsNull()
    {
        var found = await _repo.GetByIdAsync(Guid.NewGuid());
        Assert.Null(found);
    }

    [Fact]
    public async Task Update_ChangesName()
    {
        var acc = TestFactory.NewAccount("Old");
        await _repo.AddAsync(acc);
        acc.Update("New", AccountType.DebitCard, "#FF0000", "RUB");
        await _repo.UpdateAsync(acc);

        var loaded = await _repo.GetByIdAsync(acc.Id);
        Assert.Equal("New", loaded!.Name);
    }

    [Fact]
    public async Task Add_DuplicateId_Throws()
    {
        var acc = TestFactory.NewAccount("A");
        await _repo.AddAsync(acc);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _repo.AddAsync(acc));
    }

    [Fact]
    public async Task Delete_AlsoDeletesRelatedTransactions()
    {
        var acc = TestFactory.NewAccount("A");
        var cat = TestFactory.NewCategory("C");
        await _repo.AddAsync(acc);

        var txRepo = new TransactionRepository(_storage);
        var catRepo = new CategoryRepository(_storage);
        await catRepo.AddAsync(cat);
        var tx = FinTracker.Core.Models.Transaction.Create(
            DateOnly.FromDateTime(DateTime.Today), 100m, TransactionType.Expense, acc.Id, cat.Id, "");
        await txRepo.AddAsync(tx);

        await _repo.DeleteAsync(acc.Id);

        var txs = await txRepo.GetAllAsync();
        Assert.Empty(txs);
    }
}
