using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DynamicIsland.Native;

namespace DynamicIsland.Views;

/// <summary>Context menu of the island, with the same look as the system tray one.</summary>
public sealed class IslandMenu : ContextMenu
{
    private static readonly TimeSpan WatchInterval = TimeSpan.FromMilliseconds(50);

    // The island is never activated, so Windows doesn't report clicks outside: they are watched while it is open.
    private readonly DispatcherTimer _watch = new() { Interval = WatchInterval };

    public IslandMenu()
    {
        Resources = new ResourceDictionary { Source = new Uri("/DynamicIsland;component/Views/MenuStyles.xaml", UriKind.Relative) };
        Style = (Style)Resources["DarkMenu"];
        _watch.Tick += (_, _) => CloseIfDismissed();
    }

    public void Add(string header, Action action)
    {
        var item = new MenuItem { Header = header };
        item.Click += (_, _) => action();
        Items.Add(item);
    }

    protected override void OnOpened(RoutedEventArgs e)
    {
        base.OnOpened(e);

        // Discards previous presses, like the click that opened it.
        Win32.WasMouseClicked();
        Win32.WasEscapePressed();
        _watch.Start();
    }

    protected override void OnClosed(RoutedEventArgs e)
    {
        _watch.Stop();
        base.OnClosed(e);
    }

    private void CloseIfDismissed()
    {
        if (Win32.WasEscapePressed() || (Win32.WasMouseClicked() && !ScreenCursor.IsOver(this)))
            IsOpen = false;
    }
}
