namespace DynamicIsland.Services;

/// <summary>Measures real elapsed time, with pauses. It doesn't add up ticks, so it doesn't drift.</summary>
/// <param name="time">System clock, or a fake one in the tests.</param>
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
