namespace DynamicIsland.Models;

/// <summary>De dónde salió el nivel de batería.</summary>
public enum BatterySource
{
    None,

    /// <summary>Bluetooth clásico: Windows lo recibe por el perfil de manos libres.</summary>
    HandsFree,

    /// <summary>Bluetooth LE: servicio GATT de batería.</summary>
    Gatt,

    /// <summary>AirPods: los anuncios que emiten para el iPhone.</summary>
    Apple,
}

/// <param name="Level">De 0 a 100.</param>
public sealed record BatteryPart(int Level, bool IsCharging);

/// <summary>Batería de cada parte; null en las que no están a la vista.</summary>
public sealed record AirPodsBattery(BatteryPart? Left, BatteryPart? Right, BatteryPart? Case, bool? IsCaseOpen)
{
    /// <summary>El auricular más bajo: es el que se apaga primero.</summary>
    public int? Lowest => Left is null || Right is null ? (Left ?? Right)?.Level : Math.Min(Left.Level, Right.Level);
}

/// <summary>Un dispositivo Bluetooth de audio.</summary>
/// <param name="Id">Dirección Bluetooth, sin separadores.</param>
/// <param name="Battery">De 0 a 100; null si no la informa.</param>
/// <param name="Parts">Solo en los AirPods: de dónde sale Battery.</param>
public sealed record Headphones(
    string Id,
    string Name,
    int? Battery = null,
    BatterySource Source = BatterySource.None,
    AirPodsBattery? Parts = null);

public enum HeadphonesChange
{
    /// <summary>Ya estaba conectado al abrir la app: no se avisa.</summary>
    AlreadyConnected,
    Connected,
    Disconnected,
    Battery,
}
