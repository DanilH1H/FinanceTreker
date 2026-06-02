using System.Drawing;
using FinTracker.Core.Enums;
using FinTracker.Core.Models;
using FinTracker.UI.Services;

namespace FinTracker.UI.Forms;

internal sealed class CategoryEditForm : Form
{
    private readonly Category? _existing;
    private string _selectedColor = "#1976D2";

    private TextBox _nameBox = null!;
    private ComboBox _typeCombo = null!;
    private Panel _colorPreview = null!;
    private Button _pickColorButton = null!;
    private Label _errorLabel = null!;
    private Button _okButton = null!;
    private Button _cancelButton = null!;

    public CategoryEditResult? Result { get; private set; }

    public CategoryEditForm(Category? existing, CategoryType? defaultType)
    {
        _existing = existing;
        InitializeLayout();
        if (existing is not null)
        {
            _nameBox.Text = existing.Name;
            _typeCombo.SelectedIndex = existing.Type == CategoryType.Income ? 1 : 0;
            _selectedColor = existing.Color;
        }
        else
        {
            _typeCombo.SelectedIndex = defaultType == CategoryType.Income ? 1 : 0;
        }
        UpdateColorPreview();
        Text = existing is null ? "Новая категория" : "Редактирование категории";
    }

    private void InitializeLayout()
    {
        SuspendLayout();
        ClientSize = new Size(440, 240);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9F);

        var lblName = new Label { Text = "Название:", Left = 16, Top = 20, Width = 130 };
        _nameBox = new TextBox { Left = 154, Top = 16, Width = 260 };

        var lblType = new Label { Text = "Тип:", Left = 16, Top = 56, Width = 130 };
        _typeCombo = new ComboBox
        {
            Left = 154,
            Top = 52,
            Width = 260,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _typeCombo.Items.Add("Расход");
        _typeCombo.Items.Add("Доход");

        var lblColor = new Label { Text = "Цвет:", Left = 16, Top = 92, Width = 130 };
        _colorPreview = new Panel
        {
            Left = 154,
            Top = 88,
            Width = 40,
            Height = 26,
            BorderStyle = BorderStyle.FixedSingle
        };
        _pickColorButton = new Button
        {
            Text = "Выбрать...",
            Left = 200,
            Top = 88,
            Width = 100,
            Height = 26
        };
        _pickColorButton.Click += OnPickColor;

        _errorLabel = new Label
        {
            Left = 16,
            Top = 128,
            Width = 398,
            Height = 40,
            ForeColor = Color.FromArgb(198, 40, 40),
            Font = new Font("Segoe UI", 9F, FontStyle.Italic)
        };

        _okButton = new Button
        {
            Text = "Сохранить",
            Left = 240,
            Top = 188,
            Width = 90,
            Height = 32,
            DialogResult = DialogResult.None
        };
        _okButton.Click += OnOkClick;

        _cancelButton = new Button
        {
            Text = "Отмена",
            Left = 336,
            Top = 188,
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
            _errorLabel.Text = "Введите название категории.";
            return;
        }
        var type = _typeCombo.SelectedIndex == 1 ? CategoryType.Income : CategoryType.Expense;
        Result = new CategoryEditResult(name, type, _selectedColor);
        DialogResult = DialogResult.OK;
        Close();
    }
}
