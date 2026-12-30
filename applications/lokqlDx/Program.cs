using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using HotAvalonia;
using Jab;
using LogSetup;
using LokqlDx.Services;
using LokqlDx.ViewModels;
using LokqlDx.Views;
using lokqlDxComponents.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NotNullStrings;

namespace LokqlDx;

internal class Program : Application
{
#if PREVIEWER
// Initialization code. Don't use any Avalonia, third-party APIs or any
// SynchronizationContext-reliant code before AppMain is called: things aren't initialized
// yet and stuff might break.
[STAThread]
public static void Main(string[] args)
{
    BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
}
// Avalonia configuration, don't remove; also used by visual designer.
public static AppBuilder BuildAvaloniaApp()
    => AppBuilder.Configure<App>()
        .UsePlatformDetect()
        .WithInterFont()
        .LogToTrace();
#else
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            CrashLogger.Log($"AppDomain (terminating={e.IsTerminating})", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            CrashLogger.Log("UnobservedTask", e.Exception);
            e.SetObserved();
        };
        try
        {
            Console.WriteLine("starting");
            WindowsJumpList.Initialize();
            var container = new DiContainer();
            BuildAvaloniaApp(container).StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            CrashLogger.Log("Main", ex);
            //try the console first
            while (true)
            {
                Console.WriteLine(ex.Message);
                Console.Write(ex.StackTrace);
                LoggerFactoryProvider.DirectLog(ex.Message);
                LoggerFactoryProvider.DirectLog(ex.StackTrace.NullToEmpty());
                if (ex.InnerException == null)
                    break;
                Console.WriteLine("INNER-EXCEPTION");
                LoggerFactoryProvider.DirectLog("INNER-EXCEPTION");
                ex = ex.InnerException;
            }
        }
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp(IServiceProvider serviceProvider)
        => AppBuilder.Configure(serviceProvider.GetRequiredService<App>)
            .UsePlatformDetect()
            .WithInterFont()
            .UseHotReload()
            .LogToTrace();
#endif
}

[ServiceProvider]
[Transient<App>]
[Transient<MainViewModel>]
[Import<IAutocompletionModule>]
[Import<ILoggingModule>]
[Transient<MainView>]
[Transient<PreferencesManager>]
[Transient<DialogService>]
[Transient<WorkspaceManager>]
[Transient<RegistryOperations>]
[Transient<CommandProcessorFactory>]
[Transient<TopLevel>(Factory = nameof(GetTopLevel))]
[Transient<IStorageProvider>(Factory = nameof(GetStorageProvider))]
[Transient<ILauncher>(Factory = nameof(GetLauncher))]
internal partial class DiContainer
{
    private TopLevel? _topLevel;

    internal void SetTopLevel(TopLevel? topLevel) => _topLevel = topLevel;
    internal TopLevel GetTopLevel() => _topLevel ?? throw new InvalidOperationException();

    internal IStorageProvider GetStorageProvider() =>
        _topLevel?.StorageProvider ?? throw new InvalidOperationException();

    internal ILauncher GetLauncher() =>
        _topLevel?.Launcher ?? throw new InvalidOperationException();
}
