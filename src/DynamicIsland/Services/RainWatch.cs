using DynamicIsland.Models;

namespace DynamicIsland.Services;

/// <summary>Decides when to warn that it is going to rain: only once per rain episode.</summary>
public sealed class RainWatch
{
    public static readonly TimeSpan WarningTime = TimeSpan.FromHours(1);

    /// <summary>
    /// With no rain within this time, the episode is over. It is longer than the warning time: if the forecast delays
    /// the rain a little, or if it stops for a while, there is no second warning.
    /// </summary>
    public static readonly TimeSpan DryTime = TimeSpan.FromHours(2);

    private static readonly TimeSpan SlotLength = TimeSpan.FromMinutes(15);
    private const int RoundingMinutes = 5;

    /// <summary>It is raining, or the rain was already announced.</summary>
    public bool IsInEpisode { get; private set; }

    /// <summary>Restores the state of the previous run.</summary>
    public void Restore(bool isInEpisode) => IsInEpisode = isInEpisode;

    /// <param name="report">Forecast just received.</param>
    /// <param name="previous">When the previous one was received; null if there is none.</param>
    /// <returns>In how many minutes it starts, if a warning is due.</returns>
    public int? Update(WeatherReport report, DateTimeOffset? previous)
    {
        DateTimeOffset now = report.UpdatedAt;

        // With the computer off for a long time, what was known says nothing about the rain now.
        if (previous is null || now - previous > DryTime)
            IsInEpisode = false;

        DateTimeOffset? start = report.Rain
            .Where(slot => slot.End > now && slot.Precipitation > 0 && WeatherCode.IsRain(slot.Code))
            .Select(slot => (DateTimeOffset?)slot.End - SlotLength)
            .FirstOrDefault();

        if (WeatherCode.IsRain(report.Code) || start <= now)
        {
            IsInEpisode = true;
            return null;
        }

        if (start is null || start - now > DryTime)
        {
            IsInEpisode = false;
            return null;
        }

        if (IsInEpisode || start - now > WarningTime)
            return null;

        IsInEpisode = true;
        double minutes = (start.Value - now).TotalMinutes;
        return Math.Max(RoundingMinutes, (int)Math.Round(minutes / RoundingMinutes) * RoundingMinutes);
    }
}
