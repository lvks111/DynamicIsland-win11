using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace DynamicIsland.Native;

/// <summary>Windows 11 window look: dark theme, rounded corners and Mica backdrop.</summary>
internal static class WindowBackdrop
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
    private const int DWMWCP_ROUND = 2;
    private const int DWMSBT_MAINWINDOW = 2;

    /// <summary>Applied when the window is created. With Mica, it also removes the WPF background, which would cover it.</summary>
    /// <returns>Whether there is Mica. It needs Windows 11 22H2 and a WindowChrome that extends the frame to the whole window.</returns>
    public static bool TryApply(Window window)
    {
        IntPtr handle = new WindowInteropHelper(window).Handle;
        TrySet(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, 1);
        TrySet(handle, DWMWA_WINDOW_CORNER_PREFERENCE, DWMWCP_ROUND);

        // With the frame extended, they would show behind our own.
        Win32.RemoveCaptionButtons(handle);

        if (!TrySet(handle, DWMWA_SYSTEMBACKDROP_TYPE, DWMSBT_MAINWINDOW))
            return false;

        window.Background = Brushes.Transparent;
        HwndSource.FromHwnd(handle).CompositionTarget.BackgroundColor = Colors.Transparent;
        return true;
    }

    private static bool TrySet(IntPtr handle, int attribute, int value) =>
        DwmSetWindowAttribute(handle, attribute, ref value, sizeof(int)) >= 0;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
