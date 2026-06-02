using CommunityToolkit.Mvvm.ComponentModel;
using FinTracker.Core.Enums;
using FinTracker.Core.Models;

namespace FinTracker.UI.ViewModels;

public sealed partial class AccountViewModel : ObservableObject
{
    public Account Model { get; }

    public AccountViewModel(Account model)
    {
        Model = model;
    }

    public Guid Id => Model.Id;
    public string Name => Model.Name;
    public AccountType Type => Model.Type;
    public string TypeName => Type switch
    {
        AccountType.Cash => "Наличные",
        AccountType.DebitCard => "Дебетовая карта",
        AccountType.CreditCard => "Кредитная карта",
        AccountType.SavingsAccount => "Накопительный счёт",
        AccountType.Cashless => "Безналичный",
        AccountType.Crypto => "Криптовалютный",
        _ => "Другое"
    };
    public string Color => Model.Color;
    public string Currency => Model.Currency;
    public decimal OpeningBalance => Model.OpeningBalance;
    public bool IsArchived => Model.IsArchived;
    public string StatusName => IsArchived ? "В архиве" : "Активен";
}
