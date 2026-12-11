using System.Diagnostics;
using System.IO;
using System.Media;

namespace DynamicIsland.Services;

public interface IAlarmSound
{
    void Play();
    void Stop();
}

/// <summary>Alarma de Windows, en bucle.</summary>
public sealed class AlarmSound : IAlarmSound
{
    private static readonly string SoundPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media", "Alarm01.wav");

    private SoundPlayer? _player;

    public void Play()
    {
        try
        {
            _player ??= new SoundPlayer(SoundPath);
            _player.PlayLooping();
        }
        catch (Exception ex)
        {
            // Sin el archivo o sin dispositivo de audio, la alerta sigue siendo visible.
            Debug.WriteLine($"No se pudo reproducir la alarma: {ex.Message}");
        }
    }

    public void Stop() => _player?.Stop();
}
