using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Activities;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>Menú de la bandeja del sistema.</summary>
public partial class TrayMenu : ContextMenu
{
    private readonly SettingsService _settings;
    private readonly StopwatchActivity _stopwatch;
    private readonly TimerActivity _timer;
    private readonly Func<IReadOnlyList<MonitorInfo>> _monitors;

    public TrayMenu(SettingsService settings, StopwatchActivity stopwatch, TimerActivity timer, Func<IReadOnlyList<MonitorInfo>> monitors)
    {
        InitializeComponent();

        _settings = settings;
        _stopwatch = stopwatch;
        _timer = timer;
        _monitors = monitors;
        VersionItem.Header = AppInfo.NameAndVersion;
        FillMonitorMenu();
        StartupItem.IsChecked = settings.Current.StartWithWindows;
        ShelfRemoveItem.IsChecked = settings.Current.ShelfRemoveAfterDrag;
    }

    /// <summary>Cambió el modo de pantalla completa o el monitor.</summary>
    public event Action? ScreenSettingsChanged;

    /// <summary>Agrega una opción con check antes de "Salir".</summary>
    public void AddToggle(string header, Action<bool> onToggled)
    {
        var item = new MenuItem { Header = header, IsCheckable = true };
        item.Click += (_, _) => onToggled(item.IsChecked);
        Items.Insert(Items.Count - 1, item);
    }

    protected override void OnOpened(RoutedEventArgs e)
    {
        base.OnOpened(e);

        StopwatchItem.IsChecked = _stopwatch.IsActive;
        CancelTimerItem.Visibility = _timer.IsActive ? Visibility.Visible : Visibility.Collapsed;

        foreach (MenuItem item in FullscreenMenu.Items)
            item.IsChecked = (string)item.Tag == _settings.Current.FullscreenMode.ToString();

        FillMonitorMenu();
    }

    private void FillMonitorMenu()
    {
        AppSettings settings = _settings.Current;
        MonitorMenu.Items.Clear();

        AddMonitorItem("Principal", MonitorMode.Primary, null, settings.MonitorMode == MonitorMode.Primary);

        foreach (MonitorInfo monitor in _monitors())
        {
            bool isChosen = settings.MonitorMode == MonitorMode.Fixed && settings.MonitorDevice == monitor.Device;
            AddMonitorItem(monitor.Name, MonitorMode.Fixed, monitor.Device, isChosen);
        }

        AddMonitorItem("Seguir la ventana activa", MonitorMode.FollowActiveWindow, null,
            settings.MonitorMode == MonitorMode.FollowActiveWindow);
    }

    private void AddMonitorItem(string header, MonitorMode mode, string? device, bool isChecked)
    {
        var item = new MenuItem { Header = header, IsChecked = isChecked };
        item.Click += (_, _) =>
        {
            _settings.Current.MonitorMode = mode;
            _settings.Current.MonitorDevice = device ?? _settings.Current.MonitorDevice;
            SaveScreenSettings();
        };
        MonitorMenu.Items.Add(item);
    }

    private void FullscreenItem_Click(object sender, RoutedEventArgs e)
    {
        _settings.Current.FullscreenMode = Enum.Parse<FullscreenMode>((string)((FrameworkElement)sender).Tag);
        SaveScreenSettings();
    }

    private void SaveScreenSettings()
    {
        _settings.Save();
        ScreenSettingsChanged?.Invoke();
    }

    private void StopwatchItem_Click(object sender, RoutedEventArgs e)
    {
        if (_stopwatch.IsActive)
            _stopwatch.Reset();
        else
            _stopwatch.Start();
    }

    private void TimerItem_Click(object sender, RoutedEventArgs e) =>
        _timer.Start(TimeSpan.FromMinutes(int.Parse((string)((FrameworkElement)sender).Tag)));

    private void CancelTimerItem_Click(object sender, RoutedEventArgs e) => _timer.Cancel();

    private void ShelfRemoveItem_Click(object sender, RoutedEventArgs e)
    {
        _settings.Current.ShelfRemoveAfterDrag = ShelfRemoveItem.IsChecked;
        _settings.Save();
    }

    private void StartupItem_Click(object sender, RoutedEventArgs e)
    {
        bool enabled = StartupItem.IsChecked;

        if (!WindowsStartup.TrySetEnabled(enabled))
        {
            StartupItem.IsChecked = !enabled;
            return;
        }

        _settings.Current.StartWithWindows = enabled;
        _settings.Save();
    }

    private void RepositoryItem_Click(object sender, RoutedEventArgs e) => AppInfo.OpenRepository();

    private void ExitItem_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();
}
