using DynamicIsland.Activities;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class IslandTimersTests
{
    private readonly FakeClock _clock = new();
    private readonly FakeSound _sound = new();
    private readonly FakeActivity _music = new("music", priority: 100);
    private readonly FakeActivity _volume = new("volume", priority: 1000, TimeSpan.FromSeconds(1.5));
    private readonly StopwatchActivity _stopwatch;
    private readonly TimerActivity _timer;
    private readonly TimerAlertActivity _alert;
    private readonly ControlCenterActivity _launcher;
    private readonly IslandController _controller;

    public IslandTimersTests()
    {
        _stopwatch = new StopwatchActivity(_clock, _clock.Schedule);
        _timer = new TimerActivity(_clock, _clock.Schedule);
        _alert = new TimerAlertActivity(_timer, _sound, _clock.Schedule);
        _launcher = new ControlCenterActivity(new ControlCenterServices { Stopwatch = _stopwatch, Timer = _timer });

        _controller = new IslandController(_clock.Schedule);

        foreach (IIslandActivity activity in new IIslandActivity[] { _music, _volume, _stopwatch, _timer, _alert, _launcher })
            _controller.Add(activity);
    }

    [Fact]
    public void Without_music_the_timer_goes_in_the_pill_and_the_stopwatch_in_the_bubble()
    {
        _stopwatch.Start();
        _timer.Start(TimeSpan.FromMinutes(1));

        AssertShowing(_timer, _stopwatch);
    }

    [Fact]
    public void With_music_the_stopwatch_goes_in_the_bubble()
    {
        _stopwatch.Start();
        _music.Set(true);

        AssertShowing(_music, _stopwatch);
    }

    [Fact]
    public void With_music_and_both_the_timer_wins_the_bubble()
    {
        _stopwatch.Start();
        _timer.Start(TimeSpan.FromMinutes(1));
        _music.Set(true);

        AssertShowing(_music, _timer);
    }

    [Fact]
    public void When_done_the_alert_covers_the_music_and_sounds()
    {
        _music.Set(true);
        Finish();

        Assert.Same(_alert, _controller.Main);
        Assert.True(_sound.IsPlaying);
    }

    [Fact]
    public void When_done_goes_straight_to_the_alert()
    {
        _timer.Start(TimeSpan.FromMinutes(1));

        var shown = new List<IIslandActivity?>();
        _controller.Changed += (_, _) => shown.Add(_controller.Main);
        _clock.Advance(60);

        Assert.All(shown, activity => Assert.Same(_alert, activity));
    }

    [Fact]
    public void The_volume_does_not_cover_the_alert()
    {
        Finish();
        _volume.Set(true);

        Assert.Same(_alert, _controller.Main);
    }

    [Fact]
    public void The_control_center_does_not_cover_the_alert()
    {
        Finish();
        _launcher.Toggle();

        Assert.Same(_alert, _controller.Main);
    }

    [Fact]
    public void Stopping_silences_it_and_gives_the_music_back()
    {
        _music.Set(true);
        Finish();
        _alert.Stop();

        Assert.False(_sound.IsPlaying);
        AssertShowing(_music, null);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void If_nobody_touches_it_stops_after_a_minute()
    {
        Finish();

        _clock.Advance(59.9);
        Assert.True(_sound.IsPlaying);

        _clock.Advance(0.1);
        Assert.False(_sound.IsPlaying);
        AssertShowing(null, null);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void One_more_minute_silences_it_and_counts_again()
    {
        Finish();
        _alert.AddMinute();

        Assert.False(_sound.IsPlaying);
        AssertShowing(_timer, null);
        Assert.Equal("1:00", _timer.Text);

        _clock.Advance(60);
        Assert.Same(_alert, _controller.Main);
        Assert.True(_sound.IsPlaying);
    }

    [Fact]
    public void A_second_alert_lasts_a_whole_minute_again()
    {
        Finish();
        _clock.Advance(50);
        _alert.AddMinute();
        _clock.Advance(60);
        _clock.Advance(59.9);

        Assert.True(_sound.IsPlaying);
    }

    [Fact]
    public void Starting_another_timer_silences_the_alert()
    {
        Finish();
        _launcher.StartTimer(5);

        Assert.False(_sound.IsPlaying);
        AssertShowing(_timer, null);
    }

    [Fact]
    public void The_control_center_covers_the_music_and_closes_with_another_click()
    {
        _music.Set(true);

        _launcher.Toggle();
        Assert.Same(_launcher, _controller.Main);

        _launcher.Toggle();
        Assert.Same(_music, _controller.Main);
    }

    [Fact]
    public void Choosing_a_timer_or_the_stopwatch_closes_the_control_center()
    {
        _launcher.Toggle();
        _launcher.Press(ControlCenterButton.Stopwatch);
        AssertShowing(_stopwatch, null);

        _launcher.Toggle();
        _launcher.StartTimer(25);
        AssertShowing(_timer, _stopwatch);
        Assert.Equal("25:00", _timer.Text);
    }

    private void Finish()
    {
        _timer.Start(TimeSpan.FromMinutes(1));
        _clock.Advance(60);
    }

    private void AssertShowing(IIslandActivity? main, IIslandActivity? secondary)
    {
        Assert.Same(main, _controller.Main);
        Assert.Same(secondary, _controller.Secondary);
    }

    private sealed class FakeSound : IAlarmSound
    {
        public bool IsPlaying { get; private set; }

        public void Play() => IsPlaying = true;
        public void Stop() => IsPlaying = false;
    }
}
