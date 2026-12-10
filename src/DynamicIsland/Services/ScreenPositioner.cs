using DynamicIsland.Native;

namespace DynamicIsland.Services;

public static class ScreenPositioner
{
    private const double DefaultDpi = 96;

    /// <summary>
    /// Centra la ventana en el borde superior del monitor principal.
    /// Trabaja en píxeles físicos para no depender del DPI del monitor en que esté la ventana.
    /// </summary>
    public static void PlaceAtTopCenter(IntPtr hwnd, double widthDip, double heightDip)
    {
        // El monitor principal siempre contiene el punto (0, 0).
        IntPtr monitor = Win32.MonitorFromPoint(default, Win32.MONITOR_DEFAULTTOPRIMARY);

        // Puede fallar un instante mientras cambian las pantallas; otro evento volverá a llamar.
        if (!Win32.TryGetMonitorBounds(monitor, out Win32.RECT bounds))
            return;

        double scale = Win32.GetMonitorDpi(monitor) / DefaultDpi;
        int width = (int)Math.Round(widthDip * scale);
        int height = (int)Math.Round(heightDip * scale);
        int x = bounds.Left + (bounds.Right - bounds.Left - width) / 2;

        Win32.SetWindowPos(hwnd, IntPtr.Zero, x, bounds.Top, width, height,
            Win32.SWP_NOZORDER | Win32.SWP_NOACTIVATE);
    }
}
