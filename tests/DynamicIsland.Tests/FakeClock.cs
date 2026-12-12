namespace DynamicIsland.Tests;

/// <summary>Manual clock, to test delays without waiting.</summary>
internal sealed class FakeClock : TimeProvider
{
    private readonly List<(TimeSpan Due, Action Action)> _pending = [];
    private TimeSpan _now;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    /// <summary>Delays not yet due: what in the app would be active timers.</summary>
    public int PendingCount => _pending.Count;

    public override long GetTimestamp() => _now.Ticks;

    // Noon in UTC: jumps of one day don't cross another date because of the time zone.
    public override DateTimeOffset GetUtcNow() => new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero) + _now;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public Action Schedule(TimeSpan delay, Action action)
    {
        var entry = (_now + delay, action);
        _pending.Add(entry);
        return () => _pending.Remove(entry);
    }

    public void Advance(double seconds)
    {
        TimeSpan end = _now + TimeSpan.FromSeconds(seconds);

        // One by one and in order, because each action can schedule or cancel others.
        while (_pending.Any(entry => entry.Due <= end))
        {
            var next = _pending.MinBy(entry => entry.Due);
            _pending.Remove(next);
            _now = next.Due;
            next.Action();
        }

        _now = end;
    }

    /// <summary>Time passes without any delay coming due, as if the app froze.</summary>
    public void Freeze(double seconds) => _now += TimeSpan.FromSeconds(seconds);
}
