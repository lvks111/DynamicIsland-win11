using System.Windows;
using DynamicIsland.Activities;
using DynamicIsland.Native;
using DynamicIsland.Views;
using Microsoft.Win32;

namespace DynamicIsland.Services;

/// <summary>Elige el monitor de la isla y la oculta en pantalla completa, según los ajustes.</summary>
public sealed class ScreenCoordinator : IDisposable
{
    private readonly IslandWindow _window;
    private readonly IslandController _controller;
    private readonly SettingsService _settings;
    private readonly ForegroundWatcher _foreground = new();
    private List<MonitorInfo> _monitors = [];
    private bool _isFullscreen;

    public ScreenCoordinator(IslandWindow window, IslandController controller, SettingsService settings)
    {
        _window = window;
        _controller = controller;
        _settings = settings;
    }

    public IReadOnlyList<MonitorInfo> Monitors => _monitors;

    public void Start()
    {
        _monitors = ReadMonitors();

        _foreground.Changed += (_, _) => Update();

        // Algunas apps se ponen encima al pasar al frente.
        _foreground.Switched += (_, _) => _window.ReaffirmTopmost();
        _controller.Changed += (_, _) => UpdateVisibility();
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

        _foreground.Start();
        Update();
    }

    /// <summary>Vuelve a aplicar los ajustes, por ejemplo tras cambiarlos en la bandeja.</summary>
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

        _isFullscreen = ScreenRules.IsFullscreen(foreground, monitor?.Device, WindowEvents.QueryNotificationState());
        UpdateVisibility();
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
