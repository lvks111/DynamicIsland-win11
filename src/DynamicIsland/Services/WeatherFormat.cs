namespace DynamicIsland.Services;

public static class WeatherFormat
{
    /// <summary>"24°". Going through int avoids a "-0°".</summary>
    public static string Temperature(double value) => $"{(int)Math.Round(value, MidpointRounding.AwayFromZero)}°";

    /// <summary>When an outdated report is from: "at 2:30 PM", or "on Dec 9" if it was another day.</summary>
    public static string Age(DateTimeOffset updatedAt, DateTimeOffset now) =>
        updatedAt.Date == now.Date
            ? Localizer.Current.Format("AgeToday", Localizer.Current.FormatTime(updatedAt))
            : Localizer.Current.Format("AgeDate", Localizer.Current.FormatDate(updatedAt));
}
