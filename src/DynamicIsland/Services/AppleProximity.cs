using DynamicIsland.Models;

namespace DynamicIsland.Services;

/// <summary>Anuncio que los AirPods emiten por Bluetooth LE para mostrar su batería en un iPhone cercano.</summary>
/// <param name="Model">Id de producto: el mismo que Windows anota en los nodos del dispositivo.</param>
public sealed record AppleProximity(ushort Model, AirPodsBattery Battery)
{
    public const ushort CompanyId = 0x004C;

    /// <summary>Tipo de mensaje y largo: sirve para que Windows descarte los demás anuncios de Apple.</summary>
    public static readonly byte[] Prefix = [0x07, 0x19];

    // Apple no publica el formato: estas posiciones son las que averiguaron proyectos como OpenPods.
    private const int PairedIndex = 2;
    private const int ModelIndex = 3;
    private const int StatusIndex = 5;
    private const int PodsIndex = 6;
    private const int CaseIndex = 7;
    private const int LidIndex = 8;

    private const byte LeftIsFirst = 0x20;
    private const byte LidIsClosed = 0x08;
    private const int MaxLevel = 10;

    /// <param name="data">Los datos de fabricante, sin el id de la empresa.</param>
    /// <returns>null si no es un anuncio de batería.</returns>
    public static AppleProximity? Parse(ReadOnlySpan<byte> data)
    {
        // En modo de emparejamiento el anuncio tiene otro formato.
        if (data.Length <= LidIndex || !data.StartsWith(Prefix) || data[PairedIndex] != 1)
            return null;

        int charging = data[CaseIndex] >> 4;
        BatteryPart? first = ReadPart(data[PodsIndex] & 0x0F, (charging & 0b001) != 0);
        BatteryPart? second = ReadPart(data[PodsIndex] >> 4, (charging & 0b010) != 0);
        BatteryPart? box = ReadPart(data[CaseIndex] & 0x0F, (charging & 0b100) != 0);

        // Primero va el auricular que está emitiendo, que puede ser cualquiera de los dos.
        bool isLeftFirst = (data[StatusIndex] & LeftIsFirst) != 0;

        return new AppleProximity(
            (ushort)(data[ModelIndex] | data[ModelIndex + 1] << 8),
            new AirPodsBattery(
                Left: isLeftFirst ? first : second,
                Right: isLeftFirst ? second : first,
                Case: box,
                IsCaseOpen: box is null ? null : (data[LidIndex] & LidIsClosed) == 0));
    }

    /// <summary>De 0 a 10. Cualquier otro valor significa que esa parte no está a la vista.</summary>
    private static BatteryPart? ReadPart(int level, bool isCharging) =>
        level <= MaxLevel ? new BatteryPart(level * 10, isCharging) : null;
}

/// <summary>
/// Elige qué anuncios son de los AirPods propios: los de señal más fuerte. La dirección no sirve para reconocerlos,
/// porque es aleatoria y cambia cada cierto tiempo.
/// </summary>
public sealed class AppleProximityTracker
{
    // Ventaja que necesita otro emisor para reemplazar al actual: la señal oscila bastante.
    private const double SwitchMargin = 8;
    private const double Smoothing = 0.3;

    // Mayor que la espera entre dos muestras del mismo emisor.
    private static readonly TimeSpan Expiration = TimeSpan.FromSeconds(30);

    private readonly Dictionary<ulong, (double Signal, TimeSpan LastSeen)> _senders = [];
    private ulong? _own;

    /// <param name="address">Dirección del emisor.</param>
    /// <param name="signal">Intensidad, en dBm: más cerca de 0 es más fuerte.</param>
    /// <param name="now">Tiempo desde un origen cualquiera.</param>
    /// <returns>true si el anuncio es de los AirPods propios.</returns>
    public bool IsOwn(ulong address, double signal, TimeSpan now)
    {
        foreach (ulong expired in _senders.Where(sender => now - sender.Value.LastSeen > Expiration).Select(sender => sender.Key).ToArray())
            _senders.Remove(expired);

        if (_senders.TryGetValue(address, out (double Signal, TimeSpan LastSeen) known))
            signal = known.Signal + (signal - known.Signal) * Smoothing;

        _senders[address] = (signal, now);

        if (_own is not { } own || !_senders.TryGetValue(own, out (double Signal, TimeSpan LastSeen) current) || signal > current.Signal + SwitchMargin)
            _own = address;

        return _own == address;
    }
}
