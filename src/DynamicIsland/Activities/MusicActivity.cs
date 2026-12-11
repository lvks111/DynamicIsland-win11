using System.Windows;
using DynamicIsland.Models;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

/// <summary>La música que está sonando en cualquier app.</summary>
public sealed class MusicActivity : IIslandActivity
{
    private readonly MediaService _media;

    public MusicActivity(MediaService media)
    {
        _media = media;
        _media.Changed += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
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

    public FrameworkElement CreateCompactView() => new CompactMusicView(this);
    public FrameworkElement CreateExpandedView() => new ExpandedMusicView(this);
    public FrameworkElement CreateBubbleView() => new BubbleMusicView(this);

    public Task TogglePlayPauseAsync() => _media.TogglePlayPauseAsync();
    public Task SkipPreviousAsync() => _media.SkipPreviousAsync();
    public Task SkipNextAsync() => _media.SkipNextAsync();
}
