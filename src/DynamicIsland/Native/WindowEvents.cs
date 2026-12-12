using System.Runtime.InteropServices;
using System.Text;

namespace DynamicIsland.Native;

/// <summary>Window events from the whole system and monitor data.</summary>
internal static class WindowEvents
{
    public const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
    public const uint EVENT_OBJECT_LOCATIONCHANGE = 0x800B;
    public const int OBJID_WINDOW = 0;
    public const int CHILDID_SELF = 0;

    // Out of context: they arrive through the message queue of the thread that registered them, the UI one.
    private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
    private const uint WINEVENT_SKIPOWNPROCESS = 0x0002;

    private const uint MONITOR_DEFAULTTONEAREST = 2;
    private const uint MONITORINFOF_PRIMARY = 1;
    private const int GWL_STYLE = -16;
    private const long WS_CAPTION = 0x00C00000;

    private static readonly IntPtr HWND_TOPMOST = new(-1);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOACTIVATE = 0x0010;

    public delegate void WinEventProc(
        IntPtr hook, uint eventType, IntPtr hwnd, int objectId, int childId, uint thread, uint time);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MONITORINFOEX
    {
        public int Size;
        public Win32.RECT Monitor;
        public Win32.RECT WorkArea;
        public uint Flags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string Device;
    }

    private delegate bool MonitorEnumProc(IntPtr monitor, IntPtr hdc, IntPtr rect, IntPtr data);

    /// <summary>Listens to an event, only from other processes. With processId and threadId, only from that thread.</summary>
    public static IntPtr Hook(uint eventType, WinEventProc callback, uint processId = 0, uint threadId = 0) =>
        SetWinEventHook(eventType, eventType, IntPtr.Zero, callback, processId, threadId,
            WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);

    public static void Unhook(IntPtr hook)
    {
        if (hook != IntPtr.Zero)
            UnhookWinEvent(hook);
    }

    public static uint GetThread(IntPtr hwnd, out uint processId) => GetWindowThreadProcessId(hwnd, out processId);

    public static IntPtr Foreground => GetForegroundWindow();

    public static string GetClassName(IntPtr hwnd)
    {
        var name = new StringBuilder(256);
        return GetClassName(hwnd, name, name.Capacity) > 0 ? name.ToString() : "";
    }

    public static bool TryGetWindowRect(IntPtr hwnd, out Win32.RECT rect) => GetWindowRect(hwnd, out rect);

    /// <summary>Maximized as a normal window, with a title bar: it isn't full screen even if it covers the monitor.</summary>
    public static bool IsMaximizedWithCaption(IntPtr hwnd) =>
        IsZoomed(hwnd) && (GetWindowLongPtr(hwnd, GWL_STYLE).ToInt64() & WS_CAPTION) == WS_CAPTION;

    public static IntPtr GetMonitor(IntPtr hwnd) => MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);

    /// <summary>Connected monitors: identifier, bounds in physical pixels and whether it is the primary one.</summary>
    public static List<(IntPtr Handle, string Device, Win32.RECT Bounds, bool IsPrimary)> GetMonitors()
    {
        var monitors = new List<(IntPtr, string, Win32.RECT, bool)>();

        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (monitor, _, _, _) =>
        {
            if (TryGetMonitorInfo(monitor, out MONITORINFOEX info))
                monitors.Add((monitor, info.Device, info.Monitor, (info.Flags & MONITORINFOF_PRIMARY) != 0));

            return true;
        }, IntPtr.Zero);

        return monitors;
    }

    public static string? GetMonitorDevice(IntPtr monitor) =>
        TryGetMonitorInfo(monitor, out MONITORINFOEX info) ? info.Device : null;

    /// <summary>Puts it back on top of everything, without taking the focus from anyone.</summary>
    public static void ReaffirmTopmost(IntPtr hwnd) =>
        SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOACTIVATE | SWP_NOMOVE | SWP_NOSIZE);

    /// <summary>Windows notification state (QUNS_*); 0 if it couldn't be read.</summary>
    public static int QueryNotificationState() =>
        SHQueryUserNotificationState(out int state) == 0 ? state : 0;

    private static bool TryGetMonitorInfo(IntPtr monitor, out MONITORINFOEX info)
    {
        info = new MONITORINFOEX { Size = Marshal.SizeOf<MONITORINFOEX>() };
        return GetMonitorInfo(monitor, ref info);
    }

    [DllImport("user32.dll")]
    private static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr module, WinEventProc callback,
        uint processId, uint threadId, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWinEvent(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hwnd, StringBuilder name, int capacity);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr hwnd, out Win32.RECT rect);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsZoomed(IntPtr hwnd);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc callback, IntPtr data);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFOEX info);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

    [DllImport("shell32.dll")]
    private static extern int SHQueryUserNotificationState(out int state);
}
