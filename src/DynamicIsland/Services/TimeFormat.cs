namespace DynamicIsland.Services;

public static class TimeFormat
{
    /// <summary>"0:12", "12:34" or "1:02:03".</summary>
    public static string Format(long seconds)
    {
        long hours = seconds / 3600;
        long minutes = seconds / 60 % 60;

        return hours > 0
            ? $"{hours}:{minutes:00}:{seconds % 60:00}"
            : $"{minutes}:{seconds % 60:00}";
    }
}
