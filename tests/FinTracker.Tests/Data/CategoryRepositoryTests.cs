using FinTracker.Core.Enums;
using FinTracker.Data.Repositories;
using FinTracker.Data.Storage;

namespace FinTracker.Tests.Data;

public class CategoryRepositoryTests : IDisposable
{
    private readonly string _testDir;
    private readonly string _path;
    private readonly JsonFileStorage _storage;
    private readonly CategoryRepository _repo;

    public CategoryRepositoryTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), "fintracker-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testDir);
        _path = Path.Combine(_testDir, "data.json");
        _storage = new JsonFileStorage(_path);
        _repo = new CategoryRepository(_storage);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDir))
            Directory.Delete(_testDir, recursive: true);
    }

    [Fact]
    public async Task GetByType_FiltersCorrectly()
    {
        await _repo.AddAsync(TestFactory.NewCategory("Зарплата", CategoryType.Income));
        await _repo.AddAsync(TestFactory.NewCategory("Продукты", CategoryType.Expense));
        await _repo.AddAsync(TestFactory.NewCategory("Транспорт", CategoryType.Expense));

        var expenses = await _repo.GetByTypeAsync(CategoryType.Expense);
        Assert.Equal(2, expenses.Count);
        Assert.All(expenses, c => Assert.Equal(CategoryType.Expense, c.Type));
    }

    [Fact]
    public async Task Delete_CascadesToTransactions()
    {
        var acc = TestFactory.NewAccount("A");
        var cat = TestFactory.NewCategory("C");
        await new AccountRepository(_storage).AddAsync(acc);
        await _repo.AddAsync(cat);
        var txRepo = new TransactionRepository(_storage);
        var tx = FinTracker.Core.Models.Transaction.Create(
            DateOnly.FromDateTime(DateTime.Today), 50m, TransactionType.Expense, acc.Id, cat.Id, "");
        await txRepo.AddAsync(tx);

        await _repo.DeleteAsync(cat.Id);

        var txs = await txRepo.GetAllAsync();
        Assert.Empty(txs);
    }
}
