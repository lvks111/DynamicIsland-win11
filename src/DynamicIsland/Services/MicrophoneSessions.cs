using System.Diagnostics;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace DynamicIsland.Services;

/// <summary>
/// Which processes are recording, according to the Windows audio sessions.
/// Always use it from the same background thread (MTA).
/// </summary>
/// <param name="changed">Signaled when it has to be read again.</param>
public sealed class MicrophoneSessions(EventWaitHandle changed) : IDisposable
{
    private readonly Listener _listener = new(changed);
    private readonly List<MMDevice> _devices = [];
    private readonly List<AudioSessionControl> _sessions = [];
    private MMDeviceEnumerator? _enumerator;

    /// <summary>Paths of the executables that are recording; empty for those that can't be found out.</summary>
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

            // Everything is hooked again: it is simpler than following each session and each microphone separately.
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

                    // Subscribes first and reads afterwards, so as not to miss a change in between.
                    session.RegisterEventClient(_listener);

                    if (session.State == AudioSessionState.AudioSessionStateActive)
                        paths.Add(GetExecutablePath((int)session.GetProcessID));
                }
            }
        }
        catch (Exception ex)
        {
            // For example, a microphone being disconnected right now: its event will trigger another reading.
            Debug.WriteLine($"Couldn't read the microphone sessions: {ex.Message}");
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
                Debug.WriteLine($"The microphone session no longer exists: {ex.Message}");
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
            // It ended, or it runs as administrator.
            Debug.WriteLine($"No access to process {processId}: {ex.Message}");
            return "";
        }
    }

    /// <summary>It only signals: the reading is done on the background thread.</summary>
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
