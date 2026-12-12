using System.Windows.Controls;
using System.Windows.Input;
using DynamicIsland.Activities;
using DynamicIsland.Models;

namespace DynamicIsland.Views;

/// <summary>Music in the compact pill: cover and bars.</summary>
public partial class CompactMusicView : UserControl, IIslandView
{
    private readonly MusicActivity _music;
    private NowPlaying? _song;
    private bool _isShown;

    public CompactMusicView(MusicActivity music)
    {
        InitializeComponent();

        _music = music;
        Equalizer.LevelSource = music.ReadAudioLevel;
        _music.Changed += (_, _) => Update();
        Update();
    }

    public bool IsShown
    {
        set
        {
            _isShown = value;
            Cursor = _music.OpensSourceApp ? Cursors.Hand : null;
            UpdateEqualizer();
        }
    }

    private void Update()
    {
        NowPlaying? previous = _song;
        _song = _music.Song;

        // If the music ended, the content stays while it fades out.
        if (_song is not null)
        {
            if (previous is null || previous.Thumbnail != _song.Thumbnail)
                Art.Show(_song, animate: previous is not null);

            if (previous?.AccentColor != _song.AccentColor)
                Equalizer.SetColor(_song.AccentColor);
        }

        UpdateEqualizer();
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e) => _music.OpenSourceApp();

    /// <summary>The bars only move if music is playing and they are visible.</summary>
    private void UpdateEqualizer() => Equalizer.IsAnimating = _isShown && _song is { IsPlaying: true };
}
