using DynamicIsland.Models;

namespace DynamicIsland.Services;

/// <summary>
/// Last known level of the case. AirPods only announce it with an earbud inside,
/// so by the time they connect they no longer report it.
/// </summary>
public sealed class AirPodsCaseMemory(TimeProvider time)
{
    /// <summary>After this, the case may have been charged and the value is no longer useful.</summary>
    public static readonly TimeSpan Duration = TimeSpan.FromHours(1);

    private BatteryPart? _last;
    private DateTimeOffset _seenAt;

    /// <param name="announced">What the advertisement says; null if it doesn't mention the case.</param>
    /// <returns>What was announced or, failing that, the last known level, as long as it is recent.</returns>
    public BatteryPart? Update(BatteryPart? announced)
    {
        if (announced is not null)
        {
            _last = announced;
            _seenAt = time.GetUtcNow();
            return announced;
        }

        // Whether it is still charging is unknown.
        return time.GetUtcNow() - _seenAt <= Duration && _last is not null ? _last with { IsCharging = false } : null;
    }
}
