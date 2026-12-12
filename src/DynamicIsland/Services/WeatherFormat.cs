using System.Globalization;

namespace DynamicIsland.Services;

public static class WeatherFormat
{
    /// <summary>"24°". El paso por int evita un "-0°".</summary>
    public static string Temperature(double value) => $"{(int)Math.Round(value, MidpointRounding.AwayFromZero)}°";

    /// <summary>"15:00".</summary>
    public static string Hour(DateTimeOffset time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>De cuándo es un dato atrasado: "a las 14:30", o "el 9/12" si es de otro día.</summary>
    public static string Age(DateTimeOffset updatedAt, DateTimeOffset now) =>
        updatedAt.Date == now.Date ? $"a las {Hour(updatedAt)}" : $"el {updatedAt.Day}/{updatedAt.Month}";
}
