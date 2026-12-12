using System.Runtime;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using DynamicIsland.Activities;
using DynamicIsland.Models;
using DynamicIsland.Native;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland;

/// <summary>Puts the island together: connects the services with the activities and the window, and applies the settings to them.</summary>
public sealed class IslandHost : IDisposable
{
    private static readonly Color MicrophoneColor = Color.FromRgb(0xFF, 0x9F, 0x0A);
    private static readonly Color CameraColor = Color.FromRgb(0x30, 0xD1, 0x58);

    private readonly SettingsService _settings;
    private readonly Shelf _shelf;
    private readonly MediaService _media;
    private readonly AudioMeter _meter = new();
    private readonly VolumeService _volumeService;
    private readonly PrivacyService _privacy;
    private readonly BluetoothBatteryService _bluetooth;
    private readonly IslandController _controller = new(UiScheduler.After);
    private readonly MusicActivity _music;
    private readonly VolumeActivity _volume;
    private readonly HeadphonesActivity _headphones;
    private readonly StopwatchActivity _stopwatch = new(TimeProvider.System, UiScheduler.After);
    private readonly TimerActivity _timer = new(TimeProvider.System, UiScheduler.After);
    private readonly TimerAlertActivity _timerAlert;
    private readonly LauncherActivity _launcher;
    private readonly ShelfActivity _shelfActivity;
    private readonly DropZoneActivity _dropZone = new();
    private readonly NoticeActivity _notice = new();
    private readonly PreviewActivity _preview = new();
    private readonly IWeatherClient _weatherClient;
    private readonly WeatherService _weather;
    private readonly WeatherActivity _weatherActivity;
    private readonly RainAlertActivity _rainAlert = new();
    private readonly ConnectionWatcher _connection;
    private readonly ScreenCoordinator _screen;

    // What is turned on now. Nothing at first: ApplyActivities turns on whatever it should.
    private readonly Dictionary<string, bool> _enabled = [];
    private IslandAppearance _appearance = IslandAppearance.Default;
    private (FullscreenMode, MonitorMode, string?) _screenSettings;
    private SettingsWindow? _settingsWindow;

    /// <param name="weatherPath">Where the last weather is stored.</param>
    public IslandHost(Dispatcher dispatcher, SettingsService settings, Shelf shelf, IWeatherClient weatherClient, string weatherPath)
    {
        // Before any view or menu is created.
        Localizer.Current.SetLanguage(settings.Current.Language);

        _settings = settings;
        _shelf = shelf;
        _media = new MediaService(dispatcher);
        _volumeService = new VolumeService(dispatcher);
        _privacy = new PrivacyService(dispatcher);
        _bluetooth = new BluetoothBatteryService(dispatcher);
        _connection = new ConnectionWatcher(dispatcher);
        _weatherClient = weatherClient;
        _weather = new WeatherService(weatherClient, weatherPath, UiScheduler.After, TimeProvider.System);

        _headphones = new HeadphonesActivity(_bluetooth);
        _music = new MusicActivity(_media, _meter, _headphones);
        _volume = new VolumeActivity(_volumeService);
        _timerAlert = new TimerAlertActivity(_timer, new AlarmSound(), UiScheduler.After);
        _launcher = new LauncherActivity(_stopwatch, _timer);
        _shelfActivity = new ShelfActivity(shelf, settings.Current, UiScheduler.After) { IsEnabled = settings.Current.ShelfEnabled };

        _weatherActivity = new WeatherActivity(_weather, TimeProvider.System);

        IIslandActivity[] activities =
        [
            _headphones, _music, _volume, _stopwatch, _timer, _timerAlert, _launcher, _shelfActivity, _dropZone, _notice, _preview, _weatherActivity, _rainAlert,
        ];

        foreach (IIslandActivity activity in activities)
            _controller.Add(activity);

        Window = new IslandWindow(_controller);
        _screen = new ScreenCoordinator(Window, _controller, settings);
        Menu = new TrayMenu(settings, _stopwatch, _timer, () => _screen.Monitors, ShowSettings);
#if DEBUG
        var test = new TestActivity();
        _controller.Add(test);
        Menu.AddToggle("Test bubble", isOn => test.IsActive = isOn);
#endif

        ConnectWindow();
        _privacy.Changed += (_, _) => ShowIndicator();
        _connection.Restored += _weather.RefreshSoon;
        _weather.RainExpected += minutes =>
        {
            if (_settings.Current.RainAlertEnabled)
                _rainAlert.Show(minutes);
        };
        _settings.Changed += OnSettingsChanged;
    }

    public IslandWindow Window { get; }

    public TrayMenu Menu { get; }

    public void Start()
    {
        ApplyBehavior();
        ApplyAppearance();
        _screenSettings = GetScreenSettings();

        // It shows itself once it knows which monitor it goes on, and only if nothing is full screen.
        new WindowInteropHelper(Window).EnsureHandle();
        _screen.Start();

        ApplyActivities();
    }

    /// <summary>Opens the settings window, or brings to the front the one already open.</summary>
    public void ShowSettings()
    {
        if (_settingsWindow is { } open)
        {
            Win32.BringToFront(new WindowInteropHelper(open).Handle);
            return;
        }

        _settingsWindow = CreateSettingsWindow();
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    /// <summary>Creates it without showing it.</summary>
    internal SettingsWindow CreateSettingsWindow()
    {
        var window = new SettingsWindow(_settings, () => _screen.Monitors, _weatherClient);
        window.Closed += (_, _) =>
        {
            _settingsWindow = null;

            // Once WPF is done letting go of it.
            window.Dispatcher.BeginInvoke(ReleaseMemory, DispatcherPriority.ApplicationIdle);
        };
        return window;
    }

    public void Dispose()
    {
        _settings.Changed -= OnSettingsChanged;
        _settings.Flush();
        _screen.Dispose();
        _media.Dispose();
        _meter.Dispose();
        _volumeService.Dispose();
        _privacy.Dispose();
        _bluetooth.Dispose();
        _connection.Dispose();
        _weather.Dispose();
    }

    private void ConnectWindow()
    {
        Window.WheelScrolled += delta =>
        {
            if (_settings.Current.WheelChangesVolume)
                _volume.Scroll(delta);
        };
        Window.MiddleClicked += _volume.ToggleMute;
        Window.RightClicked += () =>
        {
            if (_settings.Current.TimersEnabled)
                _launcher.Toggle();
        };
        Window.HoverEnded += () =>
        {
            _launcher.Close();
            _preview.Hide();
        };
        Window.CanDrop = data => _settings.Current.ShelfEnabled && ShelfData.CanRead(data);
        Window.DragStarted += _dropZone.Show;
        Window.DragEnded += _dropZone.Hide;
        Window.Dropped += OnDropped;
    }

    private void OnDropped(IDataObject data)
    {
        ShelfAddResult result = ShelfData.Read(data) is { } content ? _shelf.Add(content) : default;

        if (_shelfActivity.IsActive)
            Window.Reveal(_shelfActivity);

        if (result.IsFull)
            _notice.Show(Localizer.Current.Format("ShelfFull", Shelf.MaxItems));
    }

    private void ShowIndicator() => Window.SetIndicator(CreateIndicator(_privacy.Current));

    private void OnSettingsChanged()
    {
        // The other views update on their own, or the next time they are shown.
        if (Localizer.Current.SetLanguage(_settings.Current.Language))
            ShowIndicator();

        ApplyBehavior();
        ApplyActivities();

        if (ApplyAppearance())
            ShowPreview();

        if (_screenSettings != GetScreenSettings())
        {
            _screenSettings = GetScreenSettings();
            _screen.Update();
        }
    }

    private (FullscreenMode, MonitorMode, string?) GetScreenSettings() =>
        (_settings.Current.FullscreenMode, _settings.Current.MonitorMode, _settings.Current.MonitorDevice);

    private void ApplyBehavior()
    {
        AppSettings settings = _settings.Current;
        Window.ExpandDelay = TimeSpan.FromMilliseconds(settings.ExpandDelay);
        Window.CollapseDelay = TimeSpan.FromMilliseconds(settings.CollapseDelay);
        _volume.Step = settings.VolumeStep;
        _music.OpensSourceApp = settings.ClickOpensApp;
        _music.HideWhenPausedAfter = settings.HidePausedMusic.ToDelay();
    }

    /// <returns>Whether something changed.</returns>
    private bool ApplyAppearance()
    {
        IslandAppearance appearance = IslandAppearance.From(_settings.Current);

        if (appearance == _appearance)
            return false;

        _appearance = appearance;
        Window.SetAppearance(appearance);
        return true;
    }

    private void ShowPreview()
    {
        // If there is already something on the island, that is what the preview shows.
        if (_controller.Underlying is null)
            _preview.Show();

        Window.Preview();

        // Hidden because of a full-screen app, there is no preview that will end.
        if (!Window.IsVisible)
            _preview.Hide();
    }

    /// <summary>Turns on or off what changed. An activity that is off leaves no service running.</summary>
    private void ApplyActivities()
    {
        AppSettings settings = _settings.Current;

        _weather.City = settings.WeatherCity;
        _weatherActivity.ShowsTemperature = settings.ShowTemperature;

        Switch(nameof(settings.MusicEnabled), settings.MusicEnabled, () => _ = _media.StartAsync(), () =>
        {
            _media.Stop();
            _meter.Dispose();
        });
        Switch(nameof(settings.VolumeEnabled), settings.VolumeEnabled, _volumeService.Start, _volumeService.Stop);
        Switch(nameof(settings.MicrophoneEnabled), settings.MicrophoneEnabled, _privacy.Start, _privacy.Stop);
        Switch(nameof(settings.HeadphonesEnabled), settings.HeadphonesEnabled, _bluetooth.Start, () =>
        {
            _bluetooth.Stop();
            _headphones.Clear();
        });
        Switch(nameof(settings.ShelfEnabled), settings.ShelfEnabled, () => _shelfActivity.IsEnabled = true, () => _shelfActivity.IsEnabled = false);
        Switch(nameof(settings.TimersEnabled), settings.TimersEnabled, () => { }, () =>
        {
            _launcher.Close();
            _stopwatch.Reset();
            _timer.Cancel();
            _timerAlert.Stop();
        });
        Switch(nameof(settings.WeatherEnabled), settings.WeatherEnabled, () =>
        {
            _connection.Start();
            _weather.Start();
        }, () =>
        {
            _connection.Stop();
            _weather.Stop();
            _rainAlert.Hide();
        });
    }

    private void Switch(string name, bool isEnabled, Action start, Action stop)
    {
        if (_enabled.GetValueOrDefault(name) == isEnabled)
            return;

        _enabled[name] = isEnabled;
        (isEnabled ? start : stop)();
    }

    private static IslandIndicator? CreateIndicator(PrivacyUsage usage) => usage.IsAny
        ? new IslandIndicator(usage.IsCameraInUse ? CameraColor : MicrophoneColor, usage.Description)
        : null;

    /// <summary>
    /// Gives back to Windows what the settings window took. The island creates almost no objects, so without this
    /// the automatic collection could take hours.
    /// </summary>
    private static void ReleaseMemory()
    {
        GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
    }
}
