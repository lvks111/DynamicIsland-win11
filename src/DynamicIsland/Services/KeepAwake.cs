using DynamicIsland.Activities;

namespace DynamicIsland.Services;

/// <summary>Keeps the computer and the screen awake, without a limit or for a while.</summary>
public sealed class KeepAwake : IDisposable
{
    public static readonly TimeSpan[] Durations = [TimeSpan.FromHours(1), TimeSpan.FromHours(2), TimeSpan.FromHours(4)];

    private readonly Func<bool, bool> _apply;
    private readonly Scheduler _schedule;
    private readonly TimeProvider _time;
    private Action? _cancelEnd;

    /// <param name="apply">Turns it on or off in Windows; returns whether it could.</param>
    public KeepAwake(Func<bool, bool> apply, Scheduler schedule, TimeProvider time)
    {
        _apply = apply;
        _schedule = schedule;
        _time = time;
    }

    public bool IsOn { get; private set; }

    /// <summary>When it turns off by itself; null without a limit.</summary>
    public DateTimeOffset? Until { get; private set; }

    public event EventHandler? Changed;

    /// <param name="duration">null for no limit.</param>
    public void Start(TimeSpan? duration = null)
    {
        CancelEnd();

        if (!IsOn && !_apply(true))
            return;

        IsOn = true;
        Until = duration is { } limit ? _time.GetLocalNow() + limit : null;

        if (duration is { } delay)
            _cancelEnd = _schedule(delay, Stop);

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Stop()
    {
        CancelEnd();

        if (!IsOn)
            return;

        _apply(false);
        IsOn = false;
        Until = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Toggle()
    {
        if (IsOn)
            Stop();
        else
            Start();
    }

    public void Dispose() => Stop();

    private void CancelEnd()
    {
        _cancelEnd?.Invoke();
        _cancelEnd = null;
    }
}
