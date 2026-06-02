using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using FinTracker.Core.Enums;
using FinTracker.Core.Interfaces;
using FinTracker.Core.Services;
using FinTracker.UI.ViewModels;
using LiveChartsCore.SkiaSharpView.WinForms;

namespace FinTracker.UI.Forms;

public sealed class MainForm : Form
{
    private readonly MainViewModel _vm;
    private readonly ReportsViewModel _reportsVm;

    private TabControl _tabs = null!;
    private StatusStrip _statusStrip = null!;
    private ToolStripStatusLabel _statusLabel = null!;
    private MenuStrip _menu = null!;
    private Label _nameLabel = null!;
    private Label _topBalanceLabel = null!;
    private Label _topIncomeLabel = null!;
    private Label _topExpenseLabel = null!;
    private System.Windows.Forms.Timer _searchDebounce = null!;

    // Transactions tab
    private DateTimePicker _txFromPicker = null!;
    private DateTimePicker _txToPicker = null!;
    private Button _txTodayButton = null!;
    private Button _txThisMonthButton = null!;
    private Button _txAllTimeButton = null!;
    private ComboBox _txTypeFilter = null!;
    private ComboBox _txAccountFilter = null!;
    private TextBox _txSearchBox = null!;
    private DataGridView _txGrid = null!;
    private Button _txAddButton = null!;
    private Button _txEditButton = null!;
    private Button _txDeleteButton = null!;
    private Button _txResetFiltersButton = null!;
    private BindingSource _txBindingSource = null!;
    private ToolStripMenuItem _txContextEdit = null!;
    private ToolStripMenuItem _txContextDelete = null!;

    // Accounts tab
    private DataGridView _accGrid = null!;
    private Button _accAddButton = null!;
    private Button _accEditButton = null!;
    private Button _accDeleteButton = null!;
    private BindingSource _accBindingSource = null!;

    // Categories tab
    private DataGridView _catGrid = null!;
    private Button _catAddButton = null!;
    private Button _catEditButton = null!;
    private Button _catDeleteButton = null!;
    private BindingSource _catBindingSource = null!;

    // Reports tab
    private DateTimePicker _repFromPicker = null!;
    private DateTimePicker _repToPicker = null!;
    private ComboBox _repPieType = null!;
    private Button _repThisMonth = null!;
    private Button _repLastMonth = null!;
    private Button _repLast3 = null!;
    private PieChart _pieChart = null!;
    private CartesianChart _dailyChart = null!;
    private CartesianChart _monthlyChart = null!;

    public MainForm(MainViewModel vm, IAnalyticsService analytics, IDateTimeProvider dateTime)
    {
        _vm = vm;
        _reportsVm = new ReportsViewModel(analytics, dateTime);
        InitializeLayout();
        WireBindings();
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await LoadAsync();
    }

    private void InitializeLayout()
    {
        SuspendLayout();
        Text = "Финансовый трекер";
        Icon = null;
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1000, 640);
        BackColor = Color.WhiteSmoke;
        Font = new Font("Segoe UI", 9F);

        _menu = BuildMenu();
        MainMenuStrip = _menu;
        Controls.Add(_menu);

        Controls.Add(BuildTopBar());

        _tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Padding = new Point(12, 6)
        };
        AddTab("Операции", BuildTransactionsTab());
        AddTab("Счета", BuildAccountsTab());
        AddTab("Категории", BuildCategoriesTab());
        AddTab("Отчёты", BuildReportsTab());
        Controls.Add(_tabs);

        _statusStrip = new StatusStrip();
        _statusLabel = new ToolStripStatusLabel { Text = "Готово", Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        _statusStrip.Items.Add(_statusLabel);
        Controls.Add(_statusStrip);

        _searchDebounce = new System.Windows.Forms.Timer { Interval = 200 };
        _searchDebounce.Tick += (_, _) => { _searchDebounce.Stop(); _vm.SearchText = _txSearchBox.Text; };

        ResumeLayout(false);
        PerformLayout();
    }

    private Control BuildTopBar()
    {
        var bar = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.FromArgb(245, 247, 250),
            Padding = new Padding(0),
            Margin = Padding.Empty,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bar.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var menuHost = new Panel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Top,
            BackColor = Color.FromArgb(245, 247, 250),
            Padding = Padding.Empty,
            Margin = Padding.Empty
        };
        menuHost.Controls.Add(_menu);
        bar.Controls.Add(menuHost, 0, 0);

        _nameLabel = new Label
        {
            Text = "Голованов Даниил",
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(245, 247, 250),
            ForeColor = Color.FromArgb(33, 37, 41)
        };
        bar.Controls.Add(_nameLabel, 1, 0);

        var balancePanel = new TableLayoutPanel
        {
            ColumnCount = 3,
            RowCount = 1,
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.FromArgb(245, 247, 250),
            Padding = new Padding(8, 4, 12, 4),
            Margin = Padding.Empty
        };
        balancePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        balancePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        balancePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var balanceFont = new Font("Segoe UI", 11.5F, FontStyle.Bold);
        _topBalanceLabel = new Label
        {
            Text = "Баланс: 0,00 ₽",
            Font = balanceFont,
            AutoSize = true,
            Margin = new Padding(0, 0, 16, 0),
            ForeColor = Color.FromArgb(46, 125, 50)
        };
        _topIncomeLabel = new Label
        {
            Text = "Доход: 0,00 ₽",
            Font = balanceFont,
            AutoSize = true,
            Margin = new Padding(0, 0, 16, 0),
            ForeColor = Color.FromArgb(46, 125, 50)
        };
        _topExpenseLabel = new Label
        {
            Text = "Расход: 0,00 ₽",
            Font = balanceFont,
            AutoSize = true,
            ForeColor = Color.FromArgb(198, 40, 40)
        };
        balancePanel.Controls.Add(_topBalanceLabel, 0, 0);
        balancePanel.Controls.Add(_topIncomeLabel, 1, 0);
        balancePanel.Controls.Add(_topExpenseLabel, 2, 0);
        bar.Controls.Add(balancePanel, 2, 0);

        return bar;
    }

    private void AddTab(string title, TabPage page)
    {
        page.Text = title;
        _tabs.TabPages.Add(page);
    }

    private static ContextMenuStrip BuildGridContextMenu(
        out ToolStripMenuItem editItem,
        out ToolStripMenuItem deleteItem,
        out ToolStripMenuItem archiveItem,
        string archiveText = "📦 В архив / Из архива")
    {
        var menu = new ContextMenuStrip();
        editItem = new ToolStripMenuItem("✏️ Редактировать");
        deleteItem = new ToolStripMenuItem("🗑 Удалить");
        archiveItem = new ToolStripMenuItem(archiveText);
        menu.Items.Add(editItem);
        menu.Items.Add(deleteItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(archiveItem);
        return menu;
    }

    private void OnGridMouseDown(object? sender, MouseEventArgs e)
    {
        if (sender is not DataGridView grid) return;
        if (e.Button != MouseButtons.Right) return;
        var hit = grid.HitTest(e.X, e.Y);
        if (hit.RowIndex < 0) return;
        if (hit.RowIndex < grid.Rows.Count)
        {
            grid.ClearSelection();
            grid.Rows[hit.RowIndex].Selected = true;
            grid.CurrentCell = grid.Rows[hit.RowIndex].Cells[Math.Max(0, hit.ColumnIndex)];
        }
    }

    private MenuStrip BuildMenu()
    {
        var menu = new MenuStrip();
        var file = new ToolStripMenuItem("&Файл");
        var reload = new ToolStripMenuItem("Перезагрузить данные") { ShortcutKeys = Keys.F5 };
        reload.Click += async (_, _) => await LoadAsync();
        var exit = new ToolStripMenuItem("Выход") { ShortcutKeys = Keys.Alt | Keys.F4 };
        exit.Click += (_, _) => Close();
        file.DropDownItems.AddRange(new ToolStripItem[] { reload, new ToolStripSeparator(), exit });

        var help = new ToolStripMenuItem("&Справка");
        var about = new ToolStripMenuItem("О программе");
        about.Click += (_, _) => MessageBox.Show(
            "Финансовый трекер\n\nПростая программа учёта личных финансов.\n.NET 10 + WinForms + LiveCharts2.",
            "О программе", MessageBoxButtons.OK, MessageBoxIcon.Information);
        help.DropDownItems.Add(about);

        menu.Items.AddRange(new ToolStripItem[] { file, help });
        return menu;
    }

    private TabPage BuildTransactionsTab()
    {
        var tab = new TabPage { BackColor = Color.White };

        var filterPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 92,
            ColumnCount = 12,
            RowCount = 3,
            Padding = new Padding(8),
            BackColor = Color.FromArgb(245, 247, 250)
        };
        for (int i = 0; i < 12; i++) filterPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var lblFrom = new Label { Text = "Период с:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(4, 8, 4, 4) };
        _txFromPicker = new DateTimePicker { Format = DateTimePickerFormat.Short, Anchor = AnchorStyles.Left, Width = 130, Margin = new Padding(2, 4, 4, 4) };
        var lblTo = new Label { Text = "по:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(8, 8, 4, 4) };
        _txToPicker = new DateTimePicker { Format = DateTimePickerFormat.Short, Anchor = AnchorStyles.Left, Width = 130, Margin = new Padding(2, 4, 4, 4) };
        _txTodayButton = new Button { Text = "Сегодня", AutoSize = true, Margin = new Padding(4, 4, 4, 4) };
        _txThisMonthButton = new Button { Text = "Этот месяц", AutoSize = true, Margin = new Padding(4, 4, 4, 4) };
        _txAllTimeButton = new Button { Text = "Всё время", AutoSize = true, Margin = new Padding(4, 4, 4, 4) };

        var lblType = new Label { Text = "Тип:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(4, 4, 4, 4) };
        _txTypeFilter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Anchor = AnchorStyles.Left, Width = 120, Margin = new Padding(2, 0, 4, 4) };
        _txTypeFilter.Items.Add(new TypeFilterOption(null, "Все"));
        _txTypeFilter.Items.Add(new TypeFilterOption(TransactionType.Expense, "Расходы"));
        _txTypeFilter.Items.Add(new TypeFilterOption(TransactionType.Income, "Доходы"));
        _txTypeFilter.DisplayMember = nameof(TypeFilterOption.Display);
        _txTypeFilter.ValueMember = nameof(TypeFilterOption.Value);
        _txTypeFilter.SelectedIndex = 0;

        var lblAccount = new Label { Text = "Счёт:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(8, 4, 4, 4) };
        _txAccountFilter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Anchor = AnchorStyles.Left, Width = 180, Margin = new Padding(2, 0, 4, 4) };
        _txAccountFilter.Items.Add(new AccountFilterItem(null, "Все счета"));
        _txAccountFilter.DisplayMember = nameof(AccountFilterItem.Display);
        _txAccountFilter.ValueMember = nameof(AccountFilterItem.Id);
        _txAccountFilter.SelectedIndex = 0;

        var lblSearch = new Label { Text = "Поиск:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(4, 4, 4, 4) };
        _txSearchBox = new TextBox { Anchor = AnchorStyles.Left | AnchorStyles.Right, Width = 280, Margin = new Padding(2, 0, 4, 4) };
        _txSearchBox.PlaceholderText = "Описание...";
        _txResetFiltersButton = new Button { Text = "✖ Сбросить", AutoSize = true, Margin = new Padding(4, 0, 4, 4) };

        filterPanel.Controls.Add(lblFrom, 0, 0);
        filterPanel.Controls.Add(_txFromPicker, 1, 0);
        filterPanel.Controls.Add(lblTo, 2, 0);
        filterPanel.Controls.Add(_txToPicker, 3, 0);
        filterPanel.Controls.Add(_txTodayButton, 4, 0);
        filterPanel.Controls.Add(_txThisMonthButton, 5, 0);
        filterPanel.Controls.Add(_txAllTimeButton, 6, 0);
        filterPanel.Controls.Add(lblType, 0, 1);
        filterPanel.Controls.Add(_txTypeFilter, 1, 1);
        filterPanel.Controls.Add(lblAccount, 2, 1);
        filterPanel.Controls.Add(_txAccountFilter, 3, 1);
        filterPanel.SetColumnSpan(_txAccountFilter, 2);
        filterPanel.Controls.Add(lblSearch, 5, 1);
        filterPanel.Controls.Add(_txSearchBox, 6, 1);
        filterPanel.SetColumnSpan(_txSearchBox, 4);
        filterPanel.Controls.Add(_txResetFiltersButton, 10, 1);
        filterPanel.SetColumnSpan(_txResetFiltersButton, 2);

        var actionPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(8, 6, 8, 6),
            BackColor = Color.White
        };
        _txAddButton = new Button { Text = "➕ Добавить", AutoSize = true, Margin = new Padding(4) };
        _txEditButton = new Button { Text = "✏️ Редактировать", AutoSize = true, Margin = new Padding(4) };
        _txDeleteButton = new Button { Text = "🗑 Удалить", AutoSize = true, Margin = new Padding(4) };
        actionPanel.Controls.AddRange(new Control[] { _txAddButton, _txEditButton, _txDeleteButton });

        _txGrid = BuildBaseGrid();
        _txBindingSource = new BindingSource { DataSource = _vm.TransactionItems };
        _txGrid.DataSource = _txBindingSource;
        ConfigureTransactionColumns(_txGrid);
        _txGrid.ContextMenuStrip = BuildGridContextMenu(out var txEdit, out var txDelete, out _);
        _txContextEdit = txEdit;
        _txContextDelete = txDelete;
        // archiveItem intentionally unused for transactions

        var gridPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        gridPanel.Controls.Add(_txGrid);

        tab.Controls.Add(gridPanel);
        tab.Controls.Add(actionPanel);
        tab.Controls.Add(filterPanel);
        return tab;
    }

    private TabPage BuildAccountsTab()
    {
        var tab = new TabPage { BackColor = Color.White };

        var actionPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(8, 6, 8, 6),
            BackColor = Color.White
        };
        _accAddButton = new Button { Text = "➕ Добавить счёт", AutoSize = true, Margin = new Padding(4) };
        _accEditButton = new Button { Text = "✏️ Редактировать", AutoSize = true, Margin = new Padding(4) };
        _accDeleteButton = new Button { Text = "🗑 Удалить", AutoSize = true, Margin = new Padding(4) };
        _accArchiveButton = new Button { Text = "📦 В архив / Из архива", AutoSize = true, Margin = new Padding(4) };
        actionPanel.Controls.AddRange(new Control[] { _accAddButton, _accEditButton, _accDeleteButton, _accArchiveButton });

        _accGrid = BuildBaseGrid();
        _accBindingSource = new BindingSource { DataSource = _vm.AccountItems };
        _accGrid.DataSource = _accBindingSource;
        ConfigureAccountColumns(_accGrid);
        _accGrid.ContextMenuStrip = BuildGridContextMenu(out var accEdit, out var accDelete, out var accArchive);
        _accContextEdit = accEdit;
        _accContextDelete = accDelete;
        _accContextArchive = accArchive;

        var gridPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        gridPanel.Controls.Add(_accGrid);

        tab.Controls.Add(gridPanel);
        tab.Controls.Add(actionPanel);
        return tab;
    }

    private Button _accArchiveButton = null!;
    private Button _catArchiveButton = null!;
    private ToolStripMenuItem _accContextEdit = null!;
    private ToolStripMenuItem _accContextDelete = null!;
    private ToolStripMenuItem _accContextArchive = null!;
    private ToolStripMenuItem _catContextEdit = null!;
    private ToolStripMenuItem _catContextDelete = null!;
    private ToolStripMenuItem _catContextArchive = null!;

    private TabPage BuildCategoriesTab()
    {
        var tab = new TabPage { BackColor = Color.White };

        var actionPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(8, 6, 8, 6),
            BackColor = Color.White
        };
        _catAddButton = new Button { Text = "➕ Добавить категорию", AutoSize = true, Margin = new Padding(4) };
        _catEditButton = new Button { Text = "✏️ Редактировать", AutoSize = true, Margin = new Padding(4) };
        _catDeleteButton = new Button { Text = "🗑 Удалить", AutoSize = true, Margin = new Padding(4) };
        _catArchiveButton = new Button { Text = "📦 В архив / Из архива", AutoSize = true, Margin = new Padding(4) };
        actionPanel.Controls.AddRange(new Control[] { _catAddButton, _catEditButton, _catDeleteButton, _catArchiveButton });

        _catGrid = BuildBaseGrid();
        _catBindingSource = new BindingSource { DataSource = _vm.CategoryItems };
        _catGrid.DataSource = _catBindingSource;
        ConfigureCategoryColumns(_catGrid);
        _catGrid.ContextMenuStrip = BuildGridContextMenu(out var catEdit, out var catDelete, out var catArchive);
        _catContextEdit = catEdit;
        _catContextDelete = catDelete;
        _catContextArchive = catArchive;

        var gridPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        gridPanel.Controls.Add(_catGrid);

        tab.Controls.Add(gridPanel);
        tab.Controls.Add(actionPanel);
        return tab;
    }

    private TabPage BuildReportsTab()
    {
        var tab = new TabPage { BackColor = Color.White };

        var topPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 60,
            ColumnCount = 10,
            Padding = new Padding(8),
            BackColor = Color.FromArgb(245, 247, 250)
        };
        for (int i = 0; i < 10; i++) topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var lblFromR = new Label { Text = "С:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(4, 8, 4, 4) };
        _repFromPicker = new DateTimePicker { Format = DateTimePickerFormat.Short, Margin = new Padding(2, 4, 4, 4) };
        var lblToR = new Label { Text = "По:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(8, 8, 4, 4) };
        _repToPicker = new DateTimePicker { Format = DateTimePickerFormat.Short, Margin = new Padding(2, 4, 4, 4) };
        var lblPieType = new Label { Text = "Круговая:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(8, 8, 4, 4) };
        _repPieType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130, Margin = new Padding(2, 4, 4, 4) };
        _repPieType.Items.AddRange(new object[] { CategoryType.Expense, CategoryType.Income });
        _repPieType.Format += (s, e) => e.Value = e.Value is CategoryType.Income ? "По доходам" : "По расходам";
        _repPieType.SelectedIndex = 0;
        _repThisMonth = new Button { Text = "Этот месяц", AutoSize = true, Margin = new Padding(4, 4, 4, 4) };
        _repLastMonth = new Button { Text = "Прошлый месяц", AutoSize = true, Margin = new Padding(4, 4, 4, 4) };
        _repLast3 = new Button { Text = "3 месяца", AutoSize = true, Margin = new Padding(4, 4, 4, 4) };

        topPanel.Controls.Add(lblFromR, 0, 0);
        topPanel.Controls.Add(_repFromPicker, 1, 0);
        topPanel.Controls.Add(lblToR, 2, 0);
        topPanel.Controls.Add(_repToPicker, 3, 0);
        topPanel.Controls.Add(lblPieType, 4, 0);
        topPanel.Controls.Add(_repPieType, 5, 0);
        topPanel.Controls.Add(_repThisMonth, 6, 0);
        topPanel.Controls.Add(_repLastMonth, 7, 0);
        topPanel.Controls.Add(_repLast3, 8, 0);
        topPanel.Controls.Add(new Label(), 9, 0);

        var splitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 320,
            BackColor = Color.White
        };

        var piePanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        _pieChart = new PieChart { Dock = DockStyle.Fill, BackColor = Color.White };
        piePanel.Controls.Add(_pieChart);
        splitContainer.Panel1.Controls.Add(piePanel);

        var bottomSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 600
        };
        var dailyPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        _dailyChart = new CartesianChart { Dock = DockStyle.Fill, BackColor = Color.White };
        dailyPanel.Controls.Add(_dailyChart);
        bottomSplit.Panel1.Controls.Add(dailyPanel);

        var monthlyPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        _monthlyChart = new CartesianChart { Dock = DockStyle.Fill, BackColor = Color.White };
        monthlyPanel.Controls.Add(_monthlyChart);
        bottomSplit.Panel2.Controls.Add(monthlyPanel);

        splitContainer.Panel2.Controls.Add(bottomSplit);

        tab.Controls.Add(splitContainer);
        tab.Controls.Add(topPanel);
        return tab;
    }

    private static DataGridView BuildBaseGrid()
    {
        return new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            EnableHeadersVisualStyles = false,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single,
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(238, 242, 247),
                ForeColor = Color.FromArgb(33, 37, 41),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Alignment = DataGridViewContentAlignment.MiddleLeft,
                Padding = new Padding(8, 4, 8, 4)
            },
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Font = new Font("Segoe UI", 9F),
                SelectionBackColor = Color.FromArgb(220, 235, 252),
                SelectionForeColor = Color.FromArgb(33, 37, 41),
                Padding = new Padding(8, 4, 8, 4)
            },
            AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(250, 251, 253) },
            GridColor = Color.FromArgb(224, 224, 224)
        };
    }

    private static void ConfigureTransactionColumns(DataGridView g)
    {
        g.AutoGenerateColumns = false;
        g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TransactionViewModel.DateText), HeaderText = "Дата", FillWeight = 12, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter } });
        g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TransactionViewModel.TypeName), HeaderText = "Тип", FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 9F, FontStyle.Bold) } });
        g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TransactionViewModel.AccountName), HeaderText = "Счёт", FillWeight = 22 });
        g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TransactionViewModel.CategoryName), HeaderText = "Категория", FillWeight = 22 });
        g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TransactionViewModel.AmountText), HeaderText = "Сумма", FillWeight = 14, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TransactionViewModel.DescriptionText), HeaderText = "Описание", FillWeight = 30 });
        g.CellFormatting += (s, e) =>
        {
            if (e.RowIndex < 0 || e.RowIndex >= g.Rows.Count) return;
            if (g.Rows[e.RowIndex].DataBoundItem is TransactionViewModel tx)
            {
                if (g.Columns[e.ColumnIndex].DataPropertyName == nameof(TransactionViewModel.TypeName))
                {
                    e.CellStyle!.ForeColor = ColorTranslator.FromHtml(tx.Color);
                }
                else if (g.Columns[e.ColumnIndex].DataPropertyName == nameof(TransactionViewModel.AmountText))
                {
                    e.CellStyle!.ForeColor = ColorTranslator.FromHtml(tx.Color);
                    e.CellStyle!.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
                }
            }
        };
    }

    private static void ConfigureAccountColumns(DataGridView g)
    {
        g.AutoGenerateColumns = false;
        g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(AccountViewModel.Name), HeaderText = "Название", FillWeight = 30 });
        g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(AccountViewModel.TypeName), HeaderText = "Тип", FillWeight = 22 });
        g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(AccountViewModel.Currency), HeaderText = "Валюта", FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter } });
        g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(AccountViewModel.OpeningBalance), HeaderText = "Начальный остаток", FillWeight = 18, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight, Format = "N2" } });
        g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(AccountViewModel.StatusName), HeaderText = "Статус", FillWeight = 15, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter } });
        g.CellFormatting += (s, e) =>
        {
            if (e.RowIndex < 0 || e.RowIndex >= g.Rows.Count) return;
            if (g.Rows[e.RowIndex].DataBoundItem is AccountViewModel acc)
            {
                if (g.Columns[e.ColumnIndex].DataPropertyName == nameof(AccountViewModel.Name))
                {
                    e.CellStyle!.ForeColor = ColorTranslator.FromHtml(acc.Color);
                    e.CellStyle!.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
                }
            }
        };
    }

    private static void ConfigureCategoryColumns(DataGridView g)
    {
        g.AutoGenerateColumns = false;
        g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(CategoryViewModel.Name), HeaderText = "Название", FillWeight = 35 });
        g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(CategoryViewModel.TypeName), HeaderText = "Тип", FillWeight = 20, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter } });
        g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(CategoryViewModel.StatusName), HeaderText = "Статус", FillWeight = 20, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter } });
        var colorColumn = new DataGridViewTextBoxColumn { DataPropertyName = nameof(CategoryViewModel.Color), HeaderText = "Цвет", FillWeight = 25 };
        g.Columns.Add(colorColumn);
        g.CellFormatting += (s, e) =>
        {
            if (e.RowIndex < 0 || e.RowIndex >= g.Rows.Count) return;
            if (g.Rows[e.RowIndex].DataBoundItem is CategoryViewModel cat)
            {
                if (g.Columns[e.ColumnIndex].DataPropertyName == nameof(CategoryViewModel.Name))
                {
                    e.CellStyle!.ForeColor = ColorTranslator.FromHtml(cat.Color);
                    e.CellStyle!.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
                }
                else if (g.Columns[e.ColumnIndex].DataPropertyName == nameof(CategoryViewModel.Color))
                {
                    e.CellStyle!.BackColor = ColorTranslator.FromHtml(cat.Color);
                    e.CellStyle!.ForeColor = Color.White;
                    e.CellStyle!.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
                    e.CellStyle!.Alignment = DataGridViewContentAlignment.MiddleCenter;
                }
            }
        };
    }

    private void WireBindings()
    {
        _txFromPicker.ValueChanged += (s, e) => _vm.FilterFrom = DateOnly.FromDateTime(_txFromPicker.Value);
        _txToPicker.ValueChanged += (s, e) => _vm.FilterTo = DateOnly.FromDateTime(_txToPicker.Value);
        _txTodayButton.Click += (_, _) => { var t = DateOnly.FromDateTime(DateTime.Today); _vm.FilterFrom = t; _vm.FilterTo = t; };
        _txThisMonthButton.Click += (_, _) => { _vm.FilterFrom = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1); _vm.FilterTo = DateOnly.FromDateTime(DateTime.Today); };
        _txAllTimeButton.Click += (_, _) => { _vm.FilterFrom = new DateOnly(2000, 1, 1); _vm.FilterTo = DateOnly.FromDateTime(DateTime.Today); };
        _txTypeFilter.SelectedIndexChanged += (s, e) => _vm.FilterType = _txTypeFilter.SelectedItem is TypeFilterOption opt ? opt.Value : null;
        _txAccountFilter.SelectedIndexChanged += (s, e) => _vm.FilterAccountId = _txAccountFilter.SelectedItem is AccountFilterItem afi ? afi.Id : null;
        _txSearchBox.TextChanged += (s, e) => { _searchDebounce.Stop(); _searchDebounce.Start(); };

        _txAddButton.Click += async (_, _) => await _vm.AddTransactionCommand.ExecuteAsync(null);
        _txEditButton.Click += async (_, _) => await _vm.EditTransactionCommand.ExecuteAsync(GetSelectedTransaction());
        _txDeleteButton.Click += async (_, _) => await _vm.DeleteTransactionCommand.ExecuteAsync(GetSelectedTransaction());
        _txResetFiltersButton.Click += (_, _) => _vm.ResetFiltersCommand.Execute(null);
        _txGrid.CellDoubleClick += async (_, _) => await _vm.EditTransactionCommand.ExecuteAsync(GetSelectedTransaction());
        _txContextEdit.Click += async (_, _) => await _vm.EditTransactionCommand.ExecuteAsync(GetSelectedTransaction());
        _txContextDelete.Click += async (_, _) => await _vm.DeleteTransactionCommand.ExecuteAsync(GetSelectedTransaction());
        _txGrid.MouseDown += OnGridMouseDown;

        _accAddButton.Click += async (_, _) => await _vm.AddAccountCommand.ExecuteAsync(null);
        _accEditButton.Click += async (_, _) => await _vm.EditAccountCommand.ExecuteAsync(GetSelectedAccount());
        _accDeleteButton.Click += async (_, _) => await _vm.DeleteAccountCommand.ExecuteAsync(GetSelectedAccount());
        _accArchiveButton.Click += async (_, _) => await ArchiveSelectedAccount();
        _accGrid.CellDoubleClick += async (_, _) => await _vm.EditAccountCommand.ExecuteAsync(GetSelectedAccount());
        _accContextEdit.Click += async (_, _) => await _vm.EditAccountCommand.ExecuteAsync(GetSelectedAccount());
        _accContextDelete.Click += async (_, _) => await _vm.DeleteAccountCommand.ExecuteAsync(GetSelectedAccount());
        _accContextArchive.Click += async (_, _) => await ArchiveSelectedAccount();
        _accGrid.MouseDown += OnGridMouseDown;

        _catAddButton.Click += async (_, _) => await _vm.AddCategoryCommand.ExecuteAsync(null);
        _catEditButton.Click += async (_, _) => await _vm.EditCategoryCommand.ExecuteAsync(GetSelectedCategory());
        _catDeleteButton.Click += async (_, _) => await _vm.DeleteCategoryCommand.ExecuteAsync(GetSelectedCategory());
        _catArchiveButton.Click += async (_, _) => await ArchiveSelectedCategory();
        _catGrid.CellDoubleClick += async (_, _) => await _vm.EditCategoryCommand.ExecuteAsync(GetSelectedCategory());
        _catContextEdit.Click += async (_, _) => await _vm.EditCategoryCommand.ExecuteAsync(GetSelectedCategory());
        _catContextDelete.Click += async (_, _) => await _vm.DeleteCategoryCommand.ExecuteAsync(GetSelectedCategory());
        _catContextArchive.Click += async (_, _) => await ArchiveSelectedCategory();
        _catGrid.MouseDown += OnGridMouseDown;

        _repFromPicker.ValueChanged += (s, e) => _reportsVm.From = DateOnly.FromDateTime(_repFromPicker.Value);
        _repToPicker.ValueChanged += (s, e) => _reportsVm.To = DateOnly.FromDateTime(_repToPicker.Value);
        _repPieType.SelectedIndexChanged += (s, e) => _reportsVm.PieType = (CategoryType)_repPieType.SelectedItem!;
        _repThisMonth.Click += (_, _) => _reportsVm.SetThisMonthCommand.Execute(null);
        _repLastMonth.Click += (_, _) => _reportsVm.SetLastMonthCommand.Execute(null);
        _repLast3.Click += (_, _) => _reportsVm.SetLast3MonthsCommand.Execute(null);
        _tabs.SelectedIndexChanged += OnTabChanged;

        _vm.PropertyChanged += (s, e) =>
        {
            if (InvokeRequired) { BeginInvoke(() => UpdateFromVm(e.PropertyName)); return; }
            UpdateFromVm(e.PropertyName);
        };
        _reportsVm.PropertyChanged += (s, e) =>
        {
            if (InvokeRequired) { BeginInvoke(() => UpdateReportsFromVm(e.PropertyName)); return; }
            UpdateReportsFromVm(e.PropertyName);
        };

        _vm.TransactionItems.CollectionChanged += (_, _) =>
        {
            if (InvokeRequired) { BeginInvoke(() => _txBindingSource.ResetBindings(false)); return; }
            _txBindingSource.ResetBindings(false);
        };
        _vm.AccountItems.CollectionChanged += (_, _) =>
        {
            if (InvokeRequired) { BeginInvoke(() => _accBindingSource.ResetBindings(false)); return; }
            _accBindingSource.ResetBindings(false);
        };
        _vm.CategoryItems.CollectionChanged += (_, _) =>
        {
            if (InvokeRequired) { BeginInvoke(() => _catBindingSource.ResetBindings(false)); return; }
            _catBindingSource.ResetBindings(false);
        };
        _reportsVm.CategorySeries.CollectionChanged += (_, _) =>
        {
            if (InvokeRequired) { BeginInvoke(() => UpdatePieChart()); return; }
            UpdatePieChart();
        };
        _reportsVm.DailySeries.CollectionChanged += (_, _) =>
        {
            if (InvokeRequired) { BeginInvoke(() => UpdateDailyChart()); return; }
            UpdateDailyChart();
        };
        _reportsVm.DailyXAxes.CollectionChanged += (_, _) => UpdateDailyChart();
        _reportsVm.DailyYAxes.CollectionChanged += (_, _) => UpdateDailyChart();
        _reportsVm.MonthlySeries.CollectionChanged += (_, _) => UpdateMonthlyChart();
        _reportsVm.MonthlyXAxes.CollectionChanged += (_, _) => UpdateMonthlyChart();
        _reportsVm.MonthlyYAxes.CollectionChanged += (_, _) => UpdateMonthlyChart();
    }

    private void UpdateFromVm(string? property)
    {
        switch (property)
        {
            case nameof(MainViewModel.StatusMessage):
                _statusLabel.Text = _vm.StatusMessage;
                break;
            case nameof(MainViewModel.CurrentBalance):
                _topBalanceLabel.Text = $"Баланс: {FormatRub(_vm.CurrentBalance)}";
                _topBalanceLabel.ForeColor = _vm.CurrentBalance >= 0m
                    ? Color.FromArgb(46, 125, 50)
                    : Color.FromArgb(198, 40, 40);
                break;
            case nameof(MainViewModel.MonthIncome):
                _topIncomeLabel.Text = $"Доход: {FormatRub(_vm.MonthIncome)}";
                _topIncomeLabel.ForeColor = Color.FromArgb(46, 125, 50);
                break;
            case nameof(MainViewModel.MonthExpense):
                _topExpenseLabel.Text = $"Расход: {FormatRub(_vm.MonthExpense)}";
                _topExpenseLabel.ForeColor = Color.FromArgb(198, 40, 40);
                break;
            case nameof(MainViewModel.FilterFrom):
                if (DateOnly.FromDateTime(_txFromPicker.Value) != _vm.FilterFrom)
                    _txFromPicker.Value = _vm.FilterFrom.ToDateTime(TimeOnly.MinValue);
                break;
            case nameof(MainViewModel.FilterTo):
                if (DateOnly.FromDateTime(_txToPicker.Value) != _vm.FilterTo)
                    _txToPicker.Value = _vm.FilterTo.ToDateTime(TimeOnly.MinValue);
                break;
        }
    }

    private void UpdateReportsFromVm(string? property)
    {
        switch (property)
        {
            case nameof(ReportsViewModel.From):
                if (DateOnly.FromDateTime(_repFromPicker.Value) != _reportsVm.From)
                    _repFromPicker.Value = _reportsVm.From.ToDateTime(TimeOnly.MinValue);
                break;
            case nameof(ReportsViewModel.To):
                if (DateOnly.FromDateTime(_repToPicker.Value) != _reportsVm.To)
                    _repToPicker.Value = _reportsVm.To.ToDateTime(TimeOnly.MinValue);
                break;
        }
    }

    private void UpdatePieChart()
    {
        _pieChart.Series = _reportsVm.CategorySeries.ToArray();
    }

    private void UpdateDailyChart()
    {
        _dailyChart.Series = _reportsVm.DailySeries.ToArray();
        _dailyChart.XAxes = _reportsVm.DailyXAxes.ToArray();
        _dailyChart.YAxes = _reportsVm.DailyYAxes.ToArray();
    }

    private void UpdateMonthlyChart()
    {
        _monthlyChart.Series = _reportsVm.MonthlySeries.ToArray();
        _monthlyChart.XAxes = _reportsVm.MonthlyXAxes.ToArray();
        _monthlyChart.YAxes = _reportsVm.MonthlyYAxes.ToArray();
    }

    private void OnTabChanged(object? sender, EventArgs e)
    {
        if (_tabs.SelectedIndex == 3)
        {
            _reportsVm.UpdateData(_vm.TransactionsSnapshot(), _vm.CategoriesSnapshot());
            _repFromPicker.Value = _reportsVm.From.ToDateTime(TimeOnly.MinValue);
            _repToPicker.Value = _reportsVm.To.ToDateTime(TimeOnly.MinValue);
            _repPieType.SelectedIndex = _reportsVm.PieType == CategoryType.Income ? 1 : 0;
            UpdatePieChart();
            UpdateDailyChart();
            UpdateMonthlyChart();
        }
    }

    private static string FormatRub(decimal v) => string.Format(CultureInfo.GetCultureInfo("ru-RU"), "{0:N2} ₽", v);

    private TransactionViewModel? GetSelectedTransaction()
    {
        if (_txGrid.CurrentRow?.DataBoundItem is TransactionViewModel tx) return tx;
        return null;
    }

    private AccountViewModel? GetSelectedAccount()
    {
        if (_accGrid.CurrentRow?.DataBoundItem is AccountViewModel a) return a;
        return null;
    }

    private CategoryViewModel? GetSelectedCategory()
    {
        if (_catGrid.CurrentRow?.DataBoundItem is CategoryViewModel c) return c;
        return null;
    }

    private async Task ArchiveSelectedAccount()
    {
        var acc = GetSelectedAccount();
        if (acc is null) return;
        try
        {
            await _vm.ToggleArchiveAccountAsync(acc);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось изменить статус: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task ArchiveSelectedCategory()
    {
        var cat = GetSelectedCategory();
        if (cat is null) return;
        try
        {
            await _vm.ToggleArchiveCategoryAsync(cat);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось изменить статус: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private sealed class AccountFilterItem
    {
        public Guid? Id { get; }
        public string Display { get; }
        public AccountFilterItem(Guid? id, string display) { Id = id; Display = display; }
    }

    private sealed class TypeFilterOption
    {
        public TransactionType? Value { get; }
        public string Display { get; }
        public TypeFilterOption(TransactionType? value, string display) { Value = value; Display = display; }
    }

    public async Task LoadAsync()
    {
        try
        {
            await _vm.LoadAsync();
            _txFromPicker.Value = _vm.FilterFrom.ToDateTime(TimeOnly.MinValue);
            _txToPicker.Value = _vm.FilterTo.ToDateTime(TimeOnly.MinValue);
            _txTypeFilter.SelectedIndex = 0;
            _txSearchBox.Text = string.Empty;
            _txAccountFilter.Items.Clear();
            _txAccountFilter.Items.Add(new AccountFilterItem(null, "Все счета"));
            foreach (var a in _vm.AccountsSnapshot())
                _txAccountFilter.Items.Add(new AccountFilterItem(a.Id, a.Name));
            _txAccountFilter.SelectedIndex = 0;
            _txBindingSource.ResetBindings(false);
            _accBindingSource.ResetBindings(false);
            _catBindingSource.ResetBindings(false);
            _statusLabel.Text = _vm.StatusMessage;
            UpdateFromVm(nameof(MainViewModel.CurrentBalance));
            UpdateFromVm(nameof(MainViewModel.MonthIncome));
            UpdateFromVm(nameof(MainViewModel.MonthExpense));
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
