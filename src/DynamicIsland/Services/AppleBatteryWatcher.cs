using System.Diagnostics;
using System.Runtime.InteropServices.WindowsRuntime;
using DynamicIsland.Models;
using Windows.Devices.Bluetooth.Advertisement;

namespace DynamicIsland.Services;

/// <summary>
/// Listens to the battery that some AirPods announce, until disposed. It only exists while they are connected:
/// listening to advertisements keeps the Bluetooth radio awake.
/// </summary>
internal sealed class AppleBatteryWatcher : IDisposable
{
    // AirPods in use are close by; anything weaker than this belongs to someone else.
    private const short MinSignal = -80;
    private const short LostSignal = -90;

    // When connecting, and when going in or out of the case, the data changes fast: when they are put away, there are
    // about 5 s to read the level of the case before they disconnect. The rest of the time an occasional sample is enough.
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

    /// <param name="model">Only the advertisements of this model count.</param>
    /// <param name="airPodsCase">What is known about the case, which is kept between connections.</param>
    /// <param name="report">Receives each change, from any thread.</param>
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

    /// <summary>Starts listening, or changes how often. The interval is fixed on start: a new one has to be created.</summary>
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

                // Passive: it only listens, without asking nearby devices for anything.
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
                // Without Bluetooth LE, or just turned off: they are left without a percentage.
                Debug.WriteLine($"Can't listen to AirPods advertisements: {ex.Message}");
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
            Debug.WriteLine($"AirPods advertisement that couldn't be read: {ex.Message}");
        }
    }

    private void Update(AirPodsBattery battery, ulong address, double signal)
    {
        bool hasMoved;

        lock (_lock)
        {
            // A signal of 0 or -127 means it is no longer heard.
            if (signal is >= 0 or <= -127 || !_tracker.IsOwn(address, signal, _clock.Elapsed))
                return;

            battery = battery with { Case = _case.Update(battery.Case) };

            if (battery == _last)
                return;

            hasMoved = _last is not null && (IsInCase(_last.Left) != IsInCase(battery.Left) || IsInCase(_last.Right) != IsInCase(battery.Right));
            _last = battery;
        }

        // Outside this event: changing the pace stops the one that is delivering it.
        if (hasMoved)
            Task.Run(ListenFast);

        _report(battery);
    }

    private static bool IsInCase(BatteryPart? pod) => pod is { IsCharging: true };
}
