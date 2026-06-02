using FinTracker.Core.Enums;
using FinTracker.Core.Interfaces;
using FinTracker.Core.Models;
using FinTracker.Core.Services;
using FinTracker.Data.Repositories;
using FinTracker.Data.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace FinTracker.Data.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFinTrackerData(this IServiceCollection services, string storageFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storageFilePath);

        services.AddSingleton(_ => new JsonFileStorage(storageFilePath));
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<IAccountRepository, AccountRepository>();
        services.AddSingleton<ICategoryRepository, CategoryRepository>();
        services.AddSingleton<ITransactionRepository, TransactionRepository>();
        services.AddSingleton<IAnalyticsService, AnalyticsService>();
        services.AddSingleton<DatabaseInitializer>();
        return services;
    }
}

public sealed class DatabaseInitializer
{
    private readonly JsonFileStorage _storage;
    private readonly ICategoryRepository _categories;
    private readonly IAccountRepository _accounts;

    public DatabaseInitializer(JsonFileStorage storage, ICategoryRepository categories, IAccountRepository accounts)
    {
        _storage = storage;
        _categories = categories;
        _accounts = accounts;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await _storage.EnsureLoadedAsync(ct);

        var existingCategories = await _categories.GetAllAsync(ct);
        if (existingCategories.Count == 0)
        {
            var defaults = new (string Name, CategoryType Type, string Color)[]
            {
                ("Продукты", CategoryType.Expense, "#E53935"),
                ("Транспорт", CategoryType.Expense, "#FB8C00"),
                ("Кафе и рестораны", CategoryType.Expense, "#FFB300"),
                ("Жильё и ЖКХ", CategoryType.Expense, "#8E24AA"),
                ("Здоровье", CategoryType.Expense, "#D81B60"),
                ("Развлечения", CategoryType.Expense, "#5E35B1"),
                ("Одежда", CategoryType.Expense, "#1E88E5"),
                ("Прочие расходы", CategoryType.Expense, "#546E7A"),

                ("Зарплата", CategoryType.Income, "#43A047"),
                ("Подарки", CategoryType.Income, "#00ACC1"),
                ("Прочие доходы", CategoryType.Income, "#7CB342"),
            };
            foreach (var (name, type, color) in defaults)
            {
                await _categories.AddAsync(Category.Create(name, type, color), ct);
            }
        }

        var existingAccounts = await _accounts.GetAllAsync(ct);
        if (existingAccounts.Count == 0)
        {
            await _accounts.AddAsync(Account.Create("Наличные", AccountType.Cash, 0m, "RUB", "#43A047"), ct);
        }

        var existingTypes = existingAccounts.Select(a => a.Type).ToHashSet();
        if (!existingTypes.Contains(AccountType.Cashless))
        {
            await _accounts.AddAsync(Account.Create("Безналичный", AccountType.Cashless, 0m, "RUB", "#0288D1"), ct);
        }
        if (!existingTypes.Contains(AccountType.Crypto))
        {
            await _accounts.AddAsync(Account.Create("Криптовалюта", AccountType.Crypto, 0m, "RUB", "#F7931A"), ct);
        }
    }
}
