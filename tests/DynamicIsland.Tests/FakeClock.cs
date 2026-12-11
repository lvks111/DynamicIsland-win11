namespace DynamicIsland.Tests;

/// <summary>Reloj manual, para probar esperas sin esperar.</summary>
internal sealed class FakeClock
{
    private readonly List<(TimeSpan Due, Action Action)> _pending = [];
    private TimeSpan _now;

    public Action Schedule(TimeSpan delay, Action action)
    {
        var entry = (_now + delay, action);
        _pending.Add(entry);
        return () => _pending.Remove(entry);
    }

    public void Advance(double seconds)
    {
        _now += TimeSpan.FromSeconds(seconds);

        foreach (var entry in _pending.Where(entry => entry.Due <= _now).ToArray())
        {
            _pending.Remove(entry);
            entry.Action();
        }
    }
}
