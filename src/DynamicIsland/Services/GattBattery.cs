using System.Diagnostics;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Security.Cryptography;
using Windows.Storage.Streams;

namespace DynamicIsland.Services;

/// <summary>Reads the battery of a device connected over Bluetooth LE, until disposed.</summary>
internal sealed class GattBattery : IDisposable
{
    private const int MaxAttempts = 3;

    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(5);

    private readonly CancellationTokenSource _stop = new();
    private readonly Action<int> _report;

    /// <param name="open">How to open the device; it may give null if it has no Bluetooth LE.</param>
    /// <param name="report">Receives each level. It can be called from any thread.</param>
    public GattBattery(Func<Task<BluetoothLEDevice?>> open, Action<int> report)
    {
        _report = report;
        _ = RunAsync(open);
    }

    public void Dispose() => _stop.Cancel();

    private async Task RunAsync(Func<Task<BluetoothLEDevice?>> open)
    {
        GattCharacteristic? characteristic = null;

        try
        {
            using BluetoothLEDevice? device = await open();

            if (device is null)
                return;

            // Just connected, the device may not answer yet.
            for (int attempt = 1; characteristic is null; attempt++)
            {
                characteristic = await FindAsync(device);

                if (characteristic is null && attempt == MaxAttempts)
                    return;

                if (characteristic is null)
                    await Task.Delay(RetryDelay, _stop.Token);
            }

            bool isNotified = await TrySubscribeAsync(characteristic);

            while (true)
            {
                if (await ReadAsync(characteristic) is { } level)
                    Report(level);

                // With notifications the first reading is enough; the rest arrives on its own.
                await Task.Delay(isNotified ? Timeout.InfiniteTimeSpan : PollInterval, _stop.Token);
            }
        }
        catch (OperationCanceledException)
        {
            // It disconnected.
        }
        catch (Exception ex)
        {
            // Windows reports in many different ways that a device doesn't answer.
            Debug.WriteLine($"No battery over Bluetooth LE: {ex.Message}");
        }
        finally
        {
            if (characteristic is not null)
            {
                characteristic.ValueChanged -= OnValueChanged;
                characteristic.Service.Dispose();
            }
        }
    }

    private static async Task<GattCharacteristic?> FindAsync(BluetoothLEDevice device)
    {
        GattDeviceServicesResult services = await device.GetGattServicesForUuidAsync(GattServiceUuids.Battery);

        if (services.Status != GattCommunicationStatus.Success || services.Services.Count == 0)
            return null;

        GattCharacteristicsResult found =
            await services.Services[0].GetCharacteristicsForUuidAsync(GattCharacteristicUuids.BatteryLevel);

        if (found.Status == GattCommunicationStatus.Success && found.Characteristics.Count > 0)
            return found.Characteristics[0];

        services.Services[0].Dispose();
        return null;
    }

    private async Task<bool> TrySubscribeAsync(GattCharacteristic characteristic)
    {
        if (!characteristic.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Notify))
            return false;

        try
        {
            characteristic.ValueChanged += OnValueChanged;
            return await characteristic.WriteClientCharacteristicConfigurationDescriptorAsync(
                GattClientCharacteristicConfigurationDescriptorValue.Notify) == GattCommunicationStatus.Success;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"It didn't accept notifying battery changes: {ex.Message}");
            return false;
        }
    }

    private static async Task<int?> ReadAsync(GattCharacteristic characteristic)
    {
        // Uncached: otherwise Windows may return what it read last time.
        GattReadResult result = await characteristic.ReadValueAsync(BluetoothCacheMode.Uncached);
        return result.Status == GattCommunicationStatus.Success ? Parse(result.Value) : null;
    }

    private void OnValueChanged(GattCharacteristic sender, GattValueChangedEventArgs args)
    {
        if (Parse(args.CharacteristicValue) is { } level)
            Report(level);
    }

    private void Report(int level)
    {
        if (!_stop.IsCancellationRequested)
            _report(level);
    }

    private static int? Parse(IBuffer value)
    {
        CryptographicBuffer.CopyToByteArray(value, out byte[] bytes);
        return bytes is [<= 100, ..] ? bytes[0] : null;
    }
}
