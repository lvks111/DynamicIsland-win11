using System.Globalization;
using System.Text.RegularExpressions;
using Windows.Devices.Bluetooth;

namespace DynamicIsland.Services;

/// <summary>Rules to recognize a Bluetooth audio device and its nodes.</summary>
public static partial class BluetoothAudio
{
    // Bluetooth LE appearance categories: "Audio Sink" and "Wearable Audio Device".
    private const ushort AudioSinkCategory = 0x21;
    private const ushort WearableAudioCategory = 0x25;

    private const string FindMySuffix = " - Find My";

    /// <summary>Headphones, hands-free devices and speakers; not TVs, cameras or consoles.</summary>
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

    /// <summary>"aa:bb:cc:dd:ee:ff" to "AABBCCDDEEFF".</summary>
    public static string NormalizeAddress(string address) => address.Replace(":", "").ToUpperInvariant();

    /// <summary>The address inside the id of a BTHENUM node; null if it has none.</summary>
    public static string? GetAddress(string deviceInstanceId) =>
        AddressPattern().Match(deviceInstanceId) is { Success: true } match ? match.Groups[1].Value.ToUpperInvariant() : null;

    /// <summary>Product id inside the id of a BTHENUM node; null if the device isn't from Apple.</summary>
    public static ushort? GetAppleModel(string deviceInstanceId) =>
        AppleModelPattern().Match(deviceInstanceId) is { Success: true } match
            ? ushort.Parse(match.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture)
            : null;

    /// <summary>AirPods add " - Find My" to the end of their name.</summary>
    public static string CleanName(string name) =>
        (name.EndsWith(FindMySuffix, StringComparison.Ordinal) ? name[..^FindMySuffix.Length] : name).Trim();

    // 0001 means that the manufacturer, 004C, is a Bluetooth id and not a USB one.
    [GeneratedRegex("_VID&0001004C_PID&([0-9A-F]{4})", RegexOptions.IgnoreCase)]
    private static partial Regex AppleModelPattern();

    // The end of "…&0&AABBCCDDEEFF_C00000000" or of "…&0&BluetoothDevice_AABBCCDDEEFF".
    [GeneratedRegex("[&_]([0-9A-F]{12})(?:_C[0-9A-F]+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex AddressPattern();
}
