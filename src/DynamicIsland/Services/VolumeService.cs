using System.Diagnostics;
using System.Windows.Threading;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace DynamicIsland.Services;

public interface IVolumeControl
{
    /// <summary>De 0 a 100.</summary>
    int Level { get; }

    bool IsMuted { get; }

    /// <summary>Cambió el volumen o el silencio.</summary>
    event EventHandler? Changed;

    void ChangeBy(int amount);
    void ToggleMute();
}

/// <summary>
/// Volumen maestro del dispositivo de salida por defecto. Sigue al dispositivo si cambia.
/// Windows avisa desde otros hilos: todo se traslada al Dispatcher, así que el estado vive en un único hilo.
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

    /// <summary>Cambió el volumen o el silencio, desde aquí o desde cualquier parte del sistema.</summary>
    public event EventHandler? Changed;

    public void ChangeBy(int amount) => Try(() =>
    {
        if (_device?.AudioEndpointVolume is not { } volume)
            return;

        // Igual que las teclas de Windows: subir el volumen quita el silencio.
        if (amount > 0 && volume.Mute)
            volume.Mute = false;

        volume.MasterVolumeLevelScalar = Math.Clamp(Level + amount, 0, 100) / 100f;
        ReadState();

        // Siempre avisa, aunque ya estuviera en el tope: el usuario espera ver una respuesta.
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

    /// <summary>Suelta el dispositivo: hasta volver a iniciar, no avisa ni cambia el volumen.</summary>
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
            // Sin ningún dispositivo de salida, lanza una excepción.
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

        // El dispositivo puede haberse desconectado.
        Try(() => device?.Dispose());
    }

    private void OnVolumeNotification(AudioVolumeNotificationData data) => RunOnUiThread(() =>
    {
        // No se usan los datos del aviso: al girar rápido la rueda pueden llegar atrasados.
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
            Debug.WriteLine($"Error de audio: {ex.Message}");
        }
    }

    /// <summary>Avisa cuando cambia el dispositivo de salida por defecto.</summary>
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
