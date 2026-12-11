using System.Windows;
using DynamicIsland.Activities;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland;

public partial class App : Application
{
    // Se conserva durante toda la ejecución: mientras exista, ninguna otra isla se abre.
    private Mutex? _instanceMutex;
    private MediaService? _media;
    private TrayIcon? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instanceMutex = new Mutex(initiallyOwned: true, "DynamicIsland.SingleInstance", out bool isFirstInstance);

        if (!isFirstInstance)
        {
            Shutdown();
            return;
        }

        _media = new MediaService(Dispatcher);

        var controller = new IslandController(UiScheduler.After);
        controller.Add(new MusicActivity(_media));

        var menu = new TrayMenu(new SettingsService());
#if DEBUG
        var test = new TestActivity();
        controller.Add(test);
        menu.AddToggle("Probar burbuja", isOn => test.IsActive = isOn);
#endif

        MainWindow = new IslandWindow(controller);
        MainWindow.Show();

        _tray = new TrayIcon(menu);
        _ = _media.StartAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _media?.Dispose();

        base.OnExit(e);
    }
}
