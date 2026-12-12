using System.Diagnostics;
using System.Globalization;
using System.Windows.Threading;
using DynamicIsland.Models;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace DynamicIsland.Services;

/// <summary>
/// Watches the paired Bluetooth audio devices and their battery. Everything arrives through Windows events,
/// so it uses no CPU at rest. The state is only touched on the UI thread.
/// </summary>
public sealed class BluetoothBatteryService : IHeadphonesSource, IDisposable
{
    private const string IsConnectedProperty = "System.Devices.Aep.IsConnected";
    private const string IsPairedProperty = "System.Devices.Aep.IsPaired";
    private const string AddressProperty = "System.Devices.Aep.DeviceAddress";
    private const string InstanceIdProperty = "System.Devices.DeviceInstanceId";

    // Battery that Windows gets through hands-free and writes in the node of the device.
    private const string BatteryProperty = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
    private const string BluetoothNodes = InstanceIdProperty + ":~<\"BTHENUM\"";

    private readonly Dispatcher _dispatcher;
    private readonly List<DeviceWatcher> _watchers = [];
    private readonly Dictionary<string, Endpoint> _endpoints = [];

    // Node -> address and last level.
    private readonly Dictionary<string, (string Address, int? Level)> _nodes = [];

    // By address: the Apple ones, and who reads the battery of those connected.
    private readonly Dictionary<string, ushort> _appleModels = [];
    private readonly Dictionary<string, AppleBatteryWatcher> _apple = [];
    private readonly Dictionary<string, GattBattery> _gatt = [];

    private readonly Dictionary<string, AirPodsCaseMemory> _cases = [];
    private readonly List<Headphones> _connected = [];

    // Changes on every start and stop: this is how whatever arrives from previous watchers is discarded.
    private int _run;

    public BluetoothBatteryService(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public IReadOnlyList<Headphones> Connected => _connected;

    public event Action<HeadphonesChange, Headphones>? Changed;

    public void Start()
    {
        try
        {
            // The nodes first: that way the battery is usually ready when the device appears.
            Watch(
                BluetoothNodes,
                [BatteryProperty, InstanceIdProperty],
                DeviceInformationKind.Device,
                (node, _) => AddNode(node),
                OnNodeUpdated,
                id => _nodes.Remove(id));

            WatchEndpoints(BluetoothDevice.GetDeviceSelectorFromPairingState(true), isLowEnergy: false);
            WatchEndpoints(BluetoothLEDevice.GetDeviceSelectorFromPairingState(true), isLowEnergy: true);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Can't watch Bluetooth: {ex.Message}");
        }
    }

    /// <summary>Stops watching and forgets the devices, without reporting that they disconnected. It can be started again.</summary>
    public void Stop()
    {
        _run++;

        foreach (DeviceWatcher watcher in _watchers)
        {
            if (watcher.Status is DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted)
                watcher.Stop();
        }

        foreach (IDisposable reader in _gatt.Values.Concat<IDisposable>(_apple.Values))
            reader.Dispose();

        _watchers.Clear();
        _gatt.Clear();
        _apple.Clear();
        _endpoints.Clear();
        _nodes.Clear();
        _connected.Clear();
    }

    public void Dispose() => Stop();

    private void WatchEndpoints(string selector, bool isLowEnergy) => Watch(
        selector,
        [IsConnectedProperty, IsPairedProperty, AddressProperty],
        DeviceInformationKind.AssociationEndpoint,
        (device, isInitial) => _ = AddEndpointAsync(device, isLowEnergy, isInitial),
        OnEndpointUpdated,
        OnEndpointRemoved);

    private void Watch(
        string selector,
        string[] properties,
        DeviceInformationKind kind,
        Action<DeviceInformation, bool> added,
        Action<DeviceInformationUpdate> updated,
        Action<string> removed)
    {
        DeviceWatcher watcher = DeviceInformation.CreateWatcher(selector, properties, kind);

        // Until the enumeration ends, whatever appears was there before the app opened.
        bool isInitial = true;
        int run = _run;
        watcher.Added += (_, device) => Post(run, () => added(device, isInitial));
        watcher.Updated += (_, update) => Post(run, () => updated(update));
        watcher.Removed += (_, update) => Post(run, () => removed(update.Id));
        watcher.EnumerationCompleted += (_, _) => Post(run, () => isInitial = false);

        _watchers.Add(watcher);
        watcher.Start();
    }

    /// <summary>Moves to the UI thread. One odd device must not affect the rest.</summary>
    private void Post(int run, Action action) => _dispatcher.BeginInvoke(() =>
    {
        if (run != _run)
            return;

        try
        {
            action();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error with a Bluetooth device: {ex.Message}");
        }
    });

    private async Task AddEndpointAsync(DeviceInformation device, bool isLowEnergy, bool isInitial)
    {
        if (device.Properties.GetValueOrDefault(AddressProperty) is not string address)
            return;

        var endpoint = new Endpoint(device.Id, BluetoothAudio.NormalizeAddress(address), BluetoothAudio.CleanName(device.Name), isLowEnergy)
        {
            IsConnected = IsTrue(device.Properties, IsConnectedProperty),
            IsPaired = IsTrue(device.Properties, IsPairedProperty),
            WasAlreadyConnected = isInitial,
        };

        int run = _run;

        // Added before asking what it is, so as not to miss the changes that arrive in the meantime.
        _endpoints[device.Id] = endpoint;

        try
        {
            endpoint.IsAudio = await IsAudioAsync(endpoint);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Couldn't find out what {device.Name} is: {ex.Message}");
        }

        Post(run, () => Refresh(endpoint.Address));
    }

    private static async Task<bool> IsAudioAsync(Endpoint endpoint)
    {
        if (endpoint.IsLowEnergy)
        {
            using BluetoothLEDevice? lowEnergy = await BluetoothLEDevice.FromIdAsync(endpoint.Id);
            return lowEnergy is not null && BluetoothAudio.IsAudioAppearance(lowEnergy.Appearance.Category);
        }

        using BluetoothDevice? classic = await BluetoothDevice.FromIdAsync(endpoint.Id);
        return classic is not null && BluetoothAudio.IsAudio(classic.ClassOfDevice.MajorClass, classic.ClassOfDevice.MinorClass);
    }

    private void OnEndpointUpdated(DeviceInformationUpdate update)
    {
        if (!_endpoints.TryGetValue(update.Id, out Endpoint? endpoint))
            return;

        // Only the properties that changed are included.
        if (update.Properties.ContainsKey(IsConnectedProperty))
            endpoint.IsConnected = IsTrue(update.Properties, IsConnectedProperty);

        if (update.Properties.ContainsKey(IsPairedProperty))
            endpoint.IsPaired = IsTrue(update.Properties, IsPairedProperty);

        Refresh(endpoint.Address);
    }

    private void OnEndpointRemoved(string id)
    {
        if (_endpoints.Remove(id, out Endpoint? endpoint))
            Refresh(endpoint.Address);
    }

    /// <summary>Compares the state of a device with the last thing reported.</summary>
    private void Refresh(string address)
    {
        // The same device can appear twice: if it has classic Bluetooth, that is where the audio goes.
        Endpoint? endpoint = _endpoints.Values
            .Where(candidate => candidate.Address == address && candidate is { IsAudio: true, IsPaired: true })
            .MinBy(candidate => candidate.IsLowEnergy);

        bool isConnected = endpoint is { IsConnected: true };
        int index = _connected.FindIndex(device => device.Id == address);

        // The next connection will be news.
        if (endpoint is { IsConnected: false })
            endpoint.WasAlreadyConnected = false;

        if (isConnected && index < 0)
            Connect(endpoint!);
        else if (!isConnected && index >= 0)
            Disconnect(index);
    }

    private void Connect(Endpoint endpoint)
    {
        string address = endpoint.Address;
        int run = _run;
        int? level = _nodes.Values.FirstOrDefault(node => node.Address == address && node.Level is not null).Level;
        var device = new Headphones(address, endpoint.Name, level, level is null ? BatterySource.None : BatterySource.HandsFree);

        _connected.Add(device);

        // Apple devices don't report their battery through the standard ways.
        if (_appleModels.ContainsKey(address))
            WatchApple(address);
        else
            _gatt[address] = new GattBattery(
                () => OpenLowEnergyAsync(endpoint),
                reading => Post(run, () => SetBattery(address, reading, BatterySource.Gatt)));

        Changed?.Invoke(endpoint.WasAlreadyConnected ? HeadphonesChange.AlreadyConnected : HeadphonesChange.Connected, device);

        // In case the level changed without Windows reporting it.
        _ = ReloadNodesAsync();
    }

    private void Disconnect(int index)
    {
        Headphones device = _connected[index];
        _connected.RemoveAt(index);

        if (_gatt.Remove(device.Id, out GattBattery? gatt))
            gatt.Dispose();

        if (_apple.Remove(device.Id, out AppleBatteryWatcher? apple))
            apple.Dispose();

        Changed?.Invoke(HeadphonesChange.Disconnected, device);
    }

    private void WatchApple(string address)
    {
        if (_apple.ContainsKey(address))
            return;

        if (!_cases.TryGetValue(address, out AirPodsCaseMemory? airPodsCase))
            _cases[address] = airPodsCase = new AirPodsCaseMemory(TimeProvider.System);

        int run = _run;

        _apple[address] = new AppleBatteryWatcher(
            _appleModels[address],
            airPodsCase,
            battery => Post(run, () => SetAppleBattery(address, battery)));
    }

    private static async Task<BluetoothLEDevice?> OpenLowEnergyAsync(Endpoint endpoint) => endpoint.IsLowEnergy
        ? await BluetoothLEDevice.FromIdAsync(endpoint.Id)
        : await BluetoothLEDevice.FromBluetoothAddressAsync(
            ulong.Parse(endpoint.Address, NumberStyles.HexNumber, CultureInfo.InvariantCulture));

    private void AddNode(DeviceInformation node)
    {
        if (node.Properties.GetValueOrDefault(InstanceIdProperty) is string instanceId
            && BluetoothAudio.GetAddress(instanceId) is { } address)
        {
            SetNode(node.Id, address, node.Properties);

            if (BluetoothAudio.GetAppleModel(instanceId) is { } model)
                _appleModels[address] = model;

            // When they are paired, their nodes appear after the connection.
            if (_appleModels.ContainsKey(address) && _connected.Exists(device => device.Id == address))
                WatchApple(address);
        }
    }

    private void OnNodeUpdated(DeviceInformationUpdate update)
    {
        if (update.Properties.ContainsKey(BatteryProperty) && _nodes.TryGetValue(update.Id, out (string Address, int? Level) node))
            SetNode(update.Id, node.Address, update.Properties);
    }

    private void SetNode(string id, string address, IReadOnlyDictionary<string, object?> properties)
    {
        int? level = properties.GetValueOrDefault(BatteryProperty) is byte value and <= 100 ? value : null;
        _nodes[id] = (address, level);

        if (level is { } reading)
            SetBattery(address, reading, BatterySource.HandsFree);
    }

    private async Task ReloadNodesAsync()
    {
        int run = _run;

        try
        {
            DeviceInformationCollection nodes = await DeviceInformation.FindAllAsync(
                BluetoothNodes, [BatteryProperty, InstanceIdProperty], DeviceInformationKind.Device);

            Post(run, () =>
            {
                foreach (DeviceInformation node in nodes)
                    AddNode(node);
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Couldn't read the battery again: {ex.Message}");
        }
    }

    private void SetBattery(string address, int level, BatterySource source)
    {
        int index = _connected.FindIndex(device => device.Id == address);

        if (index < 0)
            return;

        Headphones device = _connected[index];

        // From least to most detailed: hands-free usually goes in steps of 10, and the Apple one separates each earbud.
        if (source < device.Source)
            return;

        if (device.Battery == level && device.Source == source)
            return;

        _connected[index] = device with { Battery = level, Source = source };
        Changed?.Invoke(HeadphonesChange.Battery, _connected[index]);
    }

    private void SetAppleBattery(string address, AirPodsBattery battery)
    {
        int index = _connected.FindIndex(device => device.Id == address);

        if (index < 0)
            return;

        Headphones device = _connected[index];

        // With both earbuds out of range, the last known level counts.
        _connected[index] = device with
        {
            Battery = battery.Lowest ?? device.Battery,
            Source = BatterySource.Apple,
            Parts = battery,
        };
        Changed?.Invoke(HeadphonesChange.Battery, _connected[index]);
    }

    private static bool IsTrue(IReadOnlyDictionary<string, object?> properties, string name) =>
        properties.GetValueOrDefault(name) is true;

    private sealed class Endpoint(string id, string address, string name, bool isLowEnergy)
    {
        public string Id => id;
        public string Address => address;
        public string Name => name;
        public bool IsLowEnergy => isLowEnergy;
        public bool IsAudio { get; set; }
        public bool IsPaired { get; set; }
        public bool IsConnected { get; set; }
        public bool WasAlreadyConnected { get; set; }
    }
}
