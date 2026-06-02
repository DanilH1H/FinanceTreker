using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinTracker.Core.Enums;
using FinTracker.Core.Interfaces;
using FinTracker.Core.Models;
using FinTracker.Core.Services;
using FinTracker.UI.Services;

namespace FinTracker.UI.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly IAccountRepository _accounts;
    private readonly ICategoryRepository _categories;
    private readonly ITransactionRepository _transactions;
    private readonly IAnalyticsService _analytics;
    private readonly IDateTimeProvider _dateTime;
    private readonly IDialogService _dialogs;

    private List<Account> _allAccounts = new();
    private List<Category> _allCategories = new();
    private List<Transaction> _allTransactions = new();
    private Dictionary<Guid, Account> _accountLookup = new();
    private Dictionary<Guid, Category> _categoryLookup = new();

    public MainViewModel(
        IAccountRepository accounts,
        ICategoryRepository categories,
        ITransactionRepository transactions,
        IAnalyticsService analytics,
        IDateTimeProvider dateTime,
        IDialogService dialogs)
    {
        _accounts = accounts;
        _categories = categories;
        _transactions = transactions;
        _analytics = analytics;
        _dateTime = dateTime;
        _dialogs = dialogs;
    }

    public ObservableCollection<AccountViewModel> AccountItems { get; } = new();
    public ObservableCollection<CategoryViewModel> CategoryItems { get; } = new();
    public ObservableCollection<TransactionViewModel> TransactionItems { get; } = new();

    [ObservableProperty]
    private string _statusMessage = "Готово";

    [ObservableProperty]
    private decimal _currentBalance;

    [ObservableProperty]
    private decimal _monthIncome;

    [ObservableProperty]
    private decimal _monthExpense;

    [ObservableProperty]
    private DateOnly _filterFrom;

    [ObservableProperty]
    private DateOnly _filterTo;

    [ObservableProperty]
    private TransactionType? _filterType;

    [ObservableProperty]
    private Guid? _filterAccountId;

    [ObservableProperty]
    private string _searchText = string.Empty;

    public async Task LoadAsync(CancellationToken ct = default)
    {
        _allAccounts = (await _accounts.GetAllAsync(ct)).ToList();
        _allCategories = (await _categories.GetAllAsync(ct)).ToList();
        _allTransactions = (await _transactions.GetAllAsync(ct)).ToList();

        _accountLookup = _allAccounts.ToDictionary(a => a.Id);
        _categoryLookup = _allCategories.ToDictionary(c => c.Id);

        var firstOfMonth = new DateOnly(_dateTime.Today.Year, _dateTime.Today.Month, 1);
        FilterFrom = firstOfMonth;
        FilterTo = _dateTime.Today;

        ReloadAccountItems();
        ReloadCategoryItems();
        ReloadTransactionItems();
        UpdateSummary();
        StatusMessage = $"Загружено: счетов {_allAccounts.Count}, категорий {_allCategories.Count}, операций {_allTransactions.Count}";
    }

    partial void OnFilterFromChanged(DateOnly value) => ReloadTransactionItems();
    partial void OnFilterToChanged(DateOnly value) => ReloadTransactionItems();
    partial void OnFilterTypeChanged(TransactionType? value) => ReloadTransactionItems();
    partial void OnFilterAccountIdChanged(Guid? value) => ReloadTransactionItems();
    partial void OnSearchTextChanged(string value) => ReloadTransactionItems();

    public void ReloadAccountItems()
    {
        AccountItems.Clear();
        foreach (var a in _allAccounts.OrderBy(a => a.Name))
            AccountItems.Add(new AccountViewModel(a));
    }

    public void ReloadCategoryItems()
    {
        CategoryItems.Clear();
        foreach (var c in _allCategories.OrderBy(c => c.Type).ThenBy(c => c.Name))
            CategoryItems.Add(new CategoryViewModel(c));
    }

    public void ReloadTransactionItems()
    {
        TransactionItems.Clear();
        var query = _allTransactions.AsEnumerable();
        if (FilterFrom != default) query = query.Where(t => t.Date >= FilterFrom);
        if (FilterTo != default) query = query.Where(t => t.Date <= FilterTo);
        if (FilterType.HasValue) query = query.Where(t => t.Type == FilterType.Value);
        if (FilterAccountId.HasValue) query = query.Where(t => t.AccountId == FilterAccountId.Value);
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var s = SearchText.Trim();
            query = query.Where(t =>
            {
                if ((t.Description ?? string.Empty).Contains(s, StringComparison.OrdinalIgnoreCase))
                    return true;
                if (_accountLookup.TryGetValue(t.AccountId, out var acc) &&
                    acc.Name.Contains(s, StringComparison.OrdinalIgnoreCase))
                    return true;
                if (_categoryLookup.TryGetValue(t.CategoryId, out var cat) &&
                    cat.Name.Contains(s, StringComparison.OrdinalIgnoreCase))
                    return true;
                return false;
            });
        }

        foreach (var t in query.OrderByDescending(t => t.Date).ThenByDescending(t => t.CreatedAt))
        {
            _accountLookup.TryGetValue(t.AccountId, out var acc);
            _categoryLookup.TryGetValue(t.CategoryId, out var cat);
            TransactionItems.Add(new TransactionViewModel(t)
            {
                AccountName = acc?.Name ?? "—",
                CategoryName = cat?.Name ?? "Без категории",
                CategoryColor = cat?.Color ?? "#9E9E9E"
            });
        }
        UpdateSummary();
    }

    private void UpdateSummary()
    {
        var firstOfMonth = new DateOnly(_dateTime.Today.Year, _dateTime.Today.Month, 1);
        var monthTx = _allTransactions.Where(t => t.Date >= firstOfMonth && t.Date <= _dateTime.Today).ToList();
        MonthIncome = monthTx.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
        MonthExpense = monthTx.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);

        var balances = _analytics.ComputeAccountBalances(_allAccounts, _allTransactions);
        CurrentBalance = balances.Sum(b => b.Balance);
    }

    [RelayCommand]
    public async Task AddTransactionAsync()
    {
        if (_allAccounts.Count == 0 || _allCategories.Count == 0)
        {
            _dialogs.ShowError("Сначала создайте хотя бы один счёт и одну категорию.");
            return;
        }
        var defaultType = TransactionType.Expense;
        var result = _dialogs.EditTransaction(
            _allAccounts,
            _allCategories,
            existing: null,
            defaultType: defaultType);
        if (result is null) return;

        try
        {
            var tx = Transaction.Create(
                result.Date, result.Amount, result.Type,
                result.AccountId, result.CategoryId, result.Description);
            await _transactions.AddAsync(tx);
            _allTransactions.Add(tx);
            _categoryLookup[tx.CategoryId] = _allCategories.First(c => c.Id == tx.CategoryId);
            _accountLookup[tx.AccountId] = _allAccounts.First(a => a.Id == tx.AccountId);
            ReloadTransactionItems();
            StatusMessage = "Операция добавлена";
        }
        catch (Exception ex)
        {
            _dialogs.ShowError($"Не удалось сохранить операцию: {ex.Message}");
        }
    }

    [RelayCommand]
    public async Task EditTransactionAsync(TransactionViewModel? vm)
    {
        if (vm is null) return;
        var result = _dialogs.EditTransaction(
            _allAccounts,
            _allCategories,
            existing: vm.Model,
            defaultType: vm.Type);
        if (result is null) return;

        try
        {
            vm.Model.Update(
                result.Date, result.Amount, result.Type,
                result.AccountId, result.CategoryId, result.Description);
            await _transactions.UpdateAsync(vm.Model);
            ReloadTransactionItems();
            StatusMessage = "Операция обновлена";
        }
        catch (Exception ex)
        {
            _dialogs.ShowError($"Не удалось обновить операцию: {ex.Message}");
        }
    }

    [RelayCommand]
    public async Task DeleteTransactionAsync(TransactionViewModel? vm)
    {
        if (vm is null) return;
        if (!_dialogs.Confirm($"Удалить операцию «{vm.DescriptionText}» на сумму {vm.AmountText}?", "Удаление операции"))
            return;

        try
        {
            await _transactions.DeleteAsync(vm.Id);
            _allTransactions.RemoveAll(t => t.Id == vm.Id);
            ReloadTransactionItems();
            StatusMessage = "Операция удалена";
        }
        catch (Exception ex)
        {
            _dialogs.ShowError($"Не удалось удалить операцию: {ex.Message}");
        }
    }

    [RelayCommand]
    public async Task AddAccountAsync()
    {
        var result = _dialogs.EditAccount(existing: null);
        if (result is null) return;

        try
        {
            var acc = Account.Create(
                result.Name, result.Type, result.OpeningBalance,
                result.Currency, result.Color);
            await _accounts.AddAsync(acc);
            _allAccounts.Add(acc);
            _accountLookup[acc.Id] = acc;
            ReloadAccountItems();
            UpdateSummary();
            StatusMessage = "Счёт добавлен";
        }
        catch (Exception ex)
        {
            _dialogs.ShowError($"Не удалось сохранить счёт: {ex.Message}");
        }
    }

    [RelayCommand]
    public async Task EditAccountAsync(AccountViewModel? vm)
    {
        if (vm is null) return;
        var result = _dialogs.EditAccount(existing: vm.Model);
        if (result is null) return;

        try
        {
            vm.Model.Update(result.Name, result.Type, result.Color, result.Currency);
            vm.Model.SetOpeningBalance(result.OpeningBalance);
            await _accounts.UpdateAsync(vm.Model);
            ReloadAccountItems();
            UpdateSummary();
            StatusMessage = "Счёт обновлён";
        }
        catch (Exception ex)
        {
            _dialogs.ShowError($"Не удалось обновить счёт: {ex.Message}");
        }
    }

    [RelayCommand]
    public async Task DeleteAccountAsync(AccountViewModel? vm)
    {
        if (vm is null) return;
        if (!_dialogs.Confirm(
            $"Удалить счёт «{vm.Name}»? Все связанные операции также будут удалены.",
            "Удаление счёта"))
            return;

        try
        {
            await _accounts.DeleteAsync(vm.Id);
            _allAccounts.RemoveAll(a => a.Id == vm.Id);
            _allTransactions.RemoveAll(t => t.AccountId == vm.Id);
            _accountLookup = _allAccounts.ToDictionary(a => a.Id);
            ReloadAccountItems();
            ReloadTransactionItems();
            UpdateSummary();
            StatusMessage = "Счёт удалён";
        }
        catch (Exception ex)
        {
            _dialogs.ShowError($"Не удалось удалить счёт: {ex.Message}");
        }
    }

    [RelayCommand]
    public async Task AddCategoryAsync()
    {
        var result = _dialogs.EditCategory(existing: null);
        if (result is null) return;

        try
        {
            var cat = Category.Create(result.Name, result.Type, result.Color);
            await _categories.AddAsync(cat);
            _allCategories.Add(cat);
            _categoryLookup[cat.Id] = cat;
            ReloadCategoryItems();
            StatusMessage = "Категория добавлена";
        }
        catch (Exception ex)
        {
            _dialogs.ShowError($"Не удалось сохранить категорию: {ex.Message}");
        }
    }

    [RelayCommand]
    public async Task EditCategoryAsync(CategoryViewModel? vm)
    {
        if (vm is null) return;
        var result = _dialogs.EditCategory(existing: vm.Model);
        if (result is null) return;

        try
        {
            vm.Model.Update(result.Name, result.Color);
            await _categories.UpdateAsync(vm.Model);
            ReloadCategoryItems();
            ReloadTransactionItems();
            StatusMessage = "Категория обновлена";
        }
        catch (Exception ex)
        {
            _dialogs.ShowError($"Не удалось обновить категорию: {ex.Message}");
        }
    }

    [RelayCommand]
    public async Task DeleteCategoryAsync(CategoryViewModel? vm)
    {
        if (vm is null) return;
        if (!_dialogs.Confirm(
            $"Удалить категорию «{vm.Name}»? Все связанные операции также будут удалены.",
            "Удаление категории"))
            return;

        try
        {
            await _categories.DeleteAsync(vm.Id);
            _allCategories.RemoveAll(c => c.Id == vm.Id);
            _allTransactions.RemoveAll(t => t.CategoryId == vm.Id);
            _categoryLookup = _allCategories.ToDictionary(c => c.Id);
            ReloadCategoryItems();
            ReloadTransactionItems();
            UpdateSummary();
            StatusMessage = "Категория удалена";
        }
        catch (Exception ex)
        {
            _dialogs.ShowError($"Не удалось удалить категорию: {ex.Message}");
        }
    }

    [RelayCommand]
    public void ResetFilters()
    {
        SearchText = string.Empty;
        FilterType = null;
        FilterAccountId = null;
        var firstOfMonth = new DateOnly(_dateTime.Today.Year, _dateTime.Today.Month, 1);
        FilterFrom = firstOfMonth;
        FilterTo = _dateTime.Today;
        StatusMessage = "Фильтры сброшены";
    }

    public async Task ToggleArchiveAccountAsync(AccountViewModel vm)
    {
        if (vm.IsArchived) vm.Model.Unarchive(); else vm.Model.Archive();
        await _accounts.UpdateAsync(vm.Model);
        ReloadAccountItems();
        ReloadTransactionItems();
        StatusMessage = vm.IsArchived ? "Счёт перенесён в архив" : "Счёт восстановлен из архива";
    }

    public async Task ToggleArchiveCategoryAsync(CategoryViewModel vm)
    {
        if (vm.IsArchived) vm.Model.Unarchive(); else vm.Model.Archive();
        await _categories.UpdateAsync(vm.Model);
        ReloadCategoryItems();
        ReloadTransactionItems();
        StatusMessage = vm.IsArchived ? "Категория в архиве" : "Категория восстановлена";
    }

    public IReadOnlyList<Account> AccountsSnapshot() => _allAccounts;
    public IReadOnlyList<Category> CategoriesSnapshot() => _allCategories;
    public IReadOnlyList<Transaction> TransactionsSnapshot() => _allTransactions;
}
