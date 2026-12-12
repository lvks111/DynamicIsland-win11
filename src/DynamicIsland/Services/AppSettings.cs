using System.Text.Json;
using System.Text.Json.Serialization;
using DynamicIsland.Models;

namespace DynamicIsland.Services;

/// <summary>Cuánto rebota la isla al cambiar de forma.</summary>
public enum IslandBounce { Soft, Normal, Strong }

/// <summary>Cuánto tarda la isla en cambiar de forma.</summary>
public enum IslandSpeed { Slow, Normal, Fast }

/// <summary>Los valores iniciales son los valores por defecto.</summary>
public sealed class AppSettings
{
    // Límites de lo que se puede elegir; también se aplican a un archivo editado a mano.
    public const int MinIslandSize = 80;
    public const int MaxIslandSize = 130;
    public const int MaxTopMargin = 16;
    public const int MaxExpandDelay = 300;
    public const int MinCollapseDelay = 100;
    public const int MaxCollapseDelay = 1000;
    public const int MinVolumeStep = 1;
    public const int MaxVolumeStep = 10;

    /// <summary>Versión del formato del archivo. Ver SettingsFile.</summary>
    public int SchemaVersion { get; set; } = SettingsFile.CurrentVersion;

    // General.
    public bool StartWithWindows { get; set; }
    public FullscreenMode FullscreenMode { get; set; } = FullscreenMode.OnlyAlerts;
    public MonitorMode MonitorMode { get; set; } = MonitorMode.Primary;

    /// <summary>Nombre del dispositivo (\\.\DISPLAY2) con MonitorMode.Fixed.</summary>
    public string? MonitorDevice { get; set; }

    // Apariencia.

    /// <summary>En porcentaje.</summary>
    public int IslandSize { get; set; } = 100;

    /// <summary>Separación del borde superior, en DIP.</summary>
    public int TopMargin { get; set; } = 6;

    public IslandBounce Bounce { get; set; } = IslandBounce.Normal;
    public IslandSpeed Speed { get; set; } = IslandSpeed.Normal;

    // Comportamiento. Las esperas, en milisegundos.
    public int ExpandDelay { get; set; } = 60;
    public int CollapseDelay { get; set; } = 350;
    public bool WheelChangesVolume { get; set; } = true;

    /// <summary>Lo que cambia el volumen con cada paso de la rueda, en porcentaje.</summary>
    public int VolumeStep { get; set; } = 2;

    public bool ClickOpensApp { get; set; } = true;

    // Actividades.
    public bool MusicEnabled { get; set; } = true;
    public bool VolumeEnabled { get; set; } = true;
    public bool MicrophoneEnabled { get; set; } = true;
    public bool HeadphonesEnabled { get; set; } = true;
    public bool ShelfEnabled { get; set; } = true;
    public bool TimersEnabled { get; set; } = true;

    /// <summary>Si un elemento se quita de la bandeja de archivos después de soltarlo en otra app.</summary>
    public bool ShelfRemoveAfterDrag { get; set; } = true;

    // Clima.

    /// <summary>Desactivado, no hay ninguna petición de red.</summary>
    public bool WeatherEnabled { get; set; } = true;

    public WeatherCity WeatherCity { get; set; } = WeatherCity.Default;
    public bool RainAlertEnabled { get; set; } = true;

    /// <summary>En la píldora vacía, sin el mouse encima.</summary>
    public bool ShowTemperature { get; set; }

    /// <summary>Lo que escribió una versión más nueva: se conserva al guardar.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; set; }

    /// <summary>Lleva cada valor a su rango permitido.</summary>
    public void Normalize()
    {
        IslandSize = Math.Clamp(IslandSize, MinIslandSize, MaxIslandSize);
        TopMargin = Math.Clamp(TopMargin, 0, MaxTopMargin);
        ExpandDelay = Math.Clamp(ExpandDelay, 0, MaxExpandDelay);
        CollapseDelay = Math.Clamp(CollapseDelay, MinCollapseDelay, MaxCollapseDelay);
        VolumeStep = Math.Clamp(VolumeStep, MinVolumeStep, MaxVolumeStep);

        if (WeatherCity is not { Name.Length: > 0, Latitude: >= -90 and <= 90, Longitude: >= -180 and <= 180 })
            WeatherCity = WeatherCity.Default;
    }

    /// <summary>Vuelve a los valores por defecto sin cambiar de objeto, porque otros guardan la referencia.</summary>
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
