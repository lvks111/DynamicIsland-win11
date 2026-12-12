using System.Windows.Controls;
using System.Windows.Input;
using DynamicIsland.Activities;
using DynamicIsland.Models;

namespace DynamicIsland.Views;

/// <summary>Música en la píldora compacta: portada y barras.</summary>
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

        // Si la música terminó, el contenido se conserva mientras se desvanece.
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

    /// <summary>Las barras solo se mueven si suena música y están a la vista.</summary>
    private void UpdateEqualizer() => Equalizer.IsAnimating = _isShown && _song is { IsPlaying: true };
}
