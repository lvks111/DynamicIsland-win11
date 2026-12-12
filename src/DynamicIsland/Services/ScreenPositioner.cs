using System.Windows;
using DynamicIsland.Native;

namespace DynamicIsland.Services;

public static class ScreenPositioner
{
    private const double DefaultDpi = 96;

    /// <summary>
    /// Centers the window on the top edge of the monitor, with the size that matches its scale.
    /// It works in physical pixels so as not to depend on the DPI of the monitor the window is on now.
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
