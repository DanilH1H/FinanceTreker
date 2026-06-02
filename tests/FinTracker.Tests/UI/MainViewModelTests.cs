using FinTracker.Core.Enums;
using FinTracker.Core.Models;
using FinTracker.Core.Services;
using FinTracker.Data.DependencyInjection;
using FinTracker.Data.Repositories;
using FinTracker.Data.Storage;
using FinTracker.UI.Services;
using FinTracker.UI.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace FinTracker.Tests.UI;

public class MainViewModelTests : IDisposable
{
    private readonly string _testDir;
    private readonly string _path;
    private readonly ServiceProvider _services;
    private readonly FakeDialogService _dialogs;

    public MainViewModelTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), "fintracker-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testDir);
        _path = Path.Combine(_testDir, "data.json");
        var sc = new ServiceCollection();
        sc.AddFinTrackerData(_path);
        _dialogs = new FakeDialogService();
        sc.AddSingleton<IDialogService>(_dialogs);
        sc.AddSingleton<MainViewModel>();
        _services = sc.BuildServiceProvider();
        _services.GetRequiredService<DatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        _services.Dispose();
        if (Directory.Exists(_testDir))
            Directory.Delete(_testDir, recursive: true);
    }

    private MainViewModel Vm() => _services.GetRequiredService<MainViewModel>();

    [Fact]
    public async Task Load_PopulatesCollections_WithSeededData()
    {
        var vm = Vm();
        await vm.LoadAsync();

        Assert.NotEmpty(vm.AccountItems);
        Assert.NotEmpty(vm.CategoryItems);
        Assert.True(vm.CurrentBalance >= 0);
    }

    [Fact]
    public async Task Load_SeedsCashlessAndCryptoAccounts()
    {
        var vm = Vm();
        await vm.LoadAsync();

        Assert.Contains(vm.AccountItems, a => a.Type == AccountType.Cashless);
        Assert.Contains(vm.AccountItems, a => a.Type == AccountType.Crypto);
    }

    [Fact]
    public async Task AddTransaction_PersistsAndAddsToList()
    {
        var vm = Vm();
        await vm.LoadAsync();
        var acc = vm.AccountsSnapshot()[0];
        var cat = vm.CategoriesSnapshot().First(c => c.Type == CategoryType.Expense);
        _dialogs.TransactionResults.Enqueue(new TransactionEditResult(
            DateOnly.FromDateTime(DateTime.Today), 250m, TransactionType.Expense, acc.Id, cat.Id, "Кофе"));

        await vm.AddTransactionCommand.ExecuteAsync(null);

        Assert.Contains(vm.TransactionItems, t => t.Description == "Кофе" && t.Amount == 250m);
        Assert.True(vm.MonthExpense >= 250m);
    }

    [Fact]
    public async Task AddTransaction_DialogCancelled_DoesNothing()
    {
        var vm = Vm();
        await vm.LoadAsync();
        var countBefore = vm.TransactionItems.Count;
        await vm.AddTransactionCommand.ExecuteAsync(null);
        Assert.Equal(countBefore, vm.TransactionItems.Count);
    }

    [Fact]
    public async Task DeleteTransaction_ConfirmTrue_Removes()
    {
        var vm = Vm();
        await vm.LoadAsync();
        var acc = vm.AccountsSnapshot()[0];
        var cat = vm.CategoriesSnapshot().First(c => c.Type == CategoryType.Expense);
        _dialogs.TransactionResults.Enqueue(new TransactionEditResult(
            DateOnly.FromDateTime(DateTime.Today), 100m, TransactionType.Expense, acc.Id, cat.Id, "Удалить"));
        await vm.AddTransactionCommand.ExecuteAsync(null);

        var added = vm.TransactionItems.First(t => t.Description == "Удалить");
        _dialogs.ConfirmResult = true;
        await vm.DeleteTransactionCommand.ExecuteAsync(added);

        Assert.DoesNotContain(vm.TransactionItems, t => t.Description == "Удалить");
    }

    [Fact]
    public async Task DeleteTransaction_ConfirmFalse_KeepsItem()
    {
        var vm = Vm();
        await vm.LoadAsync();
        var acc = vm.AccountsSnapshot()[0];
        var cat = vm.CategoriesSnapshot().First(c => c.Type == CategoryType.Expense);
        _dialogs.TransactionResults.Enqueue(new TransactionEditResult(
            DateOnly.FromDateTime(DateTime.Today), 100m, TransactionType.Expense, acc.Id, cat.Id, "Оставить"));
        await vm.AddTransactionCommand.ExecuteAsync(null);

        var added = vm.TransactionItems.First(t => t.Description == "Оставить");
        _dialogs.ConfirmResult = false;
        await vm.DeleteTransactionCommand.ExecuteAsync(added);

        Assert.Contains(vm.TransactionItems, t => t.Description == "Оставить");
    }

    [Fact]
    public async Task AddAccount_NewAccount_AppearsInList()
    {
        var vm = Vm();
        await vm.LoadAsync();
        _dialogs.AccountResults.Enqueue(new AccountEditResult("Сберегательный", AccountType.SavingsAccount, "#1976D2", "RUB", 5000m));
        await vm.AddAccountCommand.ExecuteAsync(null);

        Assert.Contains(vm.AccountItems, a => a.Name == "Сберегательный");
    }

    [Fact]
    public async Task AddCategory_NewCategory_AppearsInList()
    {
        var vm = Vm();
        await vm.LoadAsync();
        _dialogs.CategoryResults.Enqueue(new CategoryEditResult("Хобби", CategoryType.Expense, "#9C27B0"));
        await vm.AddCategoryCommand.ExecuteAsync(null);

        Assert.Contains(vm.CategoryItems, c => c.Name == "Хобби");
    }

    [Fact]
    public async Task Filters_NarrowTransactionList()
    {
        var vm = Vm();
        await vm.LoadAsync();
        var acc = vm.AccountsSnapshot()[0];
        var catExp = vm.CategoriesSnapshot().First(c => c.Type == CategoryType.Expense);
        var catInc = vm.CategoriesSnapshot().First(c => c.Type == CategoryType.Income);

        _dialogs.TransactionResults.Enqueue(new TransactionEditResult(new DateOnly(2026, 6, 1), 100m, TransactionType.Expense, acc.Id, catExp.Id, "R1"));
        _dialogs.TransactionResults.Enqueue(new TransactionEditResult(new DateOnly(2026, 6, 2), 200m, TransactionType.Income, acc.Id, catInc.Id, "I1"));
        await vm.AddTransactionCommand.ExecuteAsync(null);
        await vm.AddTransactionCommand.ExecuteAsync(null);

        vm.FilterType = TransactionType.Expense;
        Assert.Single(vm.TransactionItems);
        Assert.Equal("R1", vm.TransactionItems[0].Description);

        vm.FilterType = TransactionType.Income;
        Assert.Single(vm.TransactionItems);
        Assert.Equal("I1", vm.TransactionItems[0].Description);

        vm.FilterType = null;
        Assert.Equal(2, vm.TransactionItems.Count);
    }

    [Fact]
    public async Task SearchText_FiltersByDescription()
    {
        var vm = Vm();
        await vm.LoadAsync();
        var acc = vm.AccountsSnapshot()[0];
        var cat = vm.CategoriesSnapshot().First(c => c.Type == CategoryType.Expense);

        _dialogs.TransactionResults.Enqueue(new TransactionEditResult(new DateOnly(2026, 6, 1), 1m, TransactionType.Expense, acc.Id, cat.Id, "Кофе в старбаксе"));
        _dialogs.TransactionResults.Enqueue(new TransactionEditResult(new DateOnly(2026, 6, 2), 2m, TransactionType.Expense, acc.Id, cat.Id, "Обед в столовой"));
        await vm.AddTransactionCommand.ExecuteAsync(null);
        await vm.AddTransactionCommand.ExecuteAsync(null);

        vm.SearchText = "старбакс";
        Assert.Single(vm.TransactionItems);

        vm.SearchText = "обед";
        Assert.Single(vm.TransactionItems);
        Assert.Equal("Обед в столовой", vm.TransactionItems[0].Description);
    }

    [Fact]
    public async Task ResetFilters_RestoresDefaults()
    {
        var vm = Vm();
        await vm.LoadAsync();
        vm.SearchText = "test";
        vm.FilterType = TransactionType.Expense;

        vm.ResetFiltersCommand.Execute(null);
        Assert.Equal(string.Empty, vm.SearchText);
        Assert.Null(vm.FilterType);
    }

    [Fact]
    public async Task ToggleArchiveAccount_FlipsFlag()
    {
        var vm = Vm();
        await vm.LoadAsync();
        var acc = vm.AccountItems.First();
        await vm.ToggleArchiveAccountAsync(acc);
        var archived = vm.AccountItems.FirstOrDefault(a => a.Id == acc.Id);
        Assert.NotNull(archived);
        Assert.True(archived!.IsArchived);

        await vm.ToggleArchiveAccountAsync(archived);
        var restored = vm.AccountItems.FirstOrDefault(a => a.Id == acc.Id);
        Assert.False(restored!.IsArchived);
    }

    [Fact]
    public async Task DeleteAccount_CascadesAndRemovesFromList()
    {
        var vm = Vm();
        await vm.LoadAsync();
        var acc = vm.AccountsSnapshot()[0];
        var cat = vm.CategoriesSnapshot().First(c => c.Type == CategoryType.Expense);
        _dialogs.TransactionResults.Enqueue(new TransactionEditResult(
            DateOnly.FromDateTime(DateTime.Today), 50m, TransactionType.Expense, acc.Id, cat.Id, "T"));
        await vm.AddTransactionCommand.ExecuteAsync(null);

        _dialogs.ConfirmResult = true;
        var accVm = vm.AccountItems.First(a => a.Id == acc.Id);
        await vm.DeleteAccountCommand.ExecuteAsync(accVm);

        Assert.DoesNotContain(vm.AccountItems, a => a.Id == acc.Id);
        Assert.DoesNotContain(vm.TransactionItems, t => t.AccountId == acc.Id);
    }
}
