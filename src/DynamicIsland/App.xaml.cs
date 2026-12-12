using System.IO;
using System.Windows;
using DynamicIsland.Demo;
using DynamicIsland.Services;

namespace DynamicIsland;

public partial class App : Application
{
    // Se conserva durante toda la ejecución: mientras exista, ninguna otra isla se abre.
    private Mutex? _instanceMutex;
    private IslandHost? _host;
    private TrayIcon? _tray;
    private readonly ErrorLog _log = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ListenForErrors();

        // Con --demo no se usa ningún servicio real, así que puede abrirse junto a la isla normal.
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

        _host = new IslandHost(
            Dispatcher, settings, new Shelf(), new OpenMeteoClient(TimeProvider.System), Path.Combine(AppInfo.DataFolder, "weather.json"));
        MainWindow = _host.Window;
        _host.Start();
        _tray = new TrayIcon(_host.Menu);
    }

    private void ListenForErrors()
    {
        // En el hilo de la interfaz: se registra y la app sigue, porque casi siempre falla solo una acción.
        DispatcherUnhandledException += (_, e) =>
        {
            _log.Write("Interfaz", e.Exception);
            e.Handled = true;
        };

        // Una tarea que falló sin que nadie esperara su resultado.
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            _log.Write("Tarea", e.Exception);
            e.SetObserved();
        };

        // En otro hilo no hay forma de seguir: al menos queda registrado.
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
