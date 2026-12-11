using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using DynamicIsland.Activities;
using DynamicIsland.Models;

namespace DynamicIsland.Views;

/// <summary>Música en la píldora expandida: canción, progreso y controles.</summary>
public partial class ExpandedMusicView : UserControl, IIslandView
{
    private const string PlayGlyph = "\uE768";
    private const string PauseGlyph = "\uE769";

    private readonly DispatcherTimer _progressTimer = new() { Interval = IslandMetrics.ProgressInterval };
    private readonly MusicActivity _music;
    private NowPlaying? _song;
    private bool _isShown;

    public ExpandedMusicView(MusicActivity music)
    {
        InitializeComponent();
        _progressTimer.Tick += (_, _) => UpdateProgress();

        _music = music;
        _music.Changed += (_, _) => Update();
        Update();
    }

    public bool IsShown
    {
        set
        {
            _isShown = value;
            MarqueeText.SetIsRunning(this, value);
            RefreshProgress();
        }
    }

    private void Update()
    {
        NowPlaying? previous = _song;
        _song = _music.Song;

        // Si la música terminó, el contenido se conserva mientras se desvanece.
        if (_song is not null)
            Show(_song, previous);
    }

    private void Show(NowPlaying song, NowPlaying? previous)
    {
        bool animate = previous is not null;

        if (previous is null || previous.Thumbnail != song.Thumbnail)
            Art.Show(song, animate);

        if (previous is null || previous.Title != song.Title || previous.Artist != song.Artist)
            SongText.Show(song, animate);

        if (previous is null || previous.IsPlaying != song.IsPlaying)
            PlayPauseIcon.Show(song.IsPlaying ? PauseGlyph : PlayGlyph, animate);

        PreviousButton.IsEnabled = song.CanSkipPrevious;
        PlayPauseButton.IsEnabled = song.CanTogglePlayPause;
        NextButton.IsEnabled = song.CanSkipNext;

        RefreshProgress();
    }

    private void RefreshProgress()
    {
        // Compacta, en pausa o sin duración: no hay nada que mover.
        _progressTimer.IsEnabled = _isShown && _song is { IsPlaying: true, Timeline: not null };

        if (_isShown)
            UpdateProgress();
    }

    private void UpdateProgress()
    {
        if (_song?.Timeline is not { } timeline)
        {
            ProgressRow.Visibility = Visibility.Hidden;
            return;
        }

        TimeSpan position = timeline.PositionAt(DateTimeOffset.Now, _song.IsPlaying);
        double ratio = position / timeline.Duration;

        PlayedColumn.Width = new GridLength(ratio, GridUnitType.Star);
        PendingColumn.Width = new GridLength(1 - ratio, GridUnitType.Star);

        // En segundos enteros, para que ambos tiempos cambien a la vez.
        long elapsed = (long)position.TotalSeconds;
        long remaining = (long)timeline.Duration.TotalSeconds - elapsed;
        ElapsedText.Text = FormatTime(elapsed);
        RemainingText.Text = "-" + FormatTime(remaining);

        ProgressRow.Visibility = Visibility.Visible;
    }

    private static string FormatTime(long seconds)
    {
        long hours = seconds / 3600;
        long minutes = seconds / 60 % 60;

        return hours > 0
            ? $"{hours}:{minutes:00}:{seconds % 60:00}"
            : $"{minutes}:{seconds % 60:00}";
    }

    private void Song_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => _music.OpenSourceApp();

    private void PreviousButton_Click(object sender, RoutedEventArgs e) => _ = _music.SkipPreviousAsync();

    private void PlayPauseButton_Click(object sender, RoutedEventArgs e) => _ = _music.TogglePlayPauseAsync();

    private void NextButton_Click(object sender, RoutedEventArgs e) => _ = _music.SkipNextAsync();
}
