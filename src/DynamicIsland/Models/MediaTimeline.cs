namespace DynamicIsland.Models;

/// <summary>Position of the song at the instant UpdatedAt.</summary>
public sealed record MediaTimeline(TimeSpan Position, TimeSpan Duration, DateTimeOffset UpdatedAt)
{
    /// <summary>Apps report the position irregularly: between reports it is computed with the clock.</summary>
    public TimeSpan PositionAt(DateTimeOffset now, bool isPlaying)
    {
        TimeSpan position = isPlaying ? Position + (now - UpdatedAt) : Position;
        return TimeSpan.FromTicks(Math.Clamp(position.Ticks, 0, Duration.Ticks));
    }
}
