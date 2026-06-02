using System.Globalization;
using System.Threading;
using FinTracker.UI.Infrastructure;

namespace FinTracker.UI;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        Thread.CurrentThread.CurrentCulture = new CultureInfo("ru-RU");
        Thread.CurrentThread.CurrentUICulture = new CultureInfo("ru-RU");
        CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("ru-RU");
        CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("ru-RU");

        ApplicationConfiguration.Initialize();

        var host = AppHost.Build();
        try
        {
            host.Run();
        }
        finally
        {
            host.Dispose();
        }
    }
}
