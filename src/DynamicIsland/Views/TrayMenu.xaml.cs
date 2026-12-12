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
    private readonly Action _showSettings;

    public TrayMenu(
        SettingsService settings,
        StopwatchActivity stopwatch,
        TimerActivity timer,
        Func<IReadOnlyList<MonitorInfo>> monitors,
        Action showSettings)
    {
        InitializeComponent();

        _settings = settings;
        _stopwatch = stopwatch;
        _timer = timer;
        _monitors = monitors;
        _showSettings = showSettings;
        VersionItem.Header = AppInfo.NameAndVersion;
        Refresh();
    }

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
        Refresh();
    }

    /// <summary>Los ajustes también cambian en su ventana: se leen cada vez que se abre.</summary>
    private void Refresh()
    {
        AppSettings settings = _settings.Current;
        StartupItem.IsChecked = settings.StartWithWindows;
        ShelfRemoveItem.IsChecked = settings.ShelfRemoveAfterDrag;
        ShelfRemoveItem.Visibility = settings.ShelfEnabled ? Visibility.Visible : Visibility.Collapsed;
        StopwatchItem.Visibility = settings.TimersEnabled ? Visibility.Visible : Visibility.Collapsed;
        TimerMenu.Visibility = StopwatchItem.Visibility;

        StopwatchItem.IsChecked = _stopwatch.IsActive;
        CancelTimerItem.Visibility = _timer.IsActive ? Visibility.Visible : Visibility.Collapsed;

        foreach (MenuItem item in FullscreenMenu.Items)
            item.IsChecked = (string)item.Tag == settings.FullscreenMode.ToString();

        FillMonitorMenu();
    }

    private void FillMonitorMenu()
    {
        MonitorMenu.Items.Clear();

        foreach (MonitorOption option in MonitorOption.List(_settings.Current, _monitors()))
        {
            var item = new MenuItem { Header = option.Name, IsChecked = option.IsChosen };
            item.Click += (_, _) => _settings.Update(option.ApplyTo);
            MonitorMenu.Items.Add(item);
        }
    }

    private void SettingsItem_Click(object sender, RoutedEventArgs e) => _showSettings();

    private void FullscreenItem_Click(object sender, RoutedEventArgs e)
    {
        var mode = Enum.Parse<FullscreenMode>((string)((FrameworkElement)sender).Tag);
        _settings.Update(settings => settings.FullscreenMode = mode);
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

    private void ShelfRemoveItem_Click(object sender, RoutedEventArgs e) =>
        _settings.Update(settings => settings.ShelfRemoveAfterDrag = ShelfRemoveItem.IsChecked);

    private void StartupItem_Click(object sender, RoutedEventArgs e) =>
        _settings.Update(settings => settings.StartWithWindows = StartupItem.IsChecked);

    private void RepositoryItem_Click(object sender, RoutedEventArgs e) => AppInfo.OpenRepository();

    private void ExitItem_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();
}
