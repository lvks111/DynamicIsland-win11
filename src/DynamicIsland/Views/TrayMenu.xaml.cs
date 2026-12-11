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

    public TrayMenu(SettingsService settings, StopwatchActivity stopwatch, TimerActivity timer)
    {
        InitializeComponent();

        _settings = settings;
        _stopwatch = stopwatch;
        _timer = timer;
        StartupItem.IsChecked = settings.Current.StartWithWindows;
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

        StopwatchItem.IsChecked = _stopwatch.IsActive;
        CancelTimerItem.Visibility = _timer.IsActive ? Visibility.Visible : Visibility.Collapsed;
    }

    // Con música, el cronómetro vive en la burbuja y sus botones no están a mano: desde aquí también se cierra.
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

    private void ExitItem_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();
}
