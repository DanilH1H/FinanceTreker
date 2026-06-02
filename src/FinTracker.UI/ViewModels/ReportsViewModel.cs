using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinTracker.Core.Enums;
using FinTracker.Core.Interfaces;
using FinTracker.Core.Models;
using FinTracker.Core.Services;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace FinTracker.UI.ViewModels;

public sealed partial class ReportsViewModel : ObservableObject
{
    private readonly IAnalyticsService _analytics;
    private readonly IDateTimeProvider _dateTime;
    private List<Transaction> _transactions = new();
    private List<Category> _categories = new();

    public ReportsViewModel(IAnalyticsService analytics, IDateTimeProvider dateTime)
    {
        _analytics = analytics;
        _dateTime = dateTime;
        _from = new DateOnly(dateTime.Today.Year, dateTime.Today.Month, 1);
        _to = dateTime.Today;
        _pieType = CategoryType.Expense;
    }

    [ObservableProperty]
    private DateOnly _from;

    [ObservableProperty]
    private DateOnly _to;

    [ObservableProperty]
    private CategoryType _pieType;

    public ObservableCollection<ISeries> CategorySeries { get; } = new();
    public ObservableCollection<ISeries> DailySeries { get; } = new();
    public ObservableCollection<ICartesianAxis> DailyXAxes { get; } = new();
    public ObservableCollection<ICartesianAxis> DailyYAxes { get; } = new();
    public ObservableCollection<ISeries> MonthlySeries { get; } = new();
    public ObservableCollection<ICartesianAxis> MonthlyXAxes { get; } = new();
    public ObservableCollection<ICartesianAxis> MonthlyYAxes { get; } = new();

    public string Title => $"Отчёты · {From:dd.MM.yyyy} — {To:dd.MM.yyyy}";

    public void UpdateData(IEnumerable<Transaction> transactions, IEnumerable<Category> categories)
    {
        _transactions = transactions.ToList();
        _categories = categories.ToList();
        Recalculate();
    }

    partial void OnFromChanged(DateOnly value) => Recalculate();
    partial void OnToChanged(DateOnly value) => Recalculate();
    partial void OnPieTypeChanged(CategoryType value) => RecalculateCategory();

    [RelayCommand]
    public void SetThisMonth()
    {
        From = new DateOnly(_dateTime.Today.Year, _dateTime.Today.Month, 1);
        To = _dateTime.Today;
    }

    [RelayCommand]
    public void SetLastMonth()
    {
        var today = _dateTime.Today;
        var firstThisMonth = new DateOnly(today.Year, today.Month, 1);
        var firstPrevMonth = firstThisMonth.AddMonths(-1);
        var lastPrevMonth = firstThisMonth.AddDays(-1);
        From = firstPrevMonth;
        To = lastPrevMonth;
    }

    [RelayCommand]
    public void SetLast3Months()
    {
        var today = _dateTime.Today;
        From = new DateOnly(today.Year, today.Month, 1).AddMonths(-2);
        To = today;
    }

    private void Recalculate()
    {
        RecalculateCategory();
        RecalculateDaily();
        RecalculateMonthly();
        OnPropertyChanged(nameof(Title));
    }

    private void RecalculateCategory()
    {
        CategorySeries.Clear();
        var slices = _analytics.GroupByCategory(_transactions, _categories,
            PieType == CategoryType.Income ? TransactionType.Income : TransactionType.Expense);
        foreach (var s in slices)
        {
            CategorySeries.Add(new PieSeries<decimal>
            {
                Name = s.CategoryName,
                Values = new[] { s.Amount },
                Fill = new SolidColorPaint(SKColor.Parse(s.Color)),
                DataLabelsSize = 12,
                DataLabelsFormatter = point =>
                    $"{s.CategoryName}\n{point.Coordinate.PrimaryValue.ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))} ₽",
                ToolTipLabelFormatter = point =>
                    $"{s.CategoryName}: {point.Coordinate.PrimaryValue.ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))} ₽"
            });
        }
    }

    private void RecalculateDaily()
    {
        DailySeries.Clear();
        DailyXAxes.Clear();
        DailyYAxes.Clear();

        var days = _analytics.GroupByDay(_transactions, From, To);

        var incomeValues = days.Select(d => new ObservableValue((double)d.Income)).ToArray();
        var expenseValues = days.Select(d => new ObservableValue((double)d.Expense)).ToArray();

        DailySeries.Add(new ColumnSeries<ObservableValue>
        {
            Name = "Доход",
            Values = incomeValues,
            Fill = new SolidColorPaint(SKColor.Parse("#2E7D32")),
            MaxBarWidth = 18
        });
        DailySeries.Add(new ColumnSeries<ObservableValue>
        {
            Name = "Расход",
            Values = expenseValues,
            Fill = new SolidColorPaint(SKColor.Parse("#C62828")),
            MaxBarWidth = 18
        });

        var labels = days.Select(d => d.Date.ToString("dd.MM")).ToArray();
        DailyXAxes.Add(new Axis
        {
            Labels = labels,
            LabelsRotation = 45,
            NamePaint = new SolidColorPaint(SKColors.Black),
            Name = "Дата"
        });
        DailyYAxes.Add(new Axis
        {
            Name = "₽",
            NamePaint = new SolidColorPaint(SKColors.Black),
            MinLimit = 0,
            Labeler = v => v.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))
        });
    }

    private void RecalculateMonthly()
    {
        MonthlySeries.Clear();
        MonthlyXAxes.Clear();
        MonthlyYAxes.Clear();

        var months = _analytics.GroupByMonth(_transactions, 6);
        var incomeValues = months.Select(m => new ObservableValue((double)m.Income)).ToArray();
        var expenseValues = months.Select(m => new ObservableValue((double)m.Expense)).ToArray();

        MonthlySeries.Add(new LineSeries<ObservableValue>
        {
            Name = "Доход",
            Values = incomeValues,
            Stroke = new SolidColorPaint(SKColor.Parse("#2E7D32")) { StrokeThickness = 3 },
            GeometryStroke = new SolidColorPaint(SKColor.Parse("#2E7D32")) { StrokeThickness = 3 },
            GeometrySize = 8,
            Fill = null
        });
        MonthlySeries.Add(new LineSeries<ObservableValue>
        {
            Name = "Расход",
            Values = expenseValues,
            Stroke = new SolidColorPaint(SKColor.Parse("#C62828")) { StrokeThickness = 3 },
            GeometryStroke = new SolidColorPaint(SKColor.Parse("#C62828")) { StrokeThickness = 3 },
            GeometrySize = 8,
            Fill = null
        });

        var labels = months.Select(m => $"{m.Month:D2}.{m.Year % 100:D2}").ToArray();
        MonthlyXAxes.Add(new Axis
        {
            Labels = labels,
            Name = "Месяц",
            NamePaint = new SolidColorPaint(SKColors.Black)
        });
        MonthlyYAxes.Add(new Axis
        {
            Name = "₽",
            NamePaint = new SolidColorPaint(SKColors.Black),
            MinLimit = 0,
            Labeler = v => v.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))
        });
    }
}
