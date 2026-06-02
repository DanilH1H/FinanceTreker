using System.IO;
using FinTracker.Data.DependencyInjection;
using FinTracker.UI.Forms;
using FinTracker.UI.Services;
using FinTracker.UI.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace FinTracker.UI.Infrastructure;

public sealed class AppHost : IDisposable
{
    private readonly ServiceProvider _services;

    private AppHost(ServiceProvider services) => _services = services;

    public static AppHost Build()
    {
        var storagePath = ResolveStoragePath();
        var services = new ServiceCollection();
        services.AddFinTrackerData(storagePath);
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainForm>();
        return new AppHost(services.BuildServiceProvider(validateScopes: true));
    }

    public void Run()
    {
        var initializer = _services.GetRequiredService<DatabaseInitializer>();
        initializer.InitializeAsync().GetAwaiter().GetResult();

        var mainForm = _services.GetRequiredService<MainForm>();
        Application.Run(mainForm);
    }

    public void Dispose() => _services.Dispose();

    private static string ResolveStoragePath()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FinTracker");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "fintracker.json");
    }
}
