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
    private readonly TimeProvider _time;
    private readonly Scheduler _schedule;
    private (string Title, string Artist)? _lastSong;
    private TimeSpan? _hideWhenPausedAfter;

    // While paused: since when, and the action that cancels the countdown to hide it.
    private long? _pausedSince;
    private Action? _cancelHide;

    /// <param name="media">What is playing.</param>
    /// <param name="meter">The audio level of each app.</param>
    /// <param name="headphones">To show their battery next to the controls.</param>
    /// <param name="time">To count how long it has been paused. The system clock by default.</param>
    /// <param name="schedule">To hide it once paused for too long. The UI thread by default.</param>
    public MusicActivity(
        IMediaSource media, IAudioMeter meter, HeadphonesActivity? headphones = null, TimeProvider? time = null, Scheduler? schedule = null)
    {
        _headphones = headphones;
        _media = media;
        _meter = meter;
        _time = time ?? TimeProvider.System;
        _schedule = schedule ?? UiScheduler.After;
        _media.Changed += (_, _) => OnMediaChanged();
    }

    public string Id => "music";
    public int Priority => 100;
    public bool IsActive => Song is not null && !IsHiddenWhilePaused;
    public bool IsTransient => false;
    public TimeSpan Duration => TimeSpan.Zero;
    public IslandShape CompactShape => IslandMetrics.CompactMusic;
    public IslandShape ExpandedShape => IslandMetrics.ExpandedMusic;

    public NowPlaying? Song => _media.Current;

    /// <summary>It has been paused longer than HideWhenPausedAfter: the island leaves it until it plays again.</summary>
    public bool IsHiddenWhilePaused { get; private set; }

    /// <summary>How long it can stay paused before leaving the island; null to never hide it.</summary>
    public TimeSpan? HideWhenPausedAfter
    {
        get => _hideWhenPausedAfter;
        set
        {
            if (value == _hideWhenPausedAfter)
                return;

            _hideWhenPausedAfter = value;
            bool wasActive = IsActive;

            // The time already paused counts toward the new limit.
            _cancelHide?.Invoke();
            _cancelHide = null;
            IsHiddenWhilePaused = false;
            ScheduleHide();

            if (IsActive != wasActive)
                Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? Changed;
    public event EventHandler? Reclaimed;

    public FrameworkElement CreateCompactView() => new CompactMusicView(this);
    public FrameworkElement CreateExpandedView() => new ExpandedMusicView(this, _headphones);
    public FrameworkElement CreateBubbleView() => new BubbleMusicView(this);

    /// <summary>Instantaneous audio level of the app that is playing, from 0 to 1.</summary>
    public double ReadAudioLevel() => Song is { } song ? _meter.ReadPeak(song.SourceAppId) : 0;

    /// <summary>Whether a new song takes the pill back. Not during a game.</summary>
    public bool ReclaimsOnNewSong { get; set; } = true;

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
        bool wasHidden = IsHiddenWhilePaused;
        UpdatePause();

        Changed?.Invoke(this, EventArgs.Empty);

        if (Song is not { } song)
            return;

        bool isNewSong = _lastSong is { } last && last != (song.Title, song.Artist);
        _lastSong = (song.Title, song.Artist);

        // Playing again after being hidden is as new as another song. While hidden, it asks for nothing.
        if (!IsHiddenWhilePaused && ((isNewSong && ReclaimsOnNewSong) || wasHidden))
            Reclaimed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Starts counting when it pauses, and stops when it plays or goes away. Other changes while paused,
    /// like another song or app that is also paused, don't restart the count: nothing is playing yet.
    /// </summary>
    private void UpdatePause()
    {
        if (Song is { IsPlaying: false })
        {
            if (_pausedSince is null)
            {
                _pausedSince = _time.GetTimestamp();
                ScheduleHide();
            }

            return;
        }

        _cancelHide?.Invoke();
        _cancelHide = null;
        _pausedSince = null;
        IsHiddenWhilePaused = false;
    }

    private void ScheduleHide()
    {
        if (_pausedSince is not { } since || _hideWhenPausedAfter is not { } limit)
            return;

        TimeSpan remaining = limit - _time.GetElapsedTime(since);

        if (remaining <= TimeSpan.Zero)
        {
            IsHiddenWhilePaused = true;
            return;
        }

        _cancelHide = _schedule(remaining, () =>
        {
            _cancelHide = null;
            IsHiddenWhilePaused = true;
            Changed?.Invoke(this, EventArgs.Empty);
        });
    }

    public Task TogglePlayPauseAsync() => _media.TogglePlayPauseAsync();
    public Task SkipPreviousAsync() => _media.SkipPreviousAsync();
    public Task SkipNextAsync() => _media.SkipNextAsync();
}
