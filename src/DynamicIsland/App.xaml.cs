using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using DynamicIsland.Activities;
using DynamicIsland.Demo;
using DynamicIsland.Models;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland;

public partial class App : Application
{
    private static readonly Color MicrophoneColor = Color.FromRgb(0xFF, 0x9F, 0x0A);
    private static readonly Color CameraColor = Color.FromRgb(0x30, 0xD1, 0x58);

    // Se conserva durante toda la ejecución: mientras exista, ninguna otra isla se abre.
    private Mutex? _instanceMutex;
    private MediaService? _media;
    private AudioMeter? _meter;
    private VolumeService? _volume;
    private PrivacyService? _privacy;
    private BluetoothBatteryService? _bluetooth;
    private TrayIcon? _tray;
    private ScreenCoordinator? _screen;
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

        _media = new MediaService(Dispatcher);
        _meter = new AudioMeter();
        _volume = new VolumeService(Dispatcher);
        _privacy = new PrivacyService(Dispatcher);
        _bluetooth = new BluetoothBatteryService(Dispatcher);

        var controller = new IslandController(UiScheduler.After);
        var headphones = new HeadphonesActivity(_bluetooth);
        controller.Add(headphones);
        controller.Add(new MusicActivity(_media, _meter, headphones));

        var volume = new VolumeActivity(_volume);
        controller.Add(volume);

        var stopwatch = new StopwatchActivity(TimeProvider.System, UiScheduler.After);
        var timer = new TimerActivity(TimeProvider.System, UiScheduler.After);
        var launcher = new LauncherActivity(stopwatch, timer);
        controller.Add(stopwatch);
        controller.Add(timer);
        controller.Add(new TimerAlertActivity(timer, new AlarmSound(), UiScheduler.After));
        controller.Add(launcher);

        var settings = new SettingsService();
        var shelf = new Shelf();
        var shelfActivity = new ShelfActivity(shelf, settings.Current, UiScheduler.After);
        var dropZone = new DropZoneActivity();
        var notice = new NoticeActivity();
        controller.Add(shelfActivity);
        controller.Add(dropZone);
        controller.Add(notice);

        if (settings.Current.StartWithWindows)
            WindowsStartup.RepairPath();

        var window = new IslandWindow(controller);
        _screen = new ScreenCoordinator(window, controller, settings);

        var menu = new TrayMenu(settings, stopwatch, timer, () => _screen.Monitors);
        menu.ScreenSettingsChanged += _screen.Update;
#if DEBUG
        var test = new TestActivity();
        controller.Add(test);
        menu.AddToggle("Probar burbuja", isOn => test.IsActive = isOn);
#endif

        window.WheelScrolled += volume.Scroll;
        window.MiddleClicked += volume.ToggleMute;
        window.RightClicked += launcher.Toggle;
        window.HoverEnded += launcher.Close;
        window.CanDrop = ShelfData.CanRead;
        window.DragStarted += dropZone.Show;
        window.DragEnded += dropZone.Hide;
        window.Dropped += data =>
        {
            ShelfAddResult result = ShelfData.Read(data) is { } content ? shelf.Add(content) : default;

            if (shelfActivity.IsActive)
                window.Reveal(shelfActivity);

            if (result.IsFull)
                notice.Show($"Bandeja llena (máximo {Shelf.MaxItems})");
        };
        _privacy.Changed += (_, _) => window.SetIndicator(CreateIndicator(_privacy.Current));

        MainWindow = window;

        // Se muestra sola cuando ya sabe en qué monitor va, y solo si no hay pantalla completa.
        new WindowInteropHelper(window).EnsureHandle();
        _screen.Start();

        _tray = new TrayIcon(menu);
        _privacy.Start();
        _bluetooth.Start();
        _ = _media.StartAsync();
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

    private static IslandIndicator? CreateIndicator(PrivacyUsage usage) => usage.IsAny
        ? new IslandIndicator(usage.IsCameraInUse ? CameraColor : MicrophoneColor, usage.Description)
        : null;

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _screen?.Dispose();
        _media?.Dispose();
        _meter?.Dispose();
        _volume?.Dispose();
        _privacy?.Dispose();
        _bluetooth?.Dispose();

        base.OnExit(e);
    }
}
