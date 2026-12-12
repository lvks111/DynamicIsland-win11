namespace DynamicIsland.Services;

/// <summary>One of the options to choose where the island goes. The tray and the settings window share them.</summary>
public sealed record MonitorOption(string Name, MonitorMode Mode, string? Device, bool IsChosen)
{
    public static IReadOnlyList<MonitorOption> List(AppSettings settings, IReadOnlyList<MonitorInfo> monitors)
    {
        bool isFixed = settings.MonitorMode == MonitorMode.Fixed;
        var options = new List<MonitorOption>
        {
            new(Localizer.Current.Get("MonitorPrimary"), MonitorMode.Primary, null, settings.MonitorMode == MonitorMode.Primary),
        };

        options.AddRange(monitors.Select(monitor =>
            new MonitorOption(monitor.Name, MonitorMode.Fixed, monitor.Device, isFixed && monitor.Device == settings.MonitorDevice)));

        // Still chosen even if it isn't there: when it is plugged back in, the island returns to it.
        if (isFixed && options.TrueForAll(option => !option.IsChosen))
            options.Add(new(Localizer.Current.Get("MonitorDisconnected"), MonitorMode.Fixed, settings.MonitorDevice, true));

        options.Add(new(Localizer.Current.Get("MonitorFollow"), MonitorMode.FollowActiveWindow, null, settings.MonitorMode == MonitorMode.FollowActiveWindow));
        return options;
    }

    public void ApplyTo(AppSettings settings)
    {
        settings.MonitorMode = Mode;
        settings.MonitorDevice = Device ?? settings.MonitorDevice;
    }

    /// <summary>What a screen reader says in the list of monitors.</summary>
    public override string ToString() => Name;
}
