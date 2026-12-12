using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace DynamicIsland.Native;

/// <summary>Aspecto de ventana de Windows 11: tema oscuro, esquinas redondeadas y fondo Mica.</summary>
internal static class WindowBackdrop
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
    private const int DWMWCP_ROUND = 2;
    private const int DWMSBT_MAINWINDOW = 2;

    /// <summary>Se aplica al crear la ventana. Con Mica, además quita el fondo de WPF, que lo taparía.</summary>
    /// <returns>Si hay Mica. Necesita Windows 11 22H2 y un WindowChrome que extienda el marco a toda la ventana.</returns>
    public static bool TryApply(Window window)
    {
        IntPtr handle = new WindowInteropHelper(window).Handle;
        TrySet(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, 1);
        TrySet(handle, DWMWA_WINDOW_CORNER_PREFERENCE, DWMWCP_ROUND);

        // Con el marco extendido, se verían detrás de los propios.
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
