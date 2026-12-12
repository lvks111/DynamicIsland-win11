using DynamicIsland.Models;

namespace DynamicIsland.Services;

/// <summary>
/// Último nivel que se supo del estuche. Los AirPods solo lo anuncian con algún auricular adentro,
/// así que al conectarse ya no lo dicen.
/// </summary>
public sealed class AirPodsCaseMemory(TimeProvider time)
{
    /// <summary>Después de esto, el estuche pudo cargarse y el dato ya no sirve.</summary>
    public static readonly TimeSpan Duration = TimeSpan.FromHours(1);

    private BatteryPart? _last;
    private DateTimeOffset _seenAt;

    /// <param name="announced">Lo que dice el anuncio; null si no habla del estuche.</param>
    /// <returns>Lo anunciado o, si no hay, lo último que se supo, siempre que sea reciente.</returns>
    public BatteryPart? Update(BatteryPart? announced)
    {
        if (announced is not null)
        {
            _last = announced;
            _seenAt = time.GetUtcNow();
            return announced;
        }

        // No se sabe si sigue cargándose.
        return time.GetUtcNow() - _seenAt <= Duration && _last is not null ? _last with { IsCharging = false } : null;
    }
}
