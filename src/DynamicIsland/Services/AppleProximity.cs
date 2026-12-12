using DynamicIsland.Models;

namespace DynamicIsland.Services;

/// <summary>Advertisement that AirPods broadcast over Bluetooth LE to show their battery on a nearby iPhone.</summary>
/// <param name="Model">Product id: the same one Windows writes in the nodes of the device.</param>
public sealed record AppleProximity(ushort Model, AirPodsBattery Battery)
{
    public const ushort CompanyId = 0x004C;

    /// <summary>Message type and length: lets Windows discard the other Apple advertisements.</summary>
    public static readonly byte[] Prefix = [0x07, 0x19];

    // Apple doesn't publish the format: these positions are the ones found out by projects like OpenPods.
    private const int PairedIndex = 2;
    private const int ModelIndex = 3;
    private const int StatusIndex = 5;
    private const int PodsIndex = 6;
    private const int CaseIndex = 7;
    private const int LidIndex = 8;

    private const byte LeftIsFirst = 0x20;
    private const byte LidIsClosed = 0x08;
    private const int MaxLevel = 10;

    /// <param name="data">The manufacturer data, without the company id.</param>
    /// <returns>null if it isn't a battery advertisement.</returns>
    public static AppleProximity? Parse(ReadOnlySpan<byte> data)
    {
        // In pairing mode the advertisement has another format.
        if (data.Length <= LidIndex || !data.StartsWith(Prefix) || data[PairedIndex] != 1)
            return null;

        int charging = data[CaseIndex] >> 4;
        BatteryPart? first = ReadPart(data[PodsIndex] & 0x0F, (charging & 0b001) != 0);
        BatteryPart? second = ReadPart(data[PodsIndex] >> 4, (charging & 0b010) != 0);
        BatteryPart? box = ReadPart(data[CaseIndex] & 0x0F, (charging & 0b100) != 0);

        // The earbud that is broadcasting goes first, and it can be either of them.
        bool isLeftFirst = (data[StatusIndex] & LeftIsFirst) != 0;

        return new AppleProximity(
            (ushort)(data[ModelIndex] | data[ModelIndex + 1] << 8),
            new AirPodsBattery(
                Left: isLeftFirst ? first : second,
                Right: isLeftFirst ? second : first,
                Case: box,
                IsCaseOpen: box is null ? null : (data[LidIndex] & LidIsClosed) == 0));
    }

    /// <summary>From 0 to 10. Any other value means that part is out of sight.</summary>
    private static BatteryPart? ReadPart(int level, bool isCharging) =>
        level <= MaxLevel ? new BatteryPart(level * 10, isCharging) : null;
}

/// <summary>
/// Chooses which advertisements belong to our own AirPods: those with the strongest signal. The address is no use
/// to recognize them, because it is random and changes every so often.
/// </summary>
public sealed class AppleProximityTracker
{
    // Advantage another sender needs to replace the current one: the signal swings quite a bit.
    private const double SwitchMargin = 8;
    private const double Smoothing = 0.3;

    // Longer than the wait between two samples of the same sender.
    private static readonly TimeSpan Expiration = TimeSpan.FromSeconds(30);

    private readonly Dictionary<ulong, (double Signal, TimeSpan LastSeen)> _senders = [];
    private ulong? _own;

    /// <param name="address">Address of the sender.</param>
    /// <param name="signal">Strength, in dBm: closer to 0 is stronger.</param>
    /// <param name="now">Time since any origin.</param>
    /// <returns>true if the advertisement belongs to our own AirPods.</returns>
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
