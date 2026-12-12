using DynamicIsland.Activities;
using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class PausedMusicTests
{
    private readonly FakeClock _clock = new();
    private readonly FakeMedia _media = new();
    private readonly MusicActivity _music;
    private readonly IslandController _controller;
    private int _reclaims;

    public PausedMusicTests()
    {
        _music = new MusicActivity(_media, new SilentMeter(), time: _clock, schedule: _clock.Schedule)
        {
            HideWhenPausedAfter = TimeSpan.FromMinutes(5),
        };
        _music.Reclaimed += (_, _) => _reclaims++;

        _controller = new IslandController(_clock.Schedule);
        _controller.Add(_music);
    }

    [Fact]
    public void While_playing_it_stays_and_uses_no_timers()
    {
        _media.Play("Song");
        _clock.Advance(3600);

        Assert.Same(_music, _controller.Main);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void Paused_longer_than_the_limit_it_leaves_the_island()
    {
        _media.Play("Song");
        _media.Pause();

        _clock.Advance(299);
        Assert.Same(_music, _controller.Main);

        _clock.Advance(1);
        Assert.True(_music.IsHiddenWhilePaused);
        Assert.False(_music.IsActive);
        Assert.Null(_controller.Main);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void Resuming_before_the_limit_cancels_the_count()
    {
        _media.Play("Song");
        _media.Pause();
        _clock.Advance(240);

        _media.Resume();
        Assert.Equal(0, _clock.PendingCount);

        // A new pause counts from zero.
        _media.Pause();
        _clock.Advance(240);
        Assert.Same(_music, _controller.Main);
    }

    [Fact]
    public void Resuming_while_hidden_brings_it_back_right_away()
    {
        _media.Play("Song");
        _media.Pause();
        _clock.Advance(300);

        _media.Resume();

        Assert.False(_music.IsHiddenWhilePaused);
        Assert.Same(_music, _controller.Main);
        Assert.Equal(1, _reclaims);
    }

    [Fact]
    public void Starting_paused_also_counts()
    {
        _media.Show("Song", isPlaying: false);
        _clock.Advance(300);

        Assert.Null(_controller.Main);
    }

    [Fact]
    public void Other_changes_while_paused_do_not_restart_the_count()
    {
        _media.Play("Song");
        _media.Pause();
        _clock.Advance(200);

        _media.Show("Another song", isPlaying: false);
        _clock.Advance(100);

        Assert.Null(_controller.Main);
    }

    [Fact]
    public void Another_paused_session_while_hidden_stays_hidden()
    {
        _media.Play("Song");
        _media.Pause();
        _clock.Advance(300);

        _media.Show("Video", isPlaying: false, app: "Browser");

        Assert.True(_music.IsHiddenWhilePaused);
        Assert.Null(_controller.Main);
        Assert.Equal(0, _reclaims);
    }

    [Fact]
    public void Another_session_that_plays_while_hidden_shows_up()
    {
        _media.Play("Song");
        _media.Pause();
        _clock.Advance(300);

        _media.Show("Video", isPlaying: true, app: "Browser");

        Assert.Same(_music, _controller.Main);
        Assert.Equal("Video", _music.Song?.Title);
    }

    [Fact]
    public void When_the_session_ends_while_hidden_the_next_one_starts_from_zero()
    {
        _media.Play("Song");
        _media.Pause();
        _clock.Advance(300);

        _media.End();
        Assert.False(_music.IsHiddenWhilePaused);
        Assert.Equal(0, _clock.PendingCount);

        _media.Show("Video", isPlaying: false, app: "Browser");
        Assert.Same(_music, _controller.Main);

        _clock.Advance(300);
        Assert.Null(_controller.Main);
    }

    [Fact]
    public void With_never_it_does_not_hide()
    {
        _music.HideWhenPausedAfter = null;

        _media.Play("Song");
        _media.Pause();
        _clock.Advance(3600);

        Assert.Same(_music, _controller.Main);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void Choosing_never_while_hidden_brings_it_back()
    {
        _media.Play("Song");
        _media.Pause();
        _clock.Advance(300);

        _music.HideWhenPausedAfter = null;

        Assert.Same(_music, _controller.Main);
    }

    [Fact]
    public void A_shorter_limit_counts_the_time_already_paused()
    {
        _media.Play("Song");
        _media.Pause();
        _clock.Advance(90);

        _music.HideWhenPausedAfter = TimeSpan.FromMinutes(1);

        Assert.Null(_controller.Main);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void A_longer_limit_extends_the_count()
    {
        _media.Play("Song");
        _media.Pause();
        _clock.Advance(240);

        _music.HideWhenPausedAfter = TimeSpan.FromMinutes(15);
        _clock.Advance(600);
        Assert.Same(_music, _controller.Main);

        _clock.Advance(60);
        Assert.Null(_controller.Main);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void While_hidden_another_activity_takes_the_pill()
    {
        var stopwatch = new StopwatchActivity(_clock, _clock.Schedule);
        _controller.Add(stopwatch);
        stopwatch.Start();

        _media.Play("Song");
        _media.Pause();
        Assert.Same(_music, _controller.Main);
        Assert.Same(stopwatch, _controller.Secondary);

        _clock.Advance(300);
        Assert.Same(stopwatch, _controller.Main);
        Assert.Null(_controller.Secondary);

        _media.Resume();
        Assert.Same(_music, _controller.Main);
    }

    [Fact]
    public void While_hidden_the_wheel_still_changes_the_volume()
    {
        var control = new FakeVolume();
        var volume = new VolumeActivity(control) { Step = 2 };
        _controller.Add(volume);
        _media.Play("Song");
        _media.Pause();
        _clock.Advance(300);

        volume.Scroll(120);
        Assert.Equal(52, control.Level);
        Assert.Same(volume, _controller.Main);

        // The notice goes away and the island is still empty: the wheel doesn't bring the music back.
        _clock.Advance(volume.Duration.TotalSeconds);
        Assert.Null(_controller.Main);
    }

    [Theory]
    [InlineData(PausedMusicHide.OneMinute, 1)]
    [InlineData(PausedMusicHide.FiveMinutes, 5)]
    [InlineData(PausedMusicHide.FifteenMinutes, 15)]
    public void Each_option_is_a_number_of_minutes(PausedMusicHide option, int minutes) =>
        Assert.Equal(TimeSpan.FromMinutes(minutes), option.ToDelay());

    [Fact]
    public void Never_has_no_delay() => Assert.Null(PausedMusicHide.Never.ToDelay());

    private sealed class FakeMedia : IMediaSource
    {
        public NowPlaying? Current { get; private set; }

        public event EventHandler? Changed;

        public void Show(string title, bool isPlaying, string app = "Spotify") =>
            Publish(new NowPlaying { Title = title, Artist = "Artist", SourceAppId = app, IsPlaying = isPlaying });

        public void Play(string title) => Show(title, isPlaying: true);

        public void Pause() => Publish(Current! with { IsPlaying = false });

        public void Resume() => Publish(Current! with { IsPlaying = true });

        public void End() => Publish(null);

        public Task TogglePlayPauseAsync() => Task.CompletedTask;
        public Task SkipPreviousAsync() => Task.CompletedTask;
        public Task SkipNextAsync() => Task.CompletedTask;

        private void Publish(NowPlaying? song)
        {
            Current = song;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class FakeVolume : IVolumeControl
    {
        public int Level { get; private set; } = 50;
        public bool IsMuted => false;

        public event EventHandler? Changed;

        public void ChangeBy(int amount)
        {
            Level += amount;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public void ToggleMute()
        {
        }
    }

    private sealed class SilentMeter : IAudioMeter
    {
        public double ReadPeak(string appId) => 0;
    }
}
