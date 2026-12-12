namespace DynamicIsland.Models;

/// <summary>Where the battery level came from.</summary>
public enum BatterySource
{
    None,

    /// <summary>Classic Bluetooth: Windows gets it through the hands-free profile.</summary>
    HandsFree,

    /// <summary>Bluetooth LE: GATT battery service.</summary>
    Gatt,

    /// <summary>AirPods: the advertisements they broadcast for the iPhone.</summary>
    Apple,
}

/// <param name="Level">From 0 to 100.</param>
public sealed record BatteryPart(int Level, bool IsCharging);

/// <summary>Battery of each part; null for those out of sight.</summary>
public sealed record AirPodsBattery(BatteryPart? Left, BatteryPart? Right, BatteryPart? Case, bool? IsCaseOpen)
{
    /// <summary>The lowest earbud: it is the one that will die first.</summary>
    public int? Lowest => Left is null || Right is null ? (Left ?? Right)?.Level : Math.Min(Left.Level, Right.Level);
}

/// <summary>A Bluetooth audio device.</summary>
/// <param name="Id">Bluetooth address, without separators.</param>
/// <param name="Battery">From 0 to 100; null if it isn't reported.</param>
/// <param name="Parts">Only for AirPods: where Battery comes from.</param>
public sealed record Headphones(
    string Id,
    string Name,
    int? Battery = null,
    BatterySource Source = BatterySource.None,
    AirPodsBattery? Parts = null);

public enum HeadphonesChange
{
    /// <summary>It was already connected when the app opened: no notice.</summary>
    AlreadyConnected,
    Connected,
    Disconnected,
    Battery,
}
