using System.Diagnostics;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace DynamicIsland.Services;

public interface IAudioMeter
{
    /// <summary>Nivel instantáneo de una app, de 0 a 1.</summary>
    double ReadPeak(string appId);
}

/// <summary>Nivel de audio instantáneo de una app. Debe usarse siempre desde el hilo de la interfaz.</summary>
public sealed class AudioMeter : IAudioMeter, IDisposable
{
    private const float SilenceThreshold = 0.001f;

    // Si la app está en silencio, quizá cambió de sesión o de dispositivo: se la vuelve a buscar.
    private static readonly TimeSpan SearchInterval = TimeSpan.FromSeconds(2);

    private readonly List<MMDevice> _devices = [];
    private readonly List<AudioSessionControl> _sessions = [];
    private readonly List<AudioMeterInformation> _meters = [];
    private readonly Stopwatch _sinceSound = new();
    private MMDeviceEnumerator? _enumerator;
    private string? _appId;

    /// <summary>De 0 a 1. Si no se encuentra la app, mide el dispositivo de salida completo.</summary>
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
            // Por ejemplo, se desconectó el dispositivo. Se reintenta tras la espera.
            Debug.WriteLine($"No se pudo medir el audio: {ex.Message}");
            Release();
            return 0;
        }
    }

    /// <summary>Libera todo. Si se vuelve a usar, busca la app de nuevo.</summary>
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

        // Cualquier dispositivo: Windows permite enviar cada app a uno distinto.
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
                Debug.WriteLine($"La sesión de audio ya no existe: {ex.Message}");
            }
        }

        _sessions.Clear();
        _devices.Clear();
    }
}
