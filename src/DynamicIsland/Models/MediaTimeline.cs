namespace DynamicIsland.Models;

/// <summary>Posición de la canción en el instante UpdatedAt.</summary>
public sealed record MediaTimeline(TimeSpan Position, TimeSpan Duration, DateTimeOffset UpdatedAt)
{
    /// <summary>Las apps informan la posición de forma irregular: entre avisos se calcula con el reloj.</summary>
    public TimeSpan PositionAt(DateTimeOffset now, bool isPlaying)
    {
        TimeSpan position = isPlaying ? Position + (now - UpdatedAt) : Position;
        return TimeSpan.FromTicks(Math.Clamp(position.Ticks, 0, Duration.Ticks));
    }
}
