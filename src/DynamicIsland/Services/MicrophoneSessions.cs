using System.Diagnostics;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace DynamicIsland.Services;

/// <summary>
/// Qué procesos están grabando, según las sesiones de audio de Windows.
/// Debe usarse siempre desde un mismo hilo de fondo (MTA).
/// </summary>
/// <param name="changed">Se activa cuando hay que volver a leer.</param>
public sealed class MicrophoneSessions(EventWaitHandle changed) : IDisposable
{
    private readonly Listener _listener = new(changed);
    private readonly List<MMDevice> _devices = [];
    private readonly List<AudioSessionControl> _sessions = [];
    private MMDeviceEnumerator? _enumerator;

    /// <summary>Rutas de los ejecutables que están grabando; vacía la de los que no se puede averiguar.</summary>
    public List<string> Read()
    {
        var paths = new List<string>();

        try
        {
            if (_enumerator is null)
            {
                _enumerator = new MMDeviceEnumerator();
                _enumerator.RegisterEndpointNotificationCallback(_listener);
            }

            // Se vuelve a enganchar todo: es más simple que seguir cada sesión y cada micrófono por separado.
            Release();

            foreach (MMDevice device in _enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
            {
                _devices.Add(device);
                AudioSessionManager manager = device.AudioSessionManager;
                manager.OnSessionCreated += OnSessionCreated;
                manager.RefreshSessions();

                for (int i = 0; i < manager.Sessions.Count; i++)
                {
                    AudioSessionControl session = manager.Sessions[i];
                    _sessions.Add(session);

                    // Primero se suscribe y después lee, para no perder un cambio entre medio.
                    session.RegisterEventClient(_listener);

                    if (session.State == AudioSessionState.AudioSessionStateActive)
                        paths.Add(GetExecutablePath((int)session.GetProcessID));
                }
            }
        }
        catch (Exception ex)
        {
            // Por ejemplo, un micrófono que se desconecta justo ahora: su aviso provocará otra lectura.
            Debug.WriteLine($"No se pudieron leer las sesiones del micrófono: {ex.Message}");
        }

        return paths;
    }

    public void Dispose()
    {
        Release();

        _enumerator?.UnregisterEndpointNotificationCallback(_listener);
        _enumerator?.Dispose();
    }

    private void OnSessionCreated(object sender, IAudioSessionControl newSession) => changed.Set();

    private void Release()
    {
        foreach (IDisposable item in _sessions.Concat<IDisposable>(_devices))
        {
            try
            {
                item.Dispose();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"La sesión del micrófono ya no existe: {ex.Message}");
            }
        }

        _sessions.Clear();
        _devices.Clear();
    }

    private static string GetExecutablePath(int processId)
    {
        try
        {
            using Process process = Process.GetProcessById(processId);
            return process.MainModule?.FileName ?? "";
        }
        catch (Exception ex)
        {
            // Terminó, o se ejecuta como administrador.
            Debug.WriteLine($"Sin acceso al proceso {processId}: {ex.Message}");
            return "";
        }
    }

    /// <summary>Solo avisa: la lectura se hace en el hilo de fondo.</summary>
    private sealed class Listener(EventWaitHandle changed) : IAudioSessionEventsHandler, IMMNotificationClient
    {
        public void OnStateChanged(AudioSessionState state) => changed.Set();
        public void OnSessionDisconnected(AudioSessionDisconnectReason disconnectReason) => changed.Set();
        public void OnVolumeChanged(float volume, bool isMuted) { }
        public void OnDisplayNameChanged(string displayName) { }
        public void OnIconPathChanged(string iconPath) { }
        public void OnChannelVolumeChanged(uint channelCount, IntPtr newVolumes, uint channelIndex) { }
        public void OnGroupingParamChanged(ref Guid groupingId) { }

        public void OnDeviceStateChanged(string deviceId, DeviceState newState) => changed.Set();
        public void OnDeviceAdded(string deviceId) => changed.Set();
        public void OnDeviceRemoved(string deviceId) => changed.Set();
        public void OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId) { }
        public void OnPropertyValueChanged(string deviceId, PropertyKey key) { }
    }
}
