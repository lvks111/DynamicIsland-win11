using System.Globalization;
using System.Text.RegularExpressions;
using Windows.Devices.Bluetooth;

namespace DynamicIsland.Services;

/// <summary>Reglas para reconocer un dispositivo Bluetooth de audio y sus nodos.</summary>
public static partial class BluetoothAudio
{
    // Categorías de apariencia de Bluetooth LE: "Audio Sink" y "Wearable Audio Device".
    private const ushort AudioSinkCategory = 0x21;
    private const ushort WearableAudioCategory = 0x25;

    private const string FindMySuffix = " - Find My";

    /// <summary>Audífonos, manos libres y parlantes; no televisores, cámaras ni consolas.</summary>
    public static bool IsAudio(BluetoothMajorClass major, BluetoothMinorClass minor) =>
        major == BluetoothMajorClass.AudioVideo
        && minor is BluetoothMinorClass.Uncategorized
            or BluetoothMinorClass.AudioVideoWearableHeadset
            or BluetoothMinorClass.AudioVideoHandsFree
            or BluetoothMinorClass.AudioVideoLoudspeaker
            or BluetoothMinorClass.AudioVideoHeadphones
            or BluetoothMinorClass.AudioVideoPortableAudio
            or BluetoothMinorClass.AudioVideoCarAudio
            or BluetoothMinorClass.AudioVideoHifiAudioDevice;

    public static bool IsAudioAppearance(ushort category) => category is AudioSinkCategory or WearableAudioCategory;

    /// <summary>"aa:bb:cc:dd:ee:ff" a "AABBCCDDEEFF".</summary>
    public static string NormalizeAddress(string address) => address.Replace(":", "").ToUpperInvariant();

    /// <summary>La dirección dentro del id de un nodo BTHENUM; null si no la tiene.</summary>
    public static string? GetAddress(string deviceInstanceId) =>
        AddressPattern().Match(deviceInstanceId) is { Success: true } match ? match.Groups[1].Value.ToUpperInvariant() : null;

    /// <summary>Id de producto dentro del id de un nodo BTHENUM; null si el dispositivo no es de Apple.</summary>
    public static ushort? GetAppleModel(string deviceInstanceId) =>
        AppleModelPattern().Match(deviceInstanceId) is { Success: true } match
            ? ushort.Parse(match.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture)
            : null;

    /// <summary>Los AirPods agregan " - Find My" al final de su nombre.</summary>
    public static string CleanName(string name) =>
        (name.EndsWith(FindMySuffix, StringComparison.Ordinal) ? name[..^FindMySuffix.Length] : name).Trim();

    // 0001 indica que el fabricante, 004C, es un id de Bluetooth y no de USB.
    [GeneratedRegex("_VID&0001004C_PID&([0-9A-F]{4})", RegexOptions.IgnoreCase)]
    private static partial Regex AppleModelPattern();

    // El final de "…&0&AABBCCDDEEFF_C00000000" o de "…&0&BluetoothDevice_AABBCCDDEEFF".
    [GeneratedRegex("[&_]([0-9A-F]{12})(?:_C[0-9A-F]+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex AddressPattern();
}
