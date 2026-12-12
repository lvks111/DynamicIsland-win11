using DynamicIsland.Activities;

namespace DynamicIsland.Tests;

public class StopwatchActivityTests
{
    private readonly FakeClock _clock = new();
    private readonly StopwatchActivity _stopwatch;

    public StopwatchActivityTests()
    {
        _stopwatch = new StopwatchActivity(_clock, _clock.Schedule);
    }

    [Fact]
    public void Not_started_it_is_not_active_and_uses_no_timers()
    {
        Assert.False(_stopwatch.IsActive);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void Counts_the_time()
    {
        _stopwatch.Start();
        _clock.Advance(72.4);

        Assert.Equal("1:12", _stopwatch.Text);
    }

    [Fact]
    public void Reports_once_per_second()
    {
        int ticks = 0;
        _stopwatch.Ticked += (_, _) => ticks++;

        _stopwatch.Start();
        _clock.Advance(10);

        Assert.Equal(10, ticks);
    }

    [Fact]
    public void After_a_pause_reports_when_the_second_changes()
    {
        _stopwatch.Start();
        _clock.Advance(1.7);
        _stopwatch.TogglePause();
        _clock.Advance(5);
        _stopwatch.TogglePause();

        TimeSpan? elapsedAtTick = null;
        _stopwatch.Ticked += (_, _) => elapsedAtTick = _stopwatch.Elapsed;
        _clock.Advance(0.5);

        Assert.Equal(TimeSpan.FromSeconds(2), elapsedAtTick);
    }

    [Fact]
    public void Paused_it_does_not_advance_or_use_timers()
    {
        _stopwatch.Start();
        _clock.Advance(3);
        _stopwatch.TogglePause();
        _clock.Advance(60);

        Assert.True(_stopwatch.IsActive);
        Assert.Equal("0:03", _stopwatch.Text);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void Resuming_continues_from_where_it_was()
    {
        _stopwatch.Start();
        _clock.Advance(3);
        _stopwatch.TogglePause();
        _clock.Advance(60);
        _stopwatch.TogglePause();
        _clock.Advance(4);

        Assert.Equal("0:07", _stopwatch.Text);
    }

    [Fact]
    public void If_the_app_freezes_it_does_not_drift()
    {
        _stopwatch.Start();
        _clock.Freeze(30);

        Assert.Equal("0:30", _stopwatch.Text);
    }

    [Fact]
    public void Resetting_closes_it_and_goes_back_to_zero()
    {
        _stopwatch.Start();
        _clock.Advance(9);
        _stopwatch.Reset();

        Assert.False(_stopwatch.IsActive);
        Assert.Equal(TimeSpan.Zero, _stopwatch.Elapsed);
        Assert.Equal(0, _clock.PendingCount);
    }
}
