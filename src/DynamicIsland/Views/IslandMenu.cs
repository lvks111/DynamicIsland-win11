using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DynamicIsland.Native;

namespace DynamicIsland.Views;

/// <summary>Menú contextual de la isla, con el mismo aspecto que el de la bandeja del sistema.</summary>
public sealed class IslandMenu : ContextMenu
{
    private static readonly TimeSpan WatchInterval = TimeSpan.FromMilliseconds(50);

    // La isla nunca se activa, así que Windows no avisa de los clics afuera: se vigilan mientras está abierto.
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

        // Descarta las pulsaciones anteriores, como el clic que lo abrió.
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
