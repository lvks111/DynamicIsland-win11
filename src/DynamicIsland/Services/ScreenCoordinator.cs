using System.Diagnostics;
using System.Windows;
using DynamicIsland.Activities;
using DynamicIsland.Native;
using DynamicIsland.Views;
using Microsoft.Win32;

namespace DynamicIsland.Services;

/// <summary>Chooses the monitor of the island and hides it in full screen, according to the settings.</summary>
public sealed class ScreenCoordinator : IDisposable
{
    private readonly IslandWindow _window;
    private readonly IslandController _controller;
    private readonly SettingsService _settings;
    private readonly ForegroundWatcher _foreground = new();
    private List<MonitorInfo> _monitors = [];
    private bool _isFullscreen;
    private bool _isGame;

    // Process of the foreground window, read once per window.
    private (IntPtr Window, string? Name) _process;

    public ScreenCoordinator(IslandWindow window, IslandController controller, SettingsService settings)
    {
        _window = window;
        _controller = controller;
        _settings = settings;
    }

    public IReadOnlyList<MonitorInfo> Monitors => _monitors;

    /// <summary>A game is full screen, on any monitor.</summary>
    public bool IsGame => _isGame;

    /// <summary>IsGame changed.</summary>
    public event EventHandler? GameChanged;

    public void Start()
    {
        _monitors = ReadMonitors();

        _foreground.Changed += (_, _) => Update();

        // Some apps put themselves on top when they come to the front.
        _foreground.Switched += (_, _) => _window.ReaffirmTopmost();
        _controller.Changed += (_, _) => UpdateVisibility();
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

        _foreground.Start();
        Update();
    }

    /// <summary>Applies the settings again, for example after changing them in the tray.</summary>
    public void Update()
    {
        ForegroundInfo? foreground = Describe(_foreground.Current);
        MonitorInfo? monitor = ScreenRules.ChooseMonitor(
            _settings.Current.MonitorMode,
            _settings.Current.MonitorDevice,
            _monitors,
            foreground?.MonitorDevice,
            _window.Monitor?.Device);

        if (monitor is not null)
            _window.PlaceOn(monitor);

        int notificationState = WindowEvents.QueryNotificationState();
        _isFullscreen = ScreenRules.IsFullscreen(foreground, monitor?.Device, notificationState);
        UpdateVisibility();
        UpdateGame(foreground, notificationState);
    }

    private void UpdateGame(ForegroundInfo? foreground, int notificationState)
    {
        bool isGame = foreground is not null
            && GameRules.IsGame(
                ScreenRules.IsFullscreen(foreground, foreground.MonitorDevice, notificationState),
                notificationState,
                GetProcessName(_foreground.Current),
                _settings.Current.GameModeExclusions);

        if (isGame == _isGame)
            return;

        _isGame = isGame;
        GameChanged?.Invoke(this, EventArgs.Empty);
    }

    private string? GetProcessName(IntPtr hwnd)
    {
        if (_process.Window == hwnd)
            return _process.Name;

        string? name = null;

        try
        {
            WindowEvents.GetThread(hwnd, out uint processId);
            using var process = Process.GetProcessById((int)processId);
            name = process.ProcessName;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // It already closed.
        }

        _process = (hwnd, name);
        return name;
    }

    private void UpdateVisibility()
    {
        bool hasAlert = _controller.Main is { ShowsOverFullscreen: true };
        _window.SetConcealed(!ScreenRules.ShouldShow(_settings.Current.FullscreenMode, _isFullscreen, hasAlert));
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e) =>
        _window.Dispatcher.BeginInvoke(() =>
        {
            _monitors = ReadMonitors();
            Update();
        });

    private static List<MonitorInfo> ReadMonitors() =>
        WindowEvents.GetMonitors()
            .Select(monitor => new MonitorInfo(monitor.Device, ToRect(monitor.Bounds), monitor.IsPrimary))
            .OrderBy(monitor => monitor.Number)
            .ToList();

    private static ForegroundInfo? Describe(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !WindowEvents.TryGetWindowRect(hwnd, out Win32.RECT bounds))
            return null;

        IntPtr monitor = WindowEvents.GetMonitor(hwnd);

        if (WindowEvents.GetMonitorDevice(monitor) is not { } device || !Win32.TryGetMonitorBounds(monitor, out Win32.RECT monitorBounds))
            return null;

        return new ForegroundInfo(
            WindowEvents.GetClassName(hwnd),
            ToRect(bounds),
            device,
            ToRect(monitorBounds),
            WindowEvents.IsMaximizedWithCaption(hwnd));
    }

    private static Rect ToRect(Win32.RECT rect) =>
        new(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);

    public void Dispose()
    {
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        _foreground.Dispose();
    }
}
