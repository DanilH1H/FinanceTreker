using System.Drawing;
using System.Globalization;
using FinTracker.Core.Enums;
using FinTracker.Core.Models;
using FinTracker.UI.Services;

namespace FinTracker.UI.Forms;

internal sealed class AccountEditForm : Form
{
    private readonly Account? _existing;
    private string _selectedColor = "#1976D2";

    private TextBox _nameBox = null!;
    private ComboBox _typeCombo = null!;
    private TextBox _currencyBox = null!;
    private NumericUpDown _openingBalanceInput = null!;
    private Panel _colorPreview = null!;
    private Button _pickColorButton = null!;
    private Label _errorLabel = null!;
    private Button _okButton = null!;
    private Button _cancelButton = null!;

    public AccountEditResult? Result { get; private set; }

    private sealed record AccountTypeOption(AccountType Value, string Display);

    public AccountEditForm(Account? existing)
    {
        _existing = existing;
        InitializeLayout();
        if (existing is not null)
        {
            _nameBox.Text = existing.Name;
            for (int i = 0; i < _typeCombo.Items.Count; i++)
            {
                if (((AccountTypeOption)_typeCombo.Items[i]!).Value == existing.Type)
                {
                    _typeCombo.SelectedIndex = i;
                    break;
                }
            }
            _currencyBox.Text = existing.Currency;
            _openingBalanceInput.Value = existing.OpeningBalance;
            _selectedColor = existing.Color;
        }
        else
        {
            _typeCombo.SelectedIndex = 1;
            _currencyBox.Text = "RUB";
        }
        UpdateColorPreview();
        Text = existing is null ? "Новый счёт" : "Редактирование счёта";
    }

    private void InitializeLayout()
    {
        SuspendLayout();
        ClientSize = new Size(460, 320);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9F);

        var lblName = new Label { Text = "Название:", Left = 16, Top = 20, Width = 130 };
        _nameBox = new TextBox { Left = 154, Top = 16, Width = 280 };

        var lblType = new Label { Text = "Тип:", Left = 16, Top = 56, Width = 130 };
        _typeCombo = new ComboBox
        {
            Left = 154,
            Top = 52,
            Width = 280,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(AccountTypeOption.Display)
        };
        _typeCombo.Items.Add(new AccountTypeOption(AccountType.Cash, "Наличные"));
        _typeCombo.Items.Add(new AccountTypeOption(AccountType.DebitCard, "Дебетовая карта"));
        _typeCombo.Items.Add(new AccountTypeOption(AccountType.CreditCard, "Кредитная карта"));
        _typeCombo.Items.Add(new AccountTypeOption(AccountType.SavingsAccount, "Накопительный счёт"));
        _typeCombo.Items.Add(new AccountTypeOption(AccountType.Cashless, "Безналичный"));
        _typeCombo.Items.Add(new AccountTypeOption(AccountType.Crypto, "Криптовалютный"));
        _typeCombo.Items.Add(new AccountTypeOption(AccountType.Other, "Другое"));

        var lblCurrency = new Label { Text = "Валюта (код):", Left = 16, Top = 92, Width = 130 };
        _currencyBox = new TextBox { Left = 154, Top = 88, Width = 80, MaxLength = 3, CharacterCasing = CharacterCasing.Upper };

        var lblBalance = new Label { Text = "Начальный остаток, ₽:", Left = 16, Top = 128, Width = 130 };
        _openingBalanceInput = new NumericUpDown
        {
            Left = 154,
            Top = 124,
            Width = 280,
            DecimalPlaces = 2,
            Maximum = 1_000_000_000m,
            Minimum = 0
        };

        var lblColor = new Label { Text = "Цвет:", Left = 16, Top = 164, Width = 130 };
        _colorPreview = new Panel
        {
            Left = 154,
            Top = 160,
            Width = 40,
            Height = 26,
            BorderStyle = BorderStyle.FixedSingle
        };
        _pickColorButton = new Button
        {
            Text = "Выбрать...",
            Left = 200,
            Top = 160,
            Width = 100,
            Height = 26
        };
        _pickColorButton.Click += OnPickColor;

        _errorLabel = new Label
        {
            Left = 16,
            Top = 200,
            Width = 418,
            Height = 56,
            ForeColor = Color.FromArgb(198, 40, 40),
            Font = new Font("Segoe UI", 9F, FontStyle.Italic)
        };

        _okButton = new Button
        {
            Text = "Сохранить",
            Left = 260,
            Top = 270,
            Width = 90,
            Height = 32,
            DialogResult = DialogResult.None
        };
        _okButton.Click += OnOkClick;

        _cancelButton = new Button
        {
            Text = "Отмена",
            Left = 356,
            Top = 270,
            Width = 90,
            Height = 32,
            DialogResult = DialogResult.Cancel
        };

        AcceptButton = _okButton;
        CancelButton = _cancelButton;

        Controls.AddRange(new Control[]
        {
            lblName, _nameBox,
            lblType, _typeCombo,
            lblCurrency, _currencyBox,
            lblBalance, _openingBalanceInput,
            lblColor, _colorPreview, _pickColorButton,
            _errorLabel, _okButton, _cancelButton
        });

        ResumeLayout(false);
    }

    private void OnPickColor(object? sender, EventArgs e)
    {
        using var dlg = new ColorDialog
        {
            Color = ColorTranslator.FromHtml(_selectedColor),
            FullOpen = true,
            AnyColor = true
        };
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _selectedColor = $"#{dlg.Color.R:X2}{dlg.Color.G:X2}{dlg.Color.B:X2}";
            UpdateColorPreview();
        }
    }

    private void UpdateColorPreview()
    {
        try { _colorPreview.BackColor = ColorTranslator.FromHtml(_selectedColor); }
        catch { _colorPreview.BackColor = Color.SteelBlue; }
    }

    private void OnOkClick(object? sender, EventArgs e)
    {
        _errorLabel.Text = string.Empty;
        var name = _nameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            _errorLabel.Text = "Введите название счёта.";
            return;
        }
        if (_typeCombo.SelectedItem is not AccountTypeOption typeOption)
        {
            _errorLabel.Text = "Выберите тип счёта.";
            return;
        }
        var type = typeOption.Value;
        var currency = (_currencyBox.Text ?? string.Empty).Trim().ToUpperInvariant();
        if (currency.Length != 3)
        {
            _errorLabel.Text = "Код валюты должен состоять из 3 символов (например, RUB).";
            return;
        }

        Result = new AccountEditResult(name, type, _selectedColor, currency, _openingBalanceInput.Value);
        DialogResult = DialogResult.OK;
        Close();
    }
}
