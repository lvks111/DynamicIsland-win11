namespace DynamicIsland.Services;

/// <summary>Lo que muestra el ícono.</summary>
public enum WeatherKind { Clear, PartlyCloudy, Cloudy, Fog, Rain, Storm, Snow }

/// <summary>Códigos WMO 4677, los que usa Open-Meteo para describir el clima.</summary>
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

    /// <summary>Vacía si el código no se conoce.</summary>
    public static string GetDescription(int code) => code switch
    {
        0 => "Despejado",
        1 => "Mayormente despejado",
        2 => "Parcialmente nublado",
        3 => "Nublado",
        45 => "Niebla",
        48 => "Niebla con escarcha",
        51 => "Llovizna ligera",
        53 => "Llovizna",
        55 => "Llovizna intensa",
        56 or 57 => "Llovizna helada",
        61 => "Lluvia ligera",
        63 => "Lluvia",
        65 => "Lluvia intensa",
        66 or 67 => "Lluvia helada",
        71 => "Nieve ligera",
        73 => "Nieve",
        75 => "Nieve intensa",
        77 => "Nieve granulada",
        80 => "Chubascos ligeros",
        81 => "Chubascos",
        82 => "Chubascos fuertes",
        85 => "Chubascos de nieve",
        86 => "Nevadas fuertes",
        95 => "Tormenta",
        96 or 99 => "Tormenta con granizo",
        _ => "",
    };
}
