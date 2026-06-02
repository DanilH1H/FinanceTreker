using System.Drawing;
using System.Globalization;
using FinTracker.Core.Enums;
using FinTracker.Core.Models;
using FinTracker.UI.Services;

namespace FinTracker.UI.Forms;

internal sealed class TransactionEditForm : Form
{
    private readonly IReadOnlyList<Account> _accounts;
    private readonly IReadOnlyList<Category> _categories;
    private readonly bool _isNew;

    private DateTimePicker _datePicker = null!;
    private ComboBox _typeCombo = null!;
    private ComboBox _accountCombo = null!;
    private ComboBox _categoryCombo = null!;
    private TextBox _amountBox = null!;
    private TextBox _descriptionBox = null!;
    private Label _errorLabel = null!;
    private Button _okButton = null!;
    private Button _cancelButton = null!;

    public TransactionEditResult? Result { get; private set; }

    public TransactionEditForm(
        IReadOnlyList<Account> accounts,
        IReadOnlyList<Category> categories,
        Transaction? existing,
        TransactionType defaultType)
    {
        _accounts = accounts;
        _categories = categories;
        _isNew = existing is null;

        InitializeLayout();

        _datePicker.Value = (existing?.Date ?? DateOnly.FromDateTime(DateTime.Today)).ToDateTime(TimeOnly.MinValue);
        _typeCombo.Items.Add("Расход");
        _typeCombo.Items.Add("Доход");
        _typeCombo.SelectedIndex = (existing?.Type ?? defaultType) == TransactionType.Income ? 1 : 0;

        foreach (var a in accounts) _accountCombo.Items.Add(a);
        if (existing is not null)
        {
            for (int i = 0; i < _accountCombo.Items.Count; i++)
                if (((Account)_accountCombo.Items[i]!).Id == existing.AccountId)
                    _accountCombo.SelectedIndex = i;
        }
        else if (_accountCombo.Items.Count > 0)
        {
            _accountCombo.SelectedIndex = 0;
        }

        _amountBox.Text = existing?.Amount.ToString("F2", CultureInfo.InvariantCulture) ?? string.Empty;
        _descriptionBox.Text = existing?.Description ?? string.Empty;

        UpdateCategoryList();
        if (existing is not null)
        {
            for (int i = 0; i < _categoryCombo.Items.Count; i++)
                if (((Category)_categoryCombo.Items[i]!).Id == existing.CategoryId)
                    _categoryCombo.SelectedIndex = i;
        }
        else if (_categoryCombo.Items.Count > 0)
        {
            _categoryCombo.SelectedIndex = 0;
        }

        Text = _isNew ? "Новая операция" : "Редактирование операции";
    }

    private void InitializeLayout()
    {
        SuspendLayout();
        ClientSize = new Size(520, 360);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9F);

        var lblDate = new Label { Text = "Дата:", Left = 16, Top = 20, Width = 120 };
        _datePicker = new DateTimePicker
        {
            Left = 144,
            Top = 16,
            Width = 350,
            Format = DateTimePickerFormat.Short
        };

        var lblType = new Label { Text = "Тип:", Left = 16, Top = 56, Width = 120 };
        _typeCombo = new ComboBox
        {
            Left = 144,
            Top = 52,
            Width = 350,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _typeCombo.SelectedIndexChanged += (_, _) => UpdateCategoryList();

        var lblAccount = new Label { Text = "Счёт:", Left = 16, Top = 92, Width = 120 };
        _accountCombo = new ComboBox
        {
            Left = 144,
            Top = 88,
            Width = 350,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(Core.Models.Account.Name)
        };

        var lblCategory = new Label { Text = "Категория:", Left = 16, Top = 128, Width = 120 };
        _categoryCombo = new ComboBox
        {
            Left = 144,
            Top = 124,
            Width = 350,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(Core.Models.Category.Name)
        };

        var lblAmount = new Label { Text = "Сумма, ₽:", Left = 16, Top = 164, Width = 120 };
        _amountBox = new TextBox
        {
            Left = 144,
            Top = 160,
            Width = 350,
            Font = new Font("Segoe UI", 11F)
        };
        _amountBox.KeyPress += (s, e) =>
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar != ',' && e.KeyChar != '.')
                e.Handled = true;
            if (e.KeyChar == '.') e.KeyChar = ',';
        };

        var lblDesc = new Label { Text = "Описание:", Left = 16, Top = 200, Width = 120 };
        _descriptionBox = new TextBox
        {
            Left = 144,
            Top = 196,
            Width = 350,
            Height = 80,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical
        };

        _errorLabel = new Label
        {
            Left = 16,
            Top = 282,
            Width = 478,
            Height = 32,
            ForeColor = Color.FromArgb(198, 40, 40),
            Font = new Font("Segoe UI", 9F, FontStyle.Italic)
        };

        _okButton = new Button
        {
            Text = "Сохранить",
            Left = 320,
            Top = 320,
            Width = 90,
            Height = 32,
            DialogResult = DialogResult.None
        };
        _okButton.Click += OnOkClick;

        _cancelButton = new Button
        {
            Text = "Отмена",
            Left = 416,
            Top = 320,
            Width = 90,
            Height = 32,
            DialogResult = DialogResult.Cancel
        };

        AcceptButton = _okButton;
        CancelButton = _cancelButton;

        Controls.AddRange(new Control[]
        {
            lblDate, _datePicker,
            lblType, _typeCombo,
            lblAccount, _accountCombo,
            lblCategory, _categoryCombo,
            lblAmount, _amountBox,
            lblDesc, _descriptionBox,
            _errorLabel, _okButton, _cancelButton
        });

        ResumeLayout(false);
    }

    private void UpdateCategoryList()
    {
        var selectedId = _categoryCombo.SelectedItem is Category current ? current.Id : (Guid?)null;
        _categoryCombo.Items.Clear();
        var type = _typeCombo.SelectedIndex == 1 ? TransactionType.Income : TransactionType.Expense;
        var categoryType = type == TransactionType.Income ? CategoryType.Income : CategoryType.Expense;
        var matching = _categories.Where(x => x.Type == categoryType && !x.IsArchived).ToList();
        foreach (var cat in matching) _categoryCombo.Items.Add(cat);
        if (selectedId.HasValue)
        {
            for (int i = 0; i < _categoryCombo.Items.Count; i++)
            {
                if (((Category)_categoryCombo.Items[i]!).Id == selectedId.Value)
                {
                    _categoryCombo.SelectedIndex = i;
                    return;
                }
            }
        }
        if (_categoryCombo.Items.Count > 0) _categoryCombo.SelectedIndex = 0;
    }

    private void OnOkClick(object? sender, EventArgs e)
    {
        _errorLabel.Text = string.Empty;

        if (_accountCombo.SelectedItem is not Account account)
        {
            _errorLabel.Text = "Выберите счёт.";
            return;
        }
        if (_categoryCombo.SelectedItem is not Category category)
        {
            _errorLabel.Text = "Выберите категорию.";
            return;
        }
        if (!decimal.TryParse(_amountBox.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var amount))
        {
            _errorLabel.Text = "Введите корректную сумму.";
            _amountBox.Focus();
            return;
        }
        if (amount <= 0m)
        {
            _errorLabel.Text = "Сумма должна быть больше нуля.";
            _amountBox.Focus();
            return;
        }

        var type = _typeCombo.SelectedIndex == 1 ? TransactionType.Income : TransactionType.Expense;
        var date = DateOnly.FromDateTime(_datePicker.Value);
        var description = _descriptionBox.Text.Trim();

        Result = new TransactionEditResult(date, amount, type, account.Id, category.Id, description);
        DialogResult = DialogResult.OK;
        Close();
    }
}
