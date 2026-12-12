using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using DynamicIsland.Activities;
using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>Música en la píldora expandida: canción, progreso, controles y batería de los audífonos.</summary>
public partial class ExpandedMusicView : UserControl, IIslandView
{
    private static readonly Color HeadphonesColor = Color.FromRgb(0x8E, 0x8E, 0x93);

    private readonly DispatcherTimer _progressTimer = new() { Interval = IslandMetrics.ProgressInterval };
    private readonly MusicActivity _music;
    private NowPlaying? _song;
    private bool _isShown;

    public ExpandedMusicView(MusicActivity music, HeadphonesActivity? headphones)
    {
        InitializeComponent();
        _progressTimer.Tick += (_, _) => UpdateProgress();

        _music = music;
        _music.Changed += (_, _) => Update();
        Update();

        if (headphones is null)
            return;

        headphones.Updated += (_, _) => ShowHeadphones(headphones.Current);
        ShowHeadphones(headphones.Current);
    }

    public bool IsShown
    {
        set
        {
            _isShown = value;
            SongRow.Cursor = _music.OpensSourceApp ? Cursors.Hand : null;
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
            PlayPauseIcon.Show(song.IsPlaying ? Glyphs.Pause : Glyphs.Play, animate);

        PreviousButton.IsEnabled = song.CanSkipPrevious;
        PlayPauseButton.IsEnabled = song.CanTogglePlayPause;
        NextButton.IsEnabled = song.CanSkipNext;

        RefreshProgress();
    }

    private void ShowHeadphones(Headphones? device)
    {
        HeadphonesPanel.Visibility = device is null ? Visibility.Collapsed : Visibility.Visible;
        HeadphonesLevel.Text = device?.Battery is { } level ? $"{level} %" : "";

        // Discreto mientras quede batería: el color es para llamar la atención.
        Color color = device?.Battery is { } low and < BatteryLevels.Low ? BatteryLevels.GetColor(low) : HeadphonesColor;
        TextElement.SetForeground(HeadphonesPanel, new SolidColorBrush(color));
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
        ElapsedText.Text = TimeFormat.Format(elapsed);
        RemainingText.Text = "-" + TimeFormat.Format(remaining);

        ProgressRow.Visibility = Visibility.Visible;
    }

    private void Song_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => _music.OpenSourceApp();

    private void PreviousButton_Click(object sender, RoutedEventArgs e) => _ = _music.SkipPreviousAsync();

    private void PlayPauseButton_Click(object sender, RoutedEventArgs e) => _ = _music.TogglePlayPauseAsync();

    private void NextButton_Click(object sender, RoutedEventArgs e) => _ = _music.SkipNextAsync();
}
