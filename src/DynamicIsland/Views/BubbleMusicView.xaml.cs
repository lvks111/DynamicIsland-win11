using System.Windows.Controls;
using DynamicIsland.Activities;
using DynamicIsland.Models;

namespace DynamicIsland.Views;

/// <summary>Música en la burbuja secundaria: solo la portada.</summary>
public partial class BubbleMusicView : UserControl
{
    private readonly MusicActivity _music;
    private NowPlaying? _song;

    public BubbleMusicView(MusicActivity music)
    {
        InitializeComponent();

        _music = music;
        _music.Changed += (_, _) => Update();
        Update();
    }

    private void Update()
    {
        NowPlaying? previous = _song;
        _song = _music.Song;

        if (_song is not null && (previous is null || previous.Thumbnail != _song.Thumbnail))
            Art.Show(_song, animate: previous is not null);
    }
}
