using System.Diagnostics;
using System.Windows.Threading;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace DynamicIsland.Services;

public interface IVolumeControl
{
    /// <summary>From 0 to 100.</summary>
    int Level { get; }

    bool IsMuted { get; }

    /// <summary>The volume or the mute state changed.</summary>
    event EventHandler? Changed;

    void ChangeBy(int amount);
    void ToggleMute();
}

/// <summary>
/// Master volume of the default output device. It follows the device if it changes.
/// Windows reports from other threads: everything moves to the Dispatcher, so the state lives on a single thread.
/// </summary>
public sealed class VolumeService : IVolumeControl, IDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly DeviceListener _listener;
    private MMDeviceEnumerator? _enumerator;
    private MMDevice? _device;
    private bool _isRunning;

    public VolumeService(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _listener = new DeviceListener(() => RunOnUiThread(AttachDefaultDevice));
    }

    public void Start()
    {
        _isRunning = true;

        Try(() =>
        {
            _enumerator = new MMDeviceEnumerator();
            _enumerator.RegisterEndpointNotificationCallback(_listener);
        });
        AttachDefaultDevice();
    }

    public int Level { get; private set; }

    public bool IsMuted { get; private set; }

    /// <summary>The volume or the mute state changed, from here or from anywhere in the system.</summary>
    public event EventHandler? Changed;

    public void ChangeBy(int amount) => Try(() =>
    {
        if (_device?.AudioEndpointVolume is not { } volume)
            return;

        // Same as the Windows keys: turning the volume up unmutes.
        if (amount > 0 && volume.Mute)
            volume.Mute = false;

        volume.MasterVolumeLevelScalar = Math.Clamp(Level + amount, 0, 100) / 100f;
        ReadState();

        // It always reports, even if it was already at the limit: the user expects to see a response.
        Changed?.Invoke(this, EventArgs.Empty);
    });

    public void ToggleMute() => Try(() =>
    {
        if (_device?.AudioEndpointVolume is not { } volume)
            return;

        volume.Mute = !volume.Mute;
        ReadState();
        Changed?.Invoke(this, EventArgs.Empty);
    });

    /// <summary>Lets go of the device: until it is started again, it neither reports nor changes the volume.</summary>
    public void Stop()
    {
        _isRunning = false;
        DetachDevice();

        Try(() => _enumerator?.UnregisterEndpointNotificationCallback(_listener));
        _enumerator?.Dispose();
        _enumerator = null;
    }

    public void Dispose() => Stop();

    private void AttachDefaultDevice()
    {
        DetachDevice();

        Try(() =>
        {
            // Without any output device, it throws an exception.
            _device = _enumerator?.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);

            if (_device is null)
                return;

            _device.AudioEndpointVolume.OnVolumeNotification += OnVolumeNotification;
            ReadState();
        });
    }

    private void DetachDevice()
    {
        MMDevice? device = _device;
        _device = null;

        // The device may have been disconnected.
        Try(() => device?.Dispose());
    }

    private void OnVolumeNotification(AudioVolumeNotificationData data) => RunOnUiThread(() =>
    {
        // The event data isn't used: when turning the wheel fast it can arrive late.
        (int level, bool isMuted) = (Level, IsMuted);
        Try(ReadState);

        if (level != Level || isMuted != IsMuted)
            Changed?.Invoke(this, EventArgs.Empty);
    });

    private void ReadState()
    {
        if (_device?.AudioEndpointVolume is not { } volume)
            return;

        Level = (int)Math.Round(volume.MasterVolumeLevelScalar * 100);
        IsMuted = volume.Mute;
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
            Debug.WriteLine($"Audio error: {ex.Message}");
        }
    }

    /// <summary>Reports when the default output device changes.</summary>
    private sealed class DeviceListener(Action onDefaultChanged) : IMMNotificationClient
    {
        public void OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId)
        {
            if (flow == DataFlow.Render && role == Role.Multimedia)
                onDefaultChanged();
        }

        public void OnDeviceStateChanged(string deviceId, DeviceState newState) { }
        public void OnDeviceAdded(string deviceId) { }
        public void OnDeviceRemoved(string deviceId) { }
        public void OnPropertyValueChanged(string deviceId, PropertyKey key) { }
    }
}
