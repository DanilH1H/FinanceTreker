using FinTracker.Core.Enums;
using FinTracker.Core.Models;

namespace FinTracker.Core.Services;

public sealed record CategorySlice(string CategoryName, string Color, decimal Amount, int Count);

public sealed record DailyPoint(DateOnly Date, decimal Income, decimal Expense);

public sealed record MonthlyPoint(int Year, int Month, decimal Income, decimal Expense);

public sealed record AccountBalance(Guid AccountId, string AccountName, string Color, decimal Balance);

public sealed record PeriodSummary(
    decimal TotalIncome,
    decimal TotalExpense,
    decimal NetChange,
    int TransactionCount,
    DateOnly From,
    DateOnly To);

public interface IAnalyticsService
{
    PeriodSummary Summarize(IEnumerable<Transaction> transactions, DateOnly from, DateOnly to);
    IReadOnlyList<CategorySlice> GroupByCategory(
        IEnumerable<Transaction> transactions,
        IEnumerable<Category> categories,
        TransactionType type);
    IReadOnlyList<DailyPoint> GroupByDay(IEnumerable<Transaction> transactions, DateOnly from, DateOnly to);
    IReadOnlyList<MonthlyPoint> GroupByMonth(IEnumerable<Transaction> transactions, int monthCount);
    IReadOnlyList<AccountBalance> ComputeAccountBalances(
        IEnumerable<Account> accounts,
        IEnumerable<Transaction> transactions);
}
