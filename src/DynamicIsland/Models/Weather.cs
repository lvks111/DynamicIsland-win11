using System.Text.Json.Serialization;

namespace DynamicIsland.Models;

/// <summary>A city from the search.</summary>
/// <param name="Region">Empty if unknown, same as the country.</param>
public sealed record WeatherCity(string Name, string Region, string Country, double Latitude, double Longitude)
{
    public static readonly WeatherCity Default = new("Santiago", "Región Metropolitana", "Chile", -33.45694, -70.64827);

    /// <summary>"Region, Country".</summary>
    [JsonIgnore]
    public string Place => string.Join(", ", new[] { Region, Country }.Where(part => !string.IsNullOrWhiteSpace(part)));

    [JsonIgnore]
    public string FullName => Place.Length > 0 ? $"{Name}, {Place}" : Name;

    /// <summary>What a screen reader says in the list of suggestions.</summary>
    public override string ToString() => FullName;
}

/// <param name="Code">WMO code. See WeatherCode.</param>
public sealed record HourForecast(DateTimeOffset Time, double Temperature, int Code, bool IsDay);

/// <param name="Time">The beginning of the day.</param>
public sealed record DayForecast(DateTimeOffset Time, double Max, double Min);

/// <summary>A quarter of an hour of the forecast.</summary>
/// <param name="End">When it ends: the precipitation is that of the previous 15 minutes.</param>
/// <param name="Precipitation">In mm.</param>
public sealed record RainForecast(DateTimeOffset End, double Precipitation, int Code);

/// <summary>The weather of a city at the moment it was requested. The times come in its time zone.</summary>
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
    /// <summary>High and low of the day; null if the forecast no longer covers it.</summary>
    public DayForecast? GetDay(DateTimeOffset now) => Days.LastOrDefault(day => day.Time <= now && now < day.Time.AddDays(1));

    public IEnumerable<HourForecast> GetNextHours(DateTimeOffset now, int count) => Hours.Where(hour => hour.Time > now).Take(count);
}
