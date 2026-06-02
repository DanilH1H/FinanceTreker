using FinTracker.Core.Enums;
using FinTracker.UI.ViewModels;

namespace FinTracker.Tests.UI;

public class AccountViewModelTests
{
    [Theory]
    [InlineData(AccountType.Cash, "Наличные")]
    [InlineData(AccountType.DebitCard, "Дебетовая карта")]
    [InlineData(AccountType.CreditCard, "Кредитная карта")]
    [InlineData(AccountType.SavingsAccount, "Накопительный счёт")]
    [InlineData(AccountType.Cashless, "Безналичный")]
    [InlineData(AccountType.Crypto, "Криптовалютный")]
    [InlineData(AccountType.Other, "Другое")]
    public void TypeName_ReturnsRussianLabel(AccountType type, string expected)
    {
        var acc = TestFactory.NewAccount("X", type);
        var vm = new AccountViewModel(acc);
        Assert.Equal(expected, vm.TypeName);
    }
}
