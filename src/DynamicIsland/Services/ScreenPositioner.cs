using System.Windows;
using DynamicIsland.Native;

namespace DynamicIsland.Services;

public static class ScreenPositioner
{
    private const double DefaultDpi = 96;

    /// <summary>
    /// Centra la ventana en el borde superior del monitor, con el tamaño que le corresponde a su escala.
    /// Trabaja en píxeles físicos para no depender del DPI del monitor en que esté la ventana ahora.
    /// </summary>
    public static void PlaceAtTopCenter(IntPtr hwnd, MonitorInfo monitor, double widthDip, double heightDip)
    {
        Rect bounds = monitor.Bounds;
        var center = new Win32.POINT { X = (int)(bounds.Left + bounds.Width / 2), Y = (int)(bounds.Top + bounds.Height / 2) };
        IntPtr handle = Win32.MonitorFromPoint(center, Win32.MONITOR_DEFAULTTOPRIMARY);

        double scale = Win32.GetMonitorDpi(handle) / DefaultDpi;
        int width = (int)Math.Round(widthDip * scale);
        int height = (int)Math.Round(heightDip * scale);
        int x = (int)bounds.Left + ((int)bounds.Width - width) / 2;

        Win32.SetWindowPos(hwnd, IntPtr.Zero, x, (int)bounds.Top, width, height,
            Win32.SWP_NOZORDER | Win32.SWP_NOACTIVATE);
    }
}
