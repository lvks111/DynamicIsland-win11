using System.Windows;

namespace DynamicIsland.Services;

public enum FullscreenMode
{
    /// <summary>Se oculta, salvo para la alerta del temporizador y el aviso de volumen.</summary>
    OnlyAlerts,
    HideAlways,
    ShowAlways,
}

public enum MonitorMode
{
    Primary,

    /// <summary>El monitor de AppSettings.MonitorDevice, o el principal mientras esté desconectado.</summary>
    Fixed,
    FollowActiveWindow,
}

/// <summary>Un monitor conectado. Bounds en píxeles físicos.</summary>
public sealed record MonitorInfo(string Device, Rect Bounds, bool IsPrimary)
{
    /// <summary>El número que usa Windows: \\.\DISPLAY2 es el 2.</summary>
    public int Number => int.TryParse(new string(Device.Reverse().TakeWhile(char.IsDigit).Reverse().ToArray()), out int n) ? n : 0;

    public string Name => $"Monitor {Number} — {Bounds.Width:0}x{Bounds.Height:0}";
}

/// <summary>La ventana en primer plano, en píxeles físicos.</summary>
public sealed record ForegroundInfo(
    string ClassName,
    Rect Bounds,
    string MonitorDevice,
    Rect MonitorBounds,
    bool IsMaximizedWithCaption);

/// <summary>Decisiones sobre dónde y cuándo mostrar la isla. Sin Windows de por medio, para poder probarlas.</summary>
public static class ScreenRules
{
    // Estados de SHQueryUserNotificationState.
    public const int QunsRunningD3DFullScreen = 3;
    public const int QunsPresentationMode = 4;

    private static readonly HashSet<string> ShellClasses =
        ["Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd"];

    /// <summary>Si hay algo en pantalla completa en el monitor de la isla.</summary>
    public static bool IsFullscreen(ForegroundInfo? foreground, string? islandMonitor, int notificationState)
    {
        if (foreground is null || foreground.MonitorDevice != islandMonitor || ShellClasses.Contains(foreground.ClassName))
            return false;

        // Juegos en pantalla completa exclusiva y presentaciones, aunque la ventana no cubra el monitor.
        if (notificationState is QunsRunningD3DFullScreen or QunsPresentationMode)
            return true;

        // Una ventana maximizada se pasa unos píxeles del monitor por sus bordes invisibles, y con la barra
        // de tareas oculta lo cubre entero: tampoco cuenta.
        return !foreground.IsMaximizedWithCaption && Covers(foreground.Bounds, foreground.MonitorBounds);
    }

    public static bool ShouldShow(FullscreenMode mode, bool isFullscreen, bool hasAlert) => mode switch
    {
        _ when !isFullscreen => true,
        FullscreenMode.ShowAlways => true,
        FullscreenMode.OnlyAlerts => hasAlert,
        _ => false,
    };

    /// <summary>Monitor donde va la isla; null si no hay ninguno.</summary>
    /// <param name="foregroundMonitor">Monitor de la ventana activa, si se conoce.</param>
    /// <param name="currentMonitor">Donde está ahora: siguiendo la ventana activa, se queda si no hay otra.</param>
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
