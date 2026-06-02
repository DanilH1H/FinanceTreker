using FinTracker.Data.Storage;

namespace FinTracker.Tests.Data;

public class JsonFileStorageTests : IDisposable
{
    private readonly string _testDir;
    private readonly string _path;

    public JsonFileStorageTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), "fintracker-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testDir);
        _path = Path.Combine(_testDir, "data.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDir))
            Directory.Delete(_testDir, recursive: true);
    }

    [Fact]
    public async Task Mutate_ThenRead_Persists()
    {
        var storage = new JsonFileStorage(_path);
        var inserted = Guid.NewGuid();
        await storage.MutateAsync(s =>
        {
            s.Accounts.Add(new AccountDto
            {
                Id = inserted,
                Name = "Test",
                Type = 1,
                Currency = "RUB",
                Color = "#000000"
            });
        });

        var ids = await storage.ReadAsync(s => s.Accounts.Select(a => a.Id).ToList());
        Assert.Contains(inserted, ids);
        Assert.True(File.Exists(_path));
    }

    [Fact]
    public async Task Load_NewInstance_ReadsFromDisk()
    {
        var storage1 = new JsonFileStorage(_path);
        var id = Guid.NewGuid();
        await storage1.MutateAsync(s =>
        {
            s.Accounts.Add(new AccountDto { Id = id, Name = "Persisted" });
        });

        var storage2 = new JsonFileStorage(_path);
        var read = await storage2.ReadAsync(s => s.Accounts.First().Name);
        Assert.Equal("Persisted", read);
    }

    [Fact]
    public async Task Load_CorruptFile_FallsBackToEmpty()
    {
        File.WriteAllText(_path, "{ this is not valid json");
        var storage = new JsonFileStorage(_path);
        var count = await storage.ReadAsync(s => s.Accounts.Count);
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task Save_CreatesBackup_OnSecondWrite()
    {
        var storage = new JsonFileStorage(_path);
        await storage.MutateAsync(s => s.Accounts.Add(new AccountDto { Id = Guid.NewGuid(), Name = "A" }));
        await storage.MutateAsync(s => s.Accounts.Add(new AccountDto { Id = Guid.NewGuid(), Name = "B" }));
        Assert.True(File.Exists(_path + ".bak"));
    }

    [Fact]
    public async Task ReadAsync_Concurrent_DoesNotThrow()
    {
        var storage = new JsonFileStorage(_path);
        await storage.EnsureLoadedAsync();

        var tasks = Enumerable.Range(0, 20).Select(i => Task.Run(async () =>
        {
            await storage.MutateAsync(s => s.Transactions.Add(new TransactionDto
            {
                Id = Guid.NewGuid(),
                Date = DateOnly.FromDateTime(DateTime.Today.AddDays(-i)),
                Amount = i,
                Type = 0,
                AccountId = Guid.NewGuid(),
                CategoryId = Guid.NewGuid()
            }));
        })).ToArray();

        await Task.WhenAll(tasks);

        var count = await storage.ReadAsync(s => s.Transactions.Count);
        Assert.Equal(20, count);
    }
}
