using FinTracker.Core.Enums;
using FinTracker.Core.Models;

namespace FinTracker.Core.Services;

public sealed class AnalyticsService : IAnalyticsService
{
    public PeriodSummary Summarize(IEnumerable<Transaction> transactions, DateOnly from, DateOnly to)
    {
        ArgumentNullException.ThrowIfNull(transactions);

        decimal income = 0m, expense = 0m;
        int count = 0;
        foreach (var t in transactions)
        {
            if (t.Date < from || t.Date > to) continue;
            count++;
            if (t.Type == TransactionType.Income) income += t.Amount;
            else expense += t.Amount;
        }
        return new PeriodSummary(income, expense, income - expense, count, from, to);
    }

    public IReadOnlyList<CategorySlice> GroupByCategory(
        IEnumerable<Transaction> transactions,
        IEnumerable<Category> categories,
        TransactionType type)
    {
        ArgumentNullException.ThrowIfNull(transactions);
        ArgumentNullException.ThrowIfNull(categories);

        var lookup = categories.ToDictionary(c => c.Id, c => c);

        return transactions
            .Where(t => t.Type == type)
            .GroupBy(t => t.CategoryId)
            .Select(g =>
            {
                lookup.TryGetValue(g.Key, out var cat);
                return new CategorySlice(
                    CategoryName: cat?.Name ?? "Без категории",
                    Color: cat?.Color ?? "#9E9E9E",
                    Amount: g.Sum(x => x.Amount),
                    Count: g.Count());
            })
            .OrderByDescending(x => x.Amount)
            .ToList();
    }

    public IReadOnlyList<DailyPoint> GroupByDay(IEnumerable<Transaction> transactions, DateOnly from, DateOnly to)
    {
        ArgumentNullException.ThrowIfNull(transactions);

        var days = new Dictionary<DateOnly, (decimal income, decimal expense)>();
        for (var d = from; d <= to; d = d.AddDays(1))
            days[d] = (0m, 0m);

        foreach (var t in transactions)
        {
            if (t.Date < from || t.Date > to) continue;
            var current = days[t.Date];
            if (t.Type == TransactionType.Income) current.income += t.Amount;
            else current.expense += t.Amount;
            days[t.Date] = current;
        }

        return days
            .OrderBy(kv => kv.Key)
            .Select(kv => new DailyPoint(kv.Key, kv.Value.income, kv.Value.expense))
            .ToList();
    }

    public IReadOnlyList<MonthlyPoint> GroupByMonth(IEnumerable<Transaction> transactions, int monthCount)
    {
        ArgumentNullException.ThrowIfNull(transactions);
        if (monthCount <= 0) monthCount = 1;

        var today = DateOnly.FromDateTime(DateTime.Today);
        var start = new DateOnly(today.Year, today.Month, 1).AddMonths(-(monthCount - 1));

        var months = new Dictionary<(int y, int m), (decimal income, decimal expense)>();
        for (var d = start; d <= today; d = d.AddMonths(1))
            months[(d.Year, d.Month)] = (0m, 0m);

        foreach (var t in transactions)
        {
            if (t.Date < start) continue;
            var key = (t.Date.Year, t.Date.Month);
            if (!months.ContainsKey(key)) continue;
            var cur = months[key];
            if (t.Type == TransactionType.Income) cur.income += t.Amount;
            else cur.expense += t.Amount;
            months[key] = cur;
        }

        return months
            .OrderBy(kv => kv.Key.y).ThenBy(kv => kv.Key.m)
            .Select(kv => new MonthlyPoint(kv.Key.y, kv.Key.m, kv.Value.income, kv.Value.expense))
            .ToList();
    }

    public IReadOnlyList<AccountBalance> ComputeAccountBalances(
        IEnumerable<Account> accounts,
        IEnumerable<Transaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(accounts);
        ArgumentNullException.ThrowIfNull(transactions);

        var deltas = transactions
            .GroupBy(t => t.AccountId)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(t => t.Type == TransactionType.Income ? t.Amount : -t.Amount));

        return accounts
            .Where(a => !a.IsArchived)
            .Select(a =>
            {
                var delta = deltas.TryGetValue(a.Id, out var v) ? v : 0m;
                return new AccountBalance(a.Id, a.Name, a.Color, a.OpeningBalance + delta);
            })
            .OrderByDescending(x => x.Balance)
            .ToList();
    }
}
