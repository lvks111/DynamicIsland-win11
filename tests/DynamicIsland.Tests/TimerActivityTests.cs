using DynamicIsland.Activities;

namespace DynamicIsland.Tests;

public class TimerActivityTests
{
    private readonly FakeClock _clock = new();
    private readonly TimerActivity _timer;
    private int _finished;

    public TimerActivityTests()
    {
        _timer = new TimerActivity(_clock, _clock.Schedule);
        _timer.Finished += (_, _) => _finished++;
    }

    [Fact]
    public void Counts_the_time_down()
    {
        Start(minutes: 5);
        Assert.Equal("5:00", _timer.Text);

        _clock.Advance(1);
        Assert.Equal("4:59", _timer.Text);
    }

    [Fact]
    public void The_progress_goes_from_one_to_zero()
    {
        Start(minutes: 1);
        Assert.Equal(1, _timer.Progress, 3);

        _clock.Advance(15);
        Assert.Equal(0.75, _timer.Progress, 3);
    }

    [Fact]
    public void Reports_once_per_second()
    {
        int ticks = 0;
        _timer.Ticked += (_, _) => ticks++;

        Start(minutes: 1);
        _clock.Advance(10);

        Assert.Equal(10, ticks);
    }

    [Fact]
    public void Finishes_exactly_when_the_time_is_up()
    {
        Start(minutes: 1);

        _clock.Advance(59.9);
        Assert.Equal(0, _finished);
        Assert.Equal("0:01", _timer.Text);

        _clock.Advance(0.1);
        Assert.Equal(1, _finished);
        Assert.False(_timer.IsActive);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void If_the_app_freezes_it_finishes_as_soon_as_it_is_back()
    {
        Start(minutes: 1);
        _clock.Freeze(300);
        Assert.Equal("0:00", _timer.Text);

        _clock.Advance(0);
        Assert.Equal(1, _finished);
    }

    [Fact]
    public void Paused_it_does_not_advance_or_use_timers()
    {
        Start(minutes: 1);
        _clock.Advance(10.1);
        _timer.TogglePause();
        _clock.Advance(600);

        Assert.Equal("0:50", _timer.Text);
        Assert.Equal(0, _clock.PendingCount);
        Assert.Equal(0, _finished);
    }

    [Fact]
    public void After_a_pause_finishes_on_time()
    {
        Start(minutes: 1);
        _clock.Advance(10.1);
        _timer.TogglePause();
        _clock.Advance(600);
        _timer.TogglePause();

        _clock.Advance(49.8);
        Assert.Equal(0, _finished);

        _clock.Advance(0.1);
        Assert.Equal(1, _finished);
    }

    [Fact]
    public void A_minute_can_be_added()
    {
        Start(minutes: 1);
        _clock.Advance(30);
        _timer.AddMinute();
        Assert.Equal("1:30", _timer.Text);

        _clock.Advance(89);
        Assert.Equal(0, _finished);

        _clock.Advance(1);
        Assert.Equal(1, _finished);
    }

    [Fact]
    public void Cancelling_closes_it_without_finishing()
    {
        Start(minutes: 1);
        _timer.Cancel();
        _clock.Advance(120);

        Assert.False(_timer.IsActive);
        Assert.Equal(0, _finished);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void Starting_another_replaces_the_previous_one()
    {
        Start(minutes: 1);
        _clock.Advance(30);
        Start(minutes: 5);
        _clock.Advance(60);

        Assert.Equal(0, _finished);
        Assert.Equal("4:00", _timer.Text);
    }

    private void Start(int minutes) => _timer.Start(TimeSpan.FromMinutes(minutes));
}
