using System.Diagnostics;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace DynamicIsland.Services;

public interface IAudioMeter
{
    /// <summary>Instantaneous level of an app, from 0 to 1.</summary>
    double ReadPeak(string appId);
}

/// <summary>Instantaneous audio level of an app. Always use it from the UI thread.</summary>
public sealed class AudioMeter : IAudioMeter, IDisposable
{
    private const float SilenceThreshold = 0.001f;

    // If the app is silent, maybe it changed its session or device: look for it again.
    private static readonly TimeSpan SearchInterval = TimeSpan.FromSeconds(2);

    private readonly List<MMDevice> _devices = [];
    private readonly List<AudioSessionControl> _sessions = [];
    private readonly List<AudioMeterInformation> _meters = [];
    private readonly Stopwatch _sinceSound = new();
    private MMDeviceEnumerator? _enumerator;
    private string? _appId;

    /// <summary>From 0 to 1. If the app isn't found, it measures the whole output device.</summary>
    public double ReadPeak(string appId)
    {
        try
        {
            if (appId != _appId || _sinceSound.Elapsed > SearchInterval)
                Search(appId);

            float peak = 0;

            foreach (AudioMeterInformation meter in _meters)
                peak = Math.Max(peak, meter.MasterPeakValue);

            if (peak > SilenceThreshold)
                _sinceSound.Restart();

            return peak;
        }
        catch (Exception ex)
        {
            // For example, the device was disconnected. It is retried after the wait.
            Debug.WriteLine($"Couldn't measure the audio: {ex.Message}");
            Release();
            return 0;
        }
    }

    /// <summary>Releases everything. If it is used again, it looks for the app again.</summary>
    public void Dispose()
    {
        Release();
        _appId = null;
        _enumerator?.Dispose();
        _enumerator = null;
    }

    private void Search(string appId)
    {
        Release();
        _appId = appId;
        _sinceSound.Restart();

        _enumerator ??= new MMDeviceEnumerator();
        SourceApp app = SourceApp.Parse(appId);

        // Any device: Windows allows sending each app to a different one.
        foreach (MMDevice device in _enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
        {
            _devices.Add(device);
            SessionCollection sessions = device.AudioSessionManager.Sessions;

            for (int i = 0; i < sessions.Count; i++)
            {
                AudioSessionControl session = sessions[i];
                _sessions.Add(session);

                if (session.State != AudioSessionState.AudioSessionStateExpired && app.Owns((int)session.GetProcessID))
                    _meters.Add(session.AudioMeterInformation);
            }
        }

        if (_meters.Count == 0)
        {
            MMDevice device = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            _devices.Add(device);
            _meters.Add(device.AudioMeterInformation);
        }
    }

    private void Release()
    {
        _meters.Clear();

        foreach (IDisposable item in _sessions.Concat<IDisposable>(_devices))
        {
            try
            {
                item.Dispose();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"The audio session no longer exists: {ex.Message}");
            }
        }

        _sessions.Clear();
        _devices.Clear();
    }
}
