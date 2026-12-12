using System.Diagnostics;
using System.IO;
using System.Media;

namespace DynamicIsland.Services;

public interface IAlarmSound
{
    void Play();
    void Stop();
}

/// <summary>Windows alarm sound, on a loop.</summary>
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
            // Without the file or without an audio device, the alert is still visible.
            Debug.WriteLine($"Couldn't play the alarm: {ex.Message}");
        }
    }

    public void Stop() => _player?.Stop();
}
