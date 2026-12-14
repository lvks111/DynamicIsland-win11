using System.Runtime.InteropServices;

namespace DynamicIsland.Native;

/// <summary>Keeping the computer awake and telling other apps that the theme changed.</summary>
internal static class SystemState
{
    private const uint EsContinuous = 0x80000000;
    private const uint EsSystemRequired = 0x00000001;
    private const uint EsDisplayRequired = 0x00000002;

    private const int HwndBroadcast = 0xFFFF;
    private const int WmSettingChange = 0x001A;
    private const uint SmtoAbortIfHung = 0x0002;
    private const uint BroadcastTimeoutMs = 1000;

    /// <summary>
    /// Neither the computer nor the screen go to sleep while it is on. It belongs to the calling thread, which must
    /// stay alive: always the UI thread. Windows releases it when the app ends, even if it crashes.
    /// </summary>
    public static bool KeepAwake(bool isOn) =>
        SetThreadExecutionState(isOn ? EsContinuous | EsSystemRequired | EsDisplayRequired : EsContinuous) != 0;

    /// <summary>The same message Windows sends when the theme is changed from its settings. It may take a while.</summary>
    public static void BroadcastThemeChange() =>
        SendMessageTimeout(new IntPtr(HwndBroadcast), WmSettingChange, IntPtr.Zero, "ImmersiveColorSet", SmtoAbortIfHung, BroadcastTimeoutMs, out _);

    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(
        IntPtr hwnd, int message, IntPtr wParam, string lParam, uint flags, uint timeout, out IntPtr result);
}
