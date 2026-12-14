using System.Text.Json;
using System.Text.Json.Serialization;
using DynamicIsland.Activities;
using DynamicIsland.Models;

namespace DynamicIsland.Services;

/// <summary>How much the island bounces when it changes shape.</summary>
public enum IslandBounce { Soft, Normal, Strong }

/// <summary>How long the island takes to change shape.</summary>
public enum IslandSpeed { Slow, Normal, Fast }

/// <summary>How long music can stay paused before leaving the island.</summary>
public enum PausedMusicHide { OneMinute, FiveMinutes, FifteenMinutes, Never }

public static class PausedMusicHideExtensions
{
    /// <returns>null with Never.</returns>
    public static TimeSpan? ToDelay(this PausedMusicHide option) => option switch
    {
        PausedMusicHide.OneMinute => TimeSpan.FromMinutes(1),
        PausedMusicHide.FiveMinutes => TimeSpan.FromMinutes(5),
        PausedMusicHide.FifteenMinutes => TimeSpan.FromMinutes(15),
        _ => null,
    };
}

/// <summary>The initial values are the default values.</summary>
public sealed class AppSettings
{
    // Limits of what can be chosen; they also apply to a file edited by hand.
    public const int MinIslandSize = 80;
    public const int MaxIslandSize = 130;
    public const int MaxTopMargin = 16;
    public const int MaxExpandDelay = 300;
    public const int MinCollapseDelay = 100;
    public const int MaxCollapseDelay = 1000;
    public const int MinVolumeStep = 1;
    public const int MaxVolumeStep = 10;

    /// <summary>Version of the file format. See SettingsFile.</summary>
    public int SchemaVersion { get; set; } = SettingsFile.CurrentVersion;

    // General.
    public AppLanguage Language { get; set; } = AppLanguage.Automatic;
    public bool StartWithWindows { get; set; }
    public bool ShowInStartMenu { get; set; } = true;
    public FullscreenMode FullscreenMode { get; set; } = FullscreenMode.OnlyAlerts;
    public MonitorMode MonitorMode { get; set; } = MonitorMode.Primary;

    /// <summary>Device name (\\.\DISPLAY2) with MonitorMode.Fixed.</summary>
    public string? MonitorDevice { get; set; }

    // Appearance.

    /// <summary>As a percentage.</summary>
    public int IslandSize { get; set; } = 100;

    /// <summary>Distance from the top edge, in DIP.</summary>
    public int TopMargin { get; set; } = 6;

    public IslandBounce Bounce { get; set; } = IslandBounce.Normal;
    public IslandSpeed Speed { get; set; } = IslandSpeed.Normal;

    // Behavior. Delays in milliseconds.
    public int ExpandDelay { get; set; } = 60;
    public int CollapseDelay { get; set; } = 350;
    public bool WheelChangesVolume { get; set; } = true;

    /// <summary>How much each wheel step changes the volume, as a percentage.</summary>
    public int VolumeStep { get; set; } = 2;

    public bool ClickOpensApp { get; set; } = true;
    public PausedMusicHide HidePausedMusic { get; set; } = PausedMusicHide.FiveMinutes;

    // Activities.
    public bool MusicEnabled { get; set; } = true;
    public bool VolumeEnabled { get; set; } = true;
    public bool MicrophoneEnabled { get; set; } = true;
    public bool HeadphonesEnabled { get; set; } = true;
    public bool ShelfEnabled { get; set; } = true;
    public bool TimersEnabled { get; set; } = true;

    /// <summary>Whether an item leaves the file shelf after dropping it in another app.</summary>
    public bool ShelfRemoveAfterDrag { get; set; } = true;

    // Control center: the buttons that appear, in their order.
    public List<ControlCenterButton> ControlCenterButtons { get; set; } = [.. Enum.GetValues<ControlCenterButton>()];

    // Game mode. It only works with its button in the control center.
    public bool GameModeAutomatic { get; set; } = true;
    public bool GameModeBoostsPower { get; set; } = true;
    public bool GameModeSilencesNotices { get; set; } = true;

    /// <summary>Process names that are never games, even full screen.</summary>
    public List<string> GameModeExclusions { get; set; } = [.. GameRules.DefaultExclusions];

    // Weather.

    /// <summary>When off, there are no network requests at all.</summary>
    public bool WeatherEnabled { get; set; } = true;

    public WeatherCity WeatherCity { get; set; } = WeatherCity.Default;
    public bool RainAlertEnabled { get; set; } = true;

    /// <summary>On the empty pill, without the mouse over it.</summary>
    public bool ShowTemperature { get; set; }

    /// <summary>What a newer version wrote: it is kept when saving.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; set; }

    /// <summary>Brings each value into its allowed range.</summary>
    public void Normalize()
    {
        IslandSize = Math.Clamp(IslandSize, MinIslandSize, MaxIslandSize);
        TopMargin = Math.Clamp(TopMargin, 0, MaxTopMargin);
        ExpandDelay = Math.Clamp(ExpandDelay, 0, MaxExpandDelay);
        CollapseDelay = Math.Clamp(CollapseDelay, MinCollapseDelay, MaxCollapseDelay);
        VolumeStep = Math.Clamp(VolumeStep, MinVolumeStep, MaxVolumeStep);

        if (!Enum.IsDefined(HidePausedMusic))
            HidePausedMusic = PausedMusicHide.FiveMinutes;

        ControlCenterButtons = (ControlCenterButtons ?? []).Where(Enum.IsDefined).Distinct().ToList();
        GameModeExclusions = (GameModeExclusions ?? [])
            .Select(name => GameRules.Normalize(name ?? ""))
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (WeatherCity is not { Name.Length: > 0, Latitude: >= -90 and <= 90, Longitude: >= -180 and <= 180 })
            WeatherCity = WeatherCity.Default;
    }

    /// <summary>Goes back to the default values without changing the object, because others hold the reference.</summary>
    public void Reset()
    {
        var defaults = new AppSettings();

        foreach (var property in typeof(AppSettings).GetProperties())
        {
            if (property.Name is not (nameof(SchemaVersion) or nameof(Unknown)))
                property.SetValue(this, property.GetValue(defaults));
        }
    }
}
