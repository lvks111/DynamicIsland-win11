using System.Windows;
using DynamicIsland.Models;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

/// <summary>The music playing in any app.</summary>
public sealed class MusicActivity : IIslandActivity
{
    private readonly IMediaSource _media;
    private readonly IAudioMeter _meter;
    private readonly HeadphonesActivity? _headphones;
    private (string Title, string Artist)? _lastSong;

    /// <param name="media">What is playing.</param>
    /// <param name="meter">The audio level of each app.</param>
    /// <param name="headphones">To show their battery next to the controls.</param>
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

    /// <summary>Instantaneous audio level of the app that is playing, from 0 to 1.</summary>
    public double ReadAudioLevel() => Song is { } song ? _meter.ReadPeak(song.SourceAppId) : 0;

    /// <summary>Whether a click on the song opens the app that is playing.</summary>
    public bool OpensSourceApp { get; set; } = true;

    /// <summary>Brings the app that is playing to the front.</summary>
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
