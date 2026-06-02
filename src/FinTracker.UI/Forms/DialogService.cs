using FinTracker.Core.Enums;
using FinTracker.Core.Models;
using FinTracker.UI.Services;

namespace FinTracker.UI.Forms;

internal sealed class DialogService : IDialogService
{
    public bool Confirm(string message, string title = "Подтверждение")
    {
        var result = MessageBox.Show(message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        return result == DialogResult.Yes;
    }

    public void ShowInfo(string message, string title = "Информация")
    {
        MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public void ShowError(string message, string title = "Ошибка")
    {
        MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    public TransactionEditResult? EditTransaction(
        IReadOnlyList<Account> accounts,
        IReadOnlyList<Category> categories,
        Transaction? existing,
        TransactionType defaultType)
    {
        using var form = new TransactionEditForm(accounts, categories, existing, defaultType);
        return form.ShowDialog() == DialogResult.OK ? form.Result : null;
    }

    public AccountEditResult? EditAccount(Account? existing)
    {
        using var form = new AccountEditForm(existing);
        return form.ShowDialog() == DialogResult.OK ? form.Result : null;
    }

    public CategoryEditResult? EditCategory(Category? existing, CategoryType? defaultType = null)
    {
        using var form = new CategoryEditForm(existing, defaultType);
        return form.ShowDialog() == DialogResult.OK ? form.Result : null;
    }
}
