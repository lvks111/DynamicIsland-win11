using System.Windows;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

/// <summary>A running timer. When it reaches zero, TimerAlertActivity takes its place.</summary>
public sealed class TimerActivity : IIslandActivity
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(1);

    private readonly RunningClock _clock;
    private readonly Scheduler _schedule;
    private TimeSpan _total;
    private Action? _cancelTick;

    public TimerActivity(TimeProvider time, Scheduler schedule)
    {
        _clock = new RunningClock(time);
        _schedule = schedule;
    }

    public string Id => "timer";
    public int Priority => 50;
    public bool IsActive { get; private set; }
    public bool IsTransient => false;
    public TimeSpan Duration => TimeSpan.Zero;
    public IslandShape CompactShape => IslandMetrics.Compact;
    public IslandShape ExpandedShape => IslandMetrics.TimerExpanded;

    public bool IsRunning => _clock.IsRunning;

    public TimeSpan Remaining
    {
        get
        {
            TimeSpan remaining = _total - _clock.Elapsed;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }
    }

    /// <summary>From 1 (just started) to 0.</summary>
    public double Progress => _total > TimeSpan.Zero ? Remaining / _total : 0;

    /// <summary>Rounded up: it shows 0:00 only when it is over.</summary>
    public string Text => TimeFormat.Format((long)Math.Ceiling(Remaining.TotalSeconds));

    public event EventHandler? Changed;

    /// <summary>The second changed.</summary>
    public event EventHandler? Ticked;

    /// <summary>It reached zero.</summary>
    public event EventHandler? Finished;

    /// <summary>Replaces the one that was running, if any.</summary>
    public void Start(TimeSpan duration)
    {
        IsActive = true;
        _total = duration;
        _clock.Reset();
        _clock.Start();
        Update();
    }

    public void TogglePause()
    {
        if (!IsActive)
            return;

        if (IsRunning)
            _clock.Pause();
        else
            _clock.Start();

        Update();
    }

    public void AddMinute()
    {
        if (!IsActive)
            return;

        _total += TimeSpan.FromMinutes(1);
        Update();
    }

    public void Cancel()
    {
        IsActive = false;
        _clock.Reset();
        Update();
    }

    public FrameworkElement CreateCompactView() => new TimerCompactView(this);
    public FrameworkElement CreateExpandedView() => new TimerExpandedView(this);
    public FrameworkElement CreateBubbleView() => new TimerBubbleView(this);

    private void Update()
    {
        ScheduleTick();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void ScheduleTick()
    {
        _cancelTick?.Invoke();
        _cancelTick = null;

        if (!IsRunning)
            return;

        // Right when the second of the remaining time changes.
        long rest = Remaining.Ticks % TickInterval.Ticks;
        _cancelTick = _schedule(rest == 0 ? TickInterval : TimeSpan.FromTicks(rest), OnTick);
    }

    private void OnTick()
    {
        if (Remaining == TimeSpan.Zero)
        {
            // The alert goes first: that way the pill goes straight to it, showing nothing else in between.
            IsActive = false;
            _clock.Reset();
            Finished?.Invoke(this, EventArgs.Empty);
            Update();
            return;
        }

        ScheduleTick();
        Ticked?.Invoke(this, EventArgs.Empty);
    }
}
