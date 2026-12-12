using System.Text.Json.Serialization;

namespace DynamicIsland.Models;

/// <summary>Una ciudad del buscador.</summary>
/// <param name="Region">Vacía si no se conoce, igual que el país.</param>
public sealed record WeatherCity(string Name, string Region, string Country, double Latitude, double Longitude)
{
    public static readonly WeatherCity Default = new("Santiago", "Región Metropolitana", "Chile", -33.45694, -70.64827);

    /// <summary>"Región, País".</summary>
    [JsonIgnore]
    public string Place => string.Join(", ", new[] { Region, Country }.Where(part => !string.IsNullOrWhiteSpace(part)));

    [JsonIgnore]
    public string FullName => Place.Length > 0 ? $"{Name}, {Place}" : Name;
}

/// <param name="Code">Código WMO. Ver WeatherCode.</param>
public sealed record HourForecast(DateTimeOffset Time, double Temperature, int Code, bool IsDay);

/// <param name="Time">El comienzo del día.</param>
public sealed record DayForecast(DateTimeOffset Time, double Max, double Min);

/// <summary>Un cuarto de hora del pronóstico.</summary>
/// <param name="End">Cuándo termina: la precipitación es la de los 15 minutos anteriores.</param>
/// <param name="Precipitation">En mm.</param>
public sealed record RainForecast(DateTimeOffset End, double Precipitation, int Code);

/// <summary>El clima de una ciudad en el momento en que se consultó. Las horas vienen en su zona horaria.</summary>
public sealed record WeatherReport(
    WeatherCity City,
    DateTimeOffset UpdatedAt,
    double Temperature,
    int Code,
    bool IsDay,
    IReadOnlyList<DayForecast> Days,
    IReadOnlyList<HourForecast> Hours,
    IReadOnlyList<RainForecast> Rain)
{
    /// <summary>Máxima y mínima del día; null si el pronóstico ya no lo cubre.</summary>
    public DayForecast? GetDay(DateTimeOffset now) => Days.LastOrDefault(day => day.Time <= now && now < day.Time.AddDays(1));

    public IEnumerable<HourForecast> GetNextHours(DateTimeOffset now, int count) => Hours.Where(hour => hour.Time > now).Take(count);
}
