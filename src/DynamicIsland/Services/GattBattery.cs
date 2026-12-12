using System.Diagnostics;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Security.Cryptography;
using Windows.Storage.Streams;

namespace DynamicIsland.Services;

/// <summary>Lee la batería de un dispositivo conectado por Bluetooth LE, hasta que se libere.</summary>
internal sealed class GattBattery : IDisposable
{
    private const int MaxAttempts = 3;

    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(5);

    private readonly CancellationTokenSource _stop = new();
    private readonly Action<int> _report;

    /// <param name="open">Cómo abrir el dispositivo; puede dar null si no tiene Bluetooth LE.</param>
    /// <param name="report">Recibe cada nivel. Puede llamarse desde cualquier hilo.</param>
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

            // Recién conectado, el dispositivo puede no responder todavía.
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

                // Con notificaciones basta la primera lectura; el resto llega solo.
                await Task.Delay(isNotified ? Timeout.InfiniteTimeSpan : PollInterval, _stop.Token);
            }
        }
        catch (OperationCanceledException)
        {
            // Se desconectó.
        }
        catch (Exception ex)
        {
            // Windows informa de muchas formas distintas que un dispositivo no responde.
            Debug.WriteLine($"Sin batería por Bluetooth LE: {ex.Message}");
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
            Debug.WriteLine($"No aceptó avisar los cambios de batería: {ex.Message}");
            return false;
        }
    }

    private static async Task<int?> ReadAsync(GattCharacteristic characteristic)
    {
        // Uncached: si no, Windows puede devolver lo que leyó la última vez.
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
