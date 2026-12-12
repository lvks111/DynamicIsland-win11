using System.Windows;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

public sealed class StopwatchActivity : IIslandActivity
{
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    private readonly RunningClock _clock;
    private readonly Scheduler _schedule;
    private Action? _cancelTick;

    public StopwatchActivity(TimeProvider time, Scheduler schedule)
    {
        _clock = new RunningClock(time);
        _schedule = schedule;
    }

    public string Id => "stopwatch";
    public int Priority => 40;
    public bool IsActive { get; private set; }
    public bool IsTransient => false;
    public TimeSpan Duration => TimeSpan.Zero;
    public IslandShape CompactShape => IslandMetrics.Compact;
    public IslandShape ExpandedShape => IslandMetrics.StopwatchExpanded;

    public bool IsRunning => _clock.IsRunning;
    public TimeSpan Elapsed => _clock.Elapsed;
    public string Text => TimeFormat.Format((long)Elapsed.TotalSeconds);

    public event EventHandler? Changed;

    /// <summary>The second changed.</summary>
    public event EventHandler? Ticked;

    /// <summary>Starts it, or resumes it if it was paused.</summary>
    public void Start()
    {
        IsActive = true;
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

    /// <summary>Goes back to zero and closes.</summary>
    public void Reset()
    {
        IsActive = false;
        _clock.Reset();
        Update();
    }

    public FrameworkElement CreateCompactView() => new StopwatchCompactView(this);
    public FrameworkElement CreateExpandedView() => new StopwatchExpandedView(this);
    public FrameworkElement CreateBubbleView() => new StopwatchBubbleView(this);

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

        // Right when the second changes.
        TimeSpan delay = Second - TimeSpan.FromTicks(Elapsed.Ticks % Second.Ticks);

        _cancelTick = _schedule(delay, () =>
        {
            ScheduleTick();
            Ticked?.Invoke(this, EventArgs.Empty);
        });
    }
}
