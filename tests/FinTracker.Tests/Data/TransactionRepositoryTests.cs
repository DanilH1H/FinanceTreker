using FinTracker.Core.Enums;
using FinTracker.Core.Models;
using FinTracker.Data.Repositories;
using FinTracker.Data.Storage;

namespace FinTracker.Tests.Data;

public class TransactionRepositoryTests : IDisposable
{
    private readonly string _testDir;
    private readonly string _path;
    private readonly JsonFileStorage _storage;
    private readonly TransactionRepository _repo;
    private readonly Account _acc;
    private readonly Category _cat;

    public TransactionRepositoryTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), "fintracker-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testDir);
        _path = Path.Combine(_testDir, "data.json");
        _storage = new JsonFileStorage(_path);
        _acc = TestFactory.NewAccount("A");
        _cat = TestFactory.NewCategory("C");
        new AccountRepository(_storage).AddAsync(_acc).GetAwaiter().GetResult();
        new CategoryRepository(_storage).AddAsync(_cat).GetAwaiter().GetResult();
        _repo = new TransactionRepository(_storage);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDir))
            Directory.Delete(_testDir, recursive: true);
    }

    [Fact]
    public async Task Add_ThenGetById_Works()
    {
        var tx = TestFactory.NewTx(new DateOnly(2026, 6, 1), 100m, TransactionType.Expense, _acc, _cat, "X");
        await _repo.AddAsync(tx);
        var loaded = await _repo.GetByIdAsync(tx.Id);
        Assert.NotNull(loaded);
        Assert.Equal("X", loaded!.Description);
    }

    [Fact]
    public async Task GetInRange_FiltersByDate_OrdersDesc()
    {
        await _repo.AddAsync(TestFactory.NewTx(new DateOnly(2026, 5, 30), 1m, TransactionType.Expense, _acc, _cat));
        await _repo.AddAsync(TestFactory.NewTx(new DateOnly(2026, 6, 1), 2m, TransactionType.Expense, _acc, _cat));
        await _repo.AddAsync(TestFactory.NewTx(new DateOnly(2026, 6, 5), 3m, TransactionType.Expense, _acc, _cat));
        await _repo.AddAsync(TestFactory.NewTx(new DateOnly(2026, 6, 20), 4m, TransactionType.Expense, _acc, _cat));

        var inRange = await _repo.GetInRangeAsync(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 10));
        Assert.Equal(2, inRange.Count);
        Assert.Equal(new DateOnly(2026, 6, 5), inRange[0].Date);
        Assert.Equal(new DateOnly(2026, 6, 1), inRange[1].Date);
    }

    [Fact]
    public async Task Update_ChangesFields()
    {
        var tx = TestFactory.NewTx(new DateOnly(2026, 6, 1), 100m, TransactionType.Expense, _acc, _cat, "X");
        await _repo.AddAsync(tx);
        tx.Update(new DateOnly(2026, 6, 2), 200m, TransactionType.Income, _acc.Id, _cat.Id, "Y");
        await _repo.UpdateAsync(tx);

        var loaded = await _repo.GetByIdAsync(tx.Id);
        Assert.Equal(200m, loaded!.Amount);
        Assert.Equal(TransactionType.Income, loaded.Type);
        Assert.Equal("Y", loaded.Description);
    }

    [Fact]
    public async Task Delete_RemovesById()
    {
        var tx = TestFactory.NewTx(new DateOnly(2026, 6, 1), 100m, TransactionType.Expense, _acc, _cat);
        await _repo.AddAsync(tx);
        await _repo.DeleteAsync(tx.Id);
        Assert.Null(await _repo.GetByIdAsync(tx.Id));
    }
}
