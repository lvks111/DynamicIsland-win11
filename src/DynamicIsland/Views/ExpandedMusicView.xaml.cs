using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>Contenido de la isla expandida: canción, progreso y controles.</summary>
public partial class ExpandedMusicView : UserControl
{
    private const string PlayGlyph = "";
    private const string PauseGlyph = "";

    private readonly DispatcherTimer _progressTimer = new() { Interval = IslandMetrics.ProgressInterval };
    private NowPlaying? _song;
    private bool _isActive;

    public ExpandedMusicView()
    {
        InitializeComponent();
        _progressTimer.Tick += (_, _) => UpdateProgress();
    }

    /// <summary>Destino de los controles.</summary>
    public MediaService? Media { get; set; }

    /// <summary>Indica si la vista está expandida. Inactiva, no recibe clics ni actualiza el progreso.</summary>
    public bool IsActive
    {
        get => _isActive;
        set
        {
            _isActive = value;
            IsHitTestVisible = value;
            RefreshProgress();
        }
    }

    public void Show(NowPlaying song, NowPlaying? previous)
    {
        bool animate = previous is not null;
        _song = song;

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
        _progressTimer.IsEnabled = _isActive && _song is { IsPlaying: true, Timeline: not null };

        if (_isActive)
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

    private void PreviousButton_Click(object sender, RoutedEventArgs e) => _ = Media?.SkipPreviousAsync();

    private void PlayPauseButton_Click(object sender, RoutedEventArgs e) => _ = Media?.TogglePlayPauseAsync();

    private void NextButton_Click(object sender, RoutedEventArgs e) => _ = Media?.SkipNextAsync();
}
