namespace DynamicIsland.Services;

/// <summary>What the icon shows.</summary>
public enum WeatherKind { Clear, PartlyCloudy, Cloudy, Fog, Rain, Storm, Snow }

/// <summary>WMO 4677 codes, the ones Open-Meteo uses to describe the weather.</summary>
public static class WeatherCode
{
    public static WeatherKind GetKind(int code) => code switch
    {
        0 or 1 => WeatherKind.Clear,
        2 => WeatherKind.PartlyCloudy,
        45 or 48 => WeatherKind.Fog,
        >= 51 and <= 67 or >= 80 and <= 82 => WeatherKind.Rain,
        >= 71 and <= 77 or 85 or 86 => WeatherKind.Snow,
        >= 95 and <= 99 => WeatherKind.Storm,
        _ => WeatherKind.Cloudy,
    };

    public static bool IsRain(int code) => GetKind(code) is WeatherKind.Rain or WeatherKind.Storm;

    /// <summary>Empty if the code is unknown.</summary>
    public static string GetDescription(int code) => GetKey(code) is { } key ? Localizer.Current.Get(key) : "";

    private static string? GetKey(int code) => code switch
    {
        0 => "WeatherClear",
        1 => "WeatherMostlyClear",
        2 => "WeatherPartlyCloudy",
        3 => "WeatherCloudy",
        45 => "WeatherFog",
        48 => "WeatherIcyFog",
        51 => "WeatherLightDrizzle",
        53 => "WeatherDrizzle",
        55 => "WeatherHeavyDrizzle",
        56 or 57 => "WeatherFreezingDrizzle",
        61 => "WeatherLightRain",
        63 => "WeatherRain",
        65 => "WeatherHeavyRain",
        66 or 67 => "WeatherFreezingRain",
        71 => "WeatherLightSnow",
        73 => "WeatherSnow",
        75 => "WeatherHeavySnow",
        77 => "WeatherSnowGrains",
        80 => "WeatherLightShowers",
        81 => "WeatherShowers",
        82 => "WeatherHeavyShowers",
        85 => "WeatherSnowShowers",
        86 => "WeatherHeavySnowShowers",
        95 => "WeatherThunderstorm",
        96 or 99 => "WeatherStormWithHail",
        _ => null,
    };
}
