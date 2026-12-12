namespace DynamicIsland.Services;

/// <summary>Una de las opciones para elegir dónde va la isla. Las comparten la bandeja y la ventana de ajustes.</summary>
public sealed record MonitorOption(string Name, MonitorMode Mode, string? Device, bool IsChosen)
{
    public static IReadOnlyList<MonitorOption> List(AppSettings settings, IReadOnlyList<MonitorInfo> monitors)
    {
        bool isFixed = settings.MonitorMode == MonitorMode.Fixed;
        var options = new List<MonitorOption>
        {
            new("Principal", MonitorMode.Primary, null, settings.MonitorMode == MonitorMode.Primary),
        };

        options.AddRange(monitors.Select(monitor =>
            new MonitorOption(monitor.Name, MonitorMode.Fixed, monitor.Device, isFixed && monitor.Device == settings.MonitorDevice)));

        // Sigue elegido aunque no esté: al volver a conectarlo, la isla vuelve a él.
        if (isFixed && options.TrueForAll(option => !option.IsChosen))
            options.Add(new("Monitor desconectado", MonitorMode.Fixed, settings.MonitorDevice, true));

        options.Add(new("Seguir la ventana activa", MonitorMode.FollowActiveWindow, null, settings.MonitorMode == MonitorMode.FollowActiveWindow));
        return options;
    }

    public void ApplyTo(AppSettings settings)
    {
        settings.MonitorMode = Mode;
        settings.MonitorDevice = Device ?? settings.MonitorDevice;
    }
}
