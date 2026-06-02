using FinTracker.Core.Enums;
using FinTracker.Core.Models;
using FinTracker.UI.Services;

namespace FinTracker.Tests.UI;

internal sealed class FakeDialogService : IDialogService
{
    public List<string> ConfirmMessages { get; } = new();
    public List<string> Errors { get; } = new();
    public Queue<TransactionEditResult?> TransactionResults { get; } = new();
    public Queue<AccountEditResult?> AccountResults { get; } = new();
    public Queue<CategoryEditResult?> CategoryResults { get; } = new();
    public bool ConfirmResult { get; set; } = true;

    public bool Confirm(string message, string title = "Подтверждение")
    {
        ConfirmMessages.Add(message);
        return ConfirmResult;
    }

    public void ShowInfo(string message, string title = "Информация") { }
    public void ShowError(string message, string title = "Ошибка") => Errors.Add(message);

    public TransactionEditResult? EditTransaction(IReadOnlyList<Account> accounts, IReadOnlyList<Category> categories, Transaction? existing, TransactionType defaultType)
        => TransactionResults.Count > 0 ? TransactionResults.Dequeue() : null;

    public AccountEditResult? EditAccount(Account? existing)
        => AccountResults.Count > 0 ? AccountResults.Dequeue() : null;

    public CategoryEditResult? EditCategory(Category? existing, CategoryType? defaultType = null)
        => CategoryResults.Count > 0 ? CategoryResults.Dequeue() : null;
}
