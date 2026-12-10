using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using DynamicIsland.Native;
using DynamicIsland.Services;
using Microsoft.Win32;

namespace DynamicIsland.Views;

public partial class IslandWindow : Window
{
    private IntPtr _handle;

    public IslandWindow()
    {
        InitializeComponent();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _handle = new WindowInteropHelper(this).Handle;
        Win32.AddExtendedStyles(_handle, Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE);

        Reposition();
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);

        // Diferido: WPF todavía está aplicando el tamaño que sugiere Windows.
        Dispatcher.BeginInvoke(Reposition);
    }

    protected override void OnClosed(EventArgs e)
    {
        // Es un evento estático: sin esto, retendría la ventana en memoria.
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        _handle = IntPtr.Zero;

        base.OnClosed(e);
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(Reposition);

    private void Reposition()
    {
        if (_handle != IntPtr.Zero)
            ScreenPositioner.PlaceAtTopCenter(_handle, IslandMetrics.CanvasWidth, IslandMetrics.CanvasHeight);
    }

    // Atajo temporal para cerrar la app.
    private void Pill_MouseRightButtonUp(object sender, MouseButtonEventArgs e) => Close();
}
