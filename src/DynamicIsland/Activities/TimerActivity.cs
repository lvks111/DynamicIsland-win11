using System.Windows;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

/// <summary>Temporizador en marcha. Al llegar a cero, TimerAlertActivity toma su lugar.</summary>
public sealed class TimerActivity : IIslandActivity
{
    // Cuatro veces por segundo, para que el anillo avance de a poco.
    private static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(250);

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

    /// <summary>De 1 (recién iniciado) a 0.</summary>
    public double Progress => _total > TimeSpan.Zero ? Remaining / _total : 0;

    /// <summary>Redondeado hacia arriba: muestra 0:00 solo cuando terminó.</summary>
    public string Text => TimeFormat.Format((long)Math.Ceiling(Remaining.TotalSeconds));

    public event EventHandler? Changed;

    /// <summary>Avanzó el tiempo.</summary>
    public event EventHandler? Ticked;

    /// <summary>Llegó a cero.</summary>
    public event EventHandler? Finished;

    /// <summary>Si ya había uno en marcha, lo reemplaza.</summary>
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

        // Alineado a lo que queda, para que cada cuarto aviso coincida con el cambio de segundo.
        long rest = Remaining.Ticks % TickInterval.Ticks;
        _cancelTick = _schedule(rest == 0 ? TickInterval : TimeSpan.FromTicks(rest), OnTick);
    }

    private void OnTick()
    {
        if (Remaining == TimeSpan.Zero)
        {
            // Primero la alerta: así la píldora pasa directo a ella, sin mostrar otra cosa entre medio.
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
