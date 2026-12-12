using DynamicIsland.Models;

namespace DynamicIsland.Services;

/// <summary>Decide cuándo avisar que va a llover: una sola vez por episodio de lluvia.</summary>
public sealed class RainWatch
{
    public static readonly TimeSpan WarningTime = TimeSpan.FromHours(1);

    /// <summary>
    /// Sin lluvia en este plazo, el episodio terminó. Es más largo que el del aviso: si el pronóstico la atrasa
    /// un poco, o si para un rato, no se avisa de nuevo.
    /// </summary>
    public static readonly TimeSpan DryTime = TimeSpan.FromHours(2);

    private static readonly TimeSpan SlotLength = TimeSpan.FromMinutes(15);
    private const int RoundingMinutes = 5;

    /// <summary>Llueve, o ya se avisó que va a llover.</summary>
    public bool IsInEpisode { get; private set; }

    /// <summary>Recupera el estado de la ejecución anterior.</summary>
    public void Restore(bool isInEpisode) => IsInEpisode = isInEpisode;

    /// <param name="report">Pronóstico recién recibido.</param>
    /// <param name="previous">Cuándo se recibió el anterior; null si no hay.</param>
    /// <returns>En cuántos minutos empieza, si hay que avisar.</returns>
    public int? Update(WeatherReport report, DateTimeOffset? previous)
    {
        DateTimeOffset now = report.UpdatedAt;

        // Con el equipo apagado mucho rato, lo que se sabía ya no dice nada de la lluvia de ahora.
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
