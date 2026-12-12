using System.Windows;

namespace DynamicIsland.Services;

public enum FullscreenMode
{
    /// <summary>It hides, except for the timer alert and the volume notice.</summary>
    OnlyAlerts,
    HideAlways,
    ShowAlways,
}

public enum MonitorMode
{
    Primary,

    /// <summary>The monitor in AppSettings.MonitorDevice, or the primary one while it is disconnected.</summary>
    Fixed,
    FollowActiveWindow,
}

/// <summary>A connected monitor. Bounds in physical pixels.</summary>
public sealed record MonitorInfo(string Device, Rect Bounds, bool IsPrimary)
{
    /// <summary>The number Windows uses: \\.\DISPLAY2 is number 2.</summary>
    public int Number => int.TryParse(new string(Device.Reverse().TakeWhile(char.IsDigit).Reverse().ToArray()), out int n) ? n : 0;

    public string Name => Localizer.Current.Format("MonitorName", Number, (int)Bounds.Width, (int)Bounds.Height);
}

/// <summary>The foreground window, in physical pixels.</summary>
public sealed record ForegroundInfo(
    string ClassName,
    Rect Bounds,
    string MonitorDevice,
    Rect MonitorBounds,
    bool IsMaximizedWithCaption);

/// <summary>Decisions about where and when to show the island. With no Windows involved, so that they can be tested.</summary>
public static class ScreenRules
{
    // States of SHQueryUserNotificationState.
    public const int QunsRunningD3DFullScreen = 3;
    public const int QunsPresentationMode = 4;

    private static readonly HashSet<string> ShellClasses =
        ["Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd"];

    /// <summary>Whether something is full screen on the monitor of the island.</summary>
    public static bool IsFullscreen(ForegroundInfo? foreground, string? islandMonitor, int notificationState)
    {
        if (foreground is null || foreground.MonitorDevice != islandMonitor || ShellClasses.Contains(foreground.ClassName))
            return false;

        // Games in exclusive full screen and presentations, even if the window doesn't cover the monitor.
        if (notificationState is QunsRunningD3DFullScreen or QunsPresentationMode)
            return true;

        // A maximized window goes a few pixels beyond the monitor because of its invisible borders, and with the
        // taskbar hidden it covers it entirely: it doesn't count either.
        return !foreground.IsMaximizedWithCaption && Covers(foreground.Bounds, foreground.MonitorBounds);
    }

    public static bool ShouldShow(FullscreenMode mode, bool isFullscreen, bool hasAlert) => mode switch
    {
        _ when !isFullscreen => true,
        FullscreenMode.ShowAlways => true,
        FullscreenMode.OnlyAlerts => hasAlert,
        _ => false,
    };

    /// <summary>Monitor where the island goes; null if there is none.</summary>
    /// <param name="foregroundMonitor">Monitor of the active window, if known.</param>
    /// <param name="currentMonitor">Where it is now: when following the active window, it stays if there is no other.</param>
    public static MonitorInfo? ChooseMonitor(
        MonitorMode mode,
        string? fixedDevice,
        IReadOnlyList<MonitorInfo> monitors,
        string? foregroundMonitor,
        string? currentMonitor)
    {
        MonitorInfo? primary = monitors.FirstOrDefault(monitor => monitor.IsPrimary) ?? monitors.FirstOrDefault();
        MonitorInfo? Find(string? device) => monitors.FirstOrDefault(monitor => monitor.Device == device);

        return mode switch
        {
            MonitorMode.Fixed => Find(fixedDevice) ?? primary,
            MonitorMode.FollowActiveWindow => Find(foregroundMonitor) ?? Find(currentMonitor) ?? primary,
            _ => primary,
        };
    }

    private static bool Covers(Rect window, Rect monitor) =>
        window.Left <= monitor.Left && window.Top <= monitor.Top
        && window.Right >= monitor.Right && window.Bottom >= monitor.Bottom;
}
