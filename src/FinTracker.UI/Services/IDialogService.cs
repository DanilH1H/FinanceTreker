using FinTracker.Core.Enums;
using FinTracker.Core.Models;

namespace FinTracker.UI.Services;

public sealed record TransactionEditResult(
    DateOnly Date,
    decimal Amount,
    TransactionType Type,
    Guid AccountId,
    Guid CategoryId,
    string Description);

public sealed record AccountEditResult(
    string Name,
    AccountType Type,
    string Color,
    string Currency,
    decimal OpeningBalance);

public sealed record CategoryEditResult(
    string Name,
    CategoryType Type,
    string Color);

public interface IDialogService
{
    bool Confirm(string message, string title = "Подтверждение");
    void ShowInfo(string message, string title = "Информация");
    void ShowError(string message, string title = "Ошибка");

    TransactionEditResult? EditTransaction(
        IReadOnlyList<Account> accounts,
        IReadOnlyList<Category> categories,
        Transaction? existing,
        TransactionType defaultType);

    AccountEditResult? EditAccount(Account? existing);
    CategoryEditResult? EditCategory(Category? existing, CategoryType? defaultType = null);
}
