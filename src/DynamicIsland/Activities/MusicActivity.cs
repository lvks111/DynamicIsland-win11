using System.Windows;
using DynamicIsland.Models;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

/// <summary>La música que está sonando en cualquier app.</summary>
public sealed class MusicActivity : IIslandActivity
{
    private readonly IMediaSource _media;
    private readonly IAudioMeter _meter;
    private readonly HeadphonesActivity? _headphones;
    private (string Title, string Artist)? _lastSong;

    /// <param name="media">Lo que suena.</param>
    /// <param name="meter">El nivel de audio de cada app.</param>
    /// <param name="headphones">Para mostrar su batería junto a los controles.</param>
    public MusicActivity(IMediaSource media, IAudioMeter meter, HeadphonesActivity? headphones = null)
    {
        _headphones = headphones;
        _media = media;
        _meter = meter;
        _media.Changed += (_, _) => OnMediaChanged();
    }

    public string Id => "music";
    public int Priority => 100;
    public bool IsActive => Song is not null;
    public bool IsTransient => false;
    public TimeSpan Duration => TimeSpan.Zero;
    public IslandShape CompactShape => IslandMetrics.CompactMusic;
    public IslandShape ExpandedShape => IslandMetrics.ExpandedMusic;

    public NowPlaying? Song => _media.Current;

    public event EventHandler? Changed;
    public event EventHandler? Reclaimed;

    public FrameworkElement CreateCompactView() => new CompactMusicView(this);
    public FrameworkElement CreateExpandedView() => new ExpandedMusicView(this, _headphones);
    public FrameworkElement CreateBubbleView() => new BubbleMusicView(this);

    /// <summary>Nivel de audio instantáneo de la app que suena, de 0 a 1.</summary>
    public double ReadAudioLevel() => Song is { } song ? _meter.ReadPeak(song.SourceAppId) : 0;

    /// <summary>Si un clic en la canción abre la app que suena.</summary>
    public bool OpensSourceApp { get; set; } = true;

    /// <summary>Trae al frente la app que suena.</summary>
    public void OpenSourceApp()
    {
        if (OpensSourceApp && Song is { } song)
            AppActivator.Activate(song.SourceAppId);
    }

    private void OnMediaChanged()
    {
        Changed?.Invoke(this, EventArgs.Empty);

        if (Song is not { } song)
            return;

        bool isNewSong = _lastSong is { } last && last != (song.Title, song.Artist);
        _lastSong = (song.Title, song.Artist);

        if (isNewSong)
            Reclaimed?.Invoke(this, EventArgs.Empty);
    }

    public Task TogglePlayPauseAsync() => _media.TogglePlayPauseAsync();
    public Task SkipPreviousAsync() => _media.SkipPreviousAsync();
    public Task SkipNextAsync() => _media.SkipNextAsync();
}
