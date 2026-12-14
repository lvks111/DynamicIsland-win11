using System.Diagnostics;
using System.Windows.Threading;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace DynamicIsland.Services;

public interface IMicrophoneMute
{
    /// <summary>There is a microphone to mute.</summary>
    bool IsAvailable { get; }

    bool IsMuted { get; }

    /// <summary>From here or from anywhere in the system.</summary>
    event EventHandler? Changed;

    void SetMuted(bool isMuted);
}

/// <summary>
/// Mute of the default microphones, for console and for communications: they can be two different devices.
/// It follows them if they change. Windows reports from other threads: everything moves to the Dispatcher.
/// </summary>
public sealed class MicrophoneMute : IMicrophoneMute, IDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly DeviceListener _listener;
    private readonly List<MMDevice> _devices = [];
    private MMDeviceEnumerator? _enumerator;
    private bool _isRunning;

    public MicrophoneMute(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _listener = new DeviceListener(() => RunOnUiThread(Attach));
    }

    public bool IsAvailable => _devices.Count > 0;

    public bool IsMuted { get; private set; }

    public event EventHandler? Changed;

    public void Start()
    {
        if (_isRunning)
            return;

        _isRunning = true;
        Try(() =>
        {
            _enumerator = new MMDeviceEnumerator();
            _enumerator.RegisterEndpointNotificationCallback(_listener);
        });
        Attach();
    }

    /// <summary>Stops listening and leaves the microphone as it is.</summary>
    public void Stop()
    {
        if (!_isRunning)
            return;

        _isRunning = false;
        Detach();
        Try(() => _enumerator?.UnregisterEndpointNotificationCallback(_listener));
        _enumerator?.Dispose();
        _enumerator = null;
        Update();
    }

    public void Dispose() => Stop();

    public void SetMuted(bool isMuted)
    {
        foreach (MMDevice device in _devices)
            Try(() => device.AudioEndpointVolume.Mute = isMuted);

        Update();
    }

    private void Attach()
    {
        Detach();

        foreach (Role role in new[] { Role.Console, Role.Communications })
        {
            Try(() =>
            {
                // Without any microphone, it throws an exception.
                MMDevice? device = _enumerator?.GetDefaultAudioEndpoint(DataFlow.Capture, role);

                if (device is null || _devices.Any(other => other.ID == device.ID))
                {
                    device?.Dispose();
                    return;
                }

                device.AudioEndpointVolume.OnVolumeNotification += OnVolumeNotification;
                _devices.Add(device);
            });
        }

        Update();
    }

    private void Detach()
    {
        foreach (MMDevice device in _devices)
        {
            Try(() => device.AudioEndpointVolume.OnVolumeNotification -= OnVolumeNotification);
            Try(device.Dispose);
        }

        _devices.Clear();
    }

    private void OnVolumeNotification(AudioVolumeNotificationData data) => RunOnUiThread(Update);

    /// <summary>Muted only if all of them are: then nobody can hear you.</summary>
    private void Update()
    {
        bool isMuted = false;
        Try(() => isMuted = _devices.Count > 0 && _devices.All(device => device.AudioEndpointVolume.Mute));

        if (isMuted == IsMuted)
            return;

        IsMuted = isMuted;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void RunOnUiThread(Action action) =>
        _dispatcher.BeginInvoke(() =>
        {
            if (_isRunning)
                action();
        });

    private static void Try(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Microphone error: {ex.Message}");
        }
    }

    private sealed class DeviceListener(Action onDefaultChanged) : IMMNotificationClient
    {
        public void OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId)
        {
            if (flow == DataFlow.Capture)
                onDefaultChanged();
        }

        public void OnDeviceStateChanged(string deviceId, DeviceState newState) { }
        public void OnDeviceAdded(string deviceId) { }
        public void OnDeviceRemoved(string deviceId) { }
        public void OnPropertyValueChanged(string deviceId, PropertyKey key) { }
    }
}
