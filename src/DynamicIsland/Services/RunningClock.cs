namespace DynamicIsland.Services;

/// <summary>Mide tiempo real transcurrido, con pausas. No suma ticks, así que no se desfasa.</summary>
/// <param name="time">Reloj del sistema, o uno falso en los tests.</param>
public sealed class RunningClock(TimeProvider time)
{
    private TimeSpan _accumulated;
    private long? _startedAt;

    public bool IsRunning => _startedAt is not null;

    public TimeSpan Elapsed => _startedAt is { } start ? _accumulated + time.GetElapsedTime(start) : _accumulated;

    public void Start() => _startedAt ??= time.GetTimestamp();

    public void Pause()
    {
        _accumulated = Elapsed;
        _startedAt = null;
    }

    public void Reset()
    {
        _accumulated = TimeSpan.Zero;
        _startedAt = null;
    }
}
