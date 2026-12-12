using System.Diagnostics;
using System.Runtime.InteropServices.WindowsRuntime;
using DynamicIsland.Models;
using Windows.Devices.Bluetooth.Advertisement;

namespace DynamicIsland.Services;

/// <summary>
/// Escucha la batería que anuncian unos AirPods, hasta que se libere. Solo existe mientras están conectados:
/// escuchar anuncios mantiene despierta la radio Bluetooth.
/// </summary>
internal sealed class AppleBatteryWatcher : IDisposable
{
    // Los AirPods en uso están al lado; más débil que esto es de otra persona.
    private const short MinSignal = -80;
    private const short LostSignal = -90;

    // Al conectar, y al entrar o salir del estuche, los datos cambian rápido: al guardarlos, quedan unos 5 s para
    // leer el nivel del estuche antes de que se desconecten. El resto del tiempo basta una muestra cada tanto.
    private static readonly TimeSpan FastSampling = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan SlowSampling = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan FastPeriod = TimeSpan.FromSeconds(15);

    private readonly ushort _model;
    private readonly AirPodsCaseMemory _case;
    private readonly Action<AirPodsBattery> _report;
    private readonly AppleProximityTracker _tracker = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly object _lock = new();
    private readonly Timer _slowDown;
    private BluetoothLEAdvertisementWatcher? _watcher;
    private AirPodsBattery? _last;
    private bool _isFast;
    private bool _isDisposed;

    /// <param name="model">Solo cuentan los anuncios de este modelo.</param>
    /// <param name="airPodsCase">Lo que se sabe del estuche, que se conserva entre conexiones.</param>
    /// <param name="report">Recibe cada cambio, desde un hilo cualquiera.</param>
    public AppleBatteryWatcher(ushort model, AirPodsCaseMemory airPodsCase, Action<AirPodsBattery> report)
    {
        _model = model;
        _case = airPodsCase;
        _report = report;

        _slowDown = new Timer(_ => Listen(SlowSampling));
        ListenFast();
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _isDisposed = true;
            _slowDown.Dispose();
            StopListening();
        }
    }

    private void ListenFast()
    {
        lock (_lock)
        {
            if (_isDisposed)
                return;

            if (!_isFast)
                Listen(FastSampling);

            _slowDown.Change(FastPeriod, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>Empieza a escuchar, o cambia cada cuánto. El intervalo queda fijo al iniciar: hay que crear otro.</summary>
    private void Listen(TimeSpan sampling)
    {
        lock (_lock)
        {
            if (_isDisposed)
                return;

            try
            {
                StopListening();
                _isFast = sampling == FastSampling;

                // Pasivo: solo escucha, sin pedirle nada a los dispositivos cercanos.
                _watcher = new BluetoothLEAdvertisementWatcher { ScanningMode = BluetoothLEScanningMode.Passive };
                _watcher.AdvertisementFilter.Advertisement.ManufacturerData.Add(
                    new BluetoothLEManufacturerData(AppleProximity.CompanyId, AppleProximity.Prefix.AsBuffer()));
                _watcher.SignalStrengthFilter.InRangeThresholdInDBm = MinSignal;
                _watcher.SignalStrengthFilter.OutOfRangeThresholdInDBm = LostSignal;
                _watcher.SignalStrengthFilter.OutOfRangeTimeout = sampling * 2;
                _watcher.SignalStrengthFilter.SamplingInterval = sampling;
                _watcher.Received += OnReceived;
                _watcher.Start();
            }
            catch (Exception ex)
            {
                // Sin Bluetooth LE, o recién apagado: quedan sin porcentaje.
                Debug.WriteLine($"No se pueden escuchar los anuncios de AirPods: {ex.Message}");
            }
        }
    }

    private void StopListening()
    {
        if (_watcher is null)
            return;

        _watcher.Received -= OnReceived;

        if (_watcher.Status == BluetoothLEAdvertisementWatcherStatus.Started)
            _watcher.Stop();

        _watcher = null;
    }

    private void OnReceived(BluetoothLEAdvertisementWatcher sender, BluetoothLEAdvertisementReceivedEventArgs args)
    {
        try
        {
            foreach (BluetoothLEManufacturerData data in args.Advertisement.GetManufacturerDataByCompanyId(AppleProximity.CompanyId))
            {
                if (AppleProximity.Parse(data.Data.ToArray()) is { } proximity && proximity.Model == _model)
                    Update(proximity.Battery, args.BluetoothAddress, args.RawSignalStrengthInDBm);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Anuncio de AirPods que no se pudo leer: {ex.Message}");
        }
    }

    private void Update(AirPodsBattery battery, ulong address, double signal)
    {
        bool hasMoved;

        lock (_lock)
        {
            // La señal 0 o de -127 es el aviso de que dejó de oírse.
            if (signal is >= 0 or <= -127 || !_tracker.IsOwn(address, signal, _clock.Elapsed))
                return;

            battery = battery with { Case = _case.Update(battery.Case) };

            if (battery == _last)
                return;

            hasMoved = _last is not null && (IsInCase(_last.Left) != IsInCase(battery.Left) || IsInCase(_last.Right) != IsInCase(battery.Right));
            _last = battery;
        }

        // Fuera de este evento: cambiar el ritmo detiene al que lo está entregando.
        if (hasMoved)
            Task.Run(ListenFast);

        _report(battery);
    }

    private static bool IsInCase(BatteryPart? pod) => pod is { IsCharging: true };
}
