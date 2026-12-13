using System.IO;
using System.Windows;
using DynamicIsland.Demo;
using DynamicIsland.Services;

namespace DynamicIsland;

public partial class App : Application
{
    // Kept for the whole run: while it exists, no other island opens.
    private Mutex? _instanceMutex;
    private IslandHost? _host;
    private TrayIcon? _tray;
    private readonly ErrorLog _log = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ListenForErrors();

        // With --demo no real service is used, so it can open next to the normal island.
        if (DemoScript.IsRequested(e.Args))
        {
            new DemoScript(DemoScript.IsLoopRequested(e.Args)).Start();
            return;
        }

        _instanceMutex = new Mutex(initiallyOwned: true, "DynamicIsland.SingleInstance", out bool isFirstInstance);

        if (!isFirstInstance)
        {
            Shutdown();
            return;
        }

        var settings = new SettingsService();

        if (settings.Current.StartWithWindows)
            WindowsStartup.RepairPath();

        if (settings.Current.ShowInStartMenu)
            StartMenuShortcut.Repair();

        _host = new IslandHost(
            Dispatcher, settings, new Shelf(), new OpenMeteoClient(TimeProvider.System), Path.Combine(AppInfo.DataFolder, "weather.json"));
        MainWindow = _host.Window;
        _host.Start();
        _tray = new TrayIcon(_host.Menu);
    }

    private void ListenForErrors()
    {
        // On the UI thread: it is logged and the app goes on, because usually just one action fails.
        DispatcherUnhandledException += (_, e) =>
        {
            _log.Write("UI", e.Exception);
            e.Handled = true;
        };

        // A task that failed with nobody waiting for its result.
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            _log.Write("Task", e.Exception);
            e.SetObserved();
        };

        // On another thread there is no way to go on: at least it gets logged.
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception exception)
                _log.Write("Fatal", exception);
        };
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _host?.Dispose();

        base.OnExit(e);
    }
}
