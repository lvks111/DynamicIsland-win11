namespace DynamicIsland.Tests;

/// <summary>Reloj manual, para probar esperas sin esperar.</summary>
internal sealed class FakeClock : TimeProvider
{
    private readonly List<(TimeSpan Due, Action Action)> _pending = [];
    private TimeSpan _now;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    /// <summary>Esperas sin cumplir: lo que en la app serían timers activos.</summary>
    public int PendingCount => _pending.Count;

    public override long GetTimestamp() => _now.Ticks;

    // Mediodía en UTC: los saltos de un día no cruzan otra fecha por la zona horaria.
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

        // De a una y en orden, porque cada acción puede programar o cancelar otras.
        while (_pending.Any(entry => entry.Due <= end))
        {
            var next = _pending.MinBy(entry => entry.Due);
            _pending.Remove(next);
            _now = next.Due;
            next.Action();
        }

        _now = end;
    }

    /// <summary>Pasa el tiempo sin que se cumpla ninguna espera, como si la app se congelara.</summary>
    public void Freeze(double seconds) => _now += TimeSpan.FromSeconds(seconds);
}
