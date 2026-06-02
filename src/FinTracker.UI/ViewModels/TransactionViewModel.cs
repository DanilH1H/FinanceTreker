using CommunityToolkit.Mvvm.ComponentModel;
using FinTracker.Core.Enums;
using FinTracker.Core.Models;

namespace FinTracker.UI.ViewModels;

public sealed partial class TransactionViewModel : ObservableObject
{
    public Transaction Model { get; }

    public TransactionViewModel(Transaction model)
    {
        Model = model;
    }

    public Guid Id => Model.Id;
    public DateOnly Date => Model.Date;
    public string DateText => Date.ToString("dd.MM.yyyy");
    public decimal Amount => Model.Amount;
    public string AmountText => FormatAmount(Amount);
    public TransactionType Type => Model.Type;
    public string TypeName => Type == TransactionType.Income ? "Доход" : "Расход";
    public bool IsExpense => Type == TransactionType.Expense;
    public string SignText => Type == TransactionType.Income ? "+" : "−";
    public string Color => Type == TransactionType.Income ? "#2E7D32" : "#C62828";
    public Guid AccountId => Model.AccountId;
    public string AccountName { get; set; } = string.Empty;
    public Guid CategoryId => Model.CategoryId;
    public string CategoryName { get; set; } = string.Empty;
    public string CategoryColor { get; set; } = "#9E9E9E";
    public string Description => Model.Description;
    public string DescriptionText => string.IsNullOrWhiteSpace(Description) ? "—" : Description;

    private static string FormatAmount(decimal value) => string.Format(System.Globalization.CultureInfo.GetCultureInfo("ru-RU"), "{0:N2} ₽", value);
}
