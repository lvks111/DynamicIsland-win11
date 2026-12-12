using System.Windows;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

/// <summary>Alerta de temporizador terminado: suena hasta que alguien la toque, o por un minuto.</summary>
public sealed class TimerAlertActivity : IIslandActivity
{
    private readonly TimerActivity _timer;
    private readonly IAlarmSound _sound;
    private readonly Scheduler _schedule;
    private Action? _cancelTimeout;

    public TimerAlertActivity(TimerActivity timer, IAlarmSound sound, Scheduler schedule)
    {
        _sound = sound;
        _schedule = schedule;
        _timer = timer;
        _timer.Finished += (_, _) => Start();

        // Iniciar otro temporizador silencia la alerta del anterior.
        _timer.Changed += (_, _) =>
        {
            if (_timer.IsActive)
                Stop();
        };
    }

    public string Id => "timer-alert";

    // Temporal y con la mayor prioridad: gana incluso al aviso de volumen.
    public int Priority => 2000;
    public bool IsTransient => true;
    public TimeSpan Duration => IslandMetrics.TimerAlertDuration;

    public bool IsActive { get; private set; }
    public bool IsAlwaysExpanded => true;
    public int PulsesOnShow => IslandMetrics.PulseCount;
    public bool ShowsOverFullscreen => true;
    public IslandShape CompactShape => IslandMetrics.TimerAlert;
    public IslandShape ExpandedShape => IslandMetrics.TimerAlert;

    public event EventHandler? Changed;

    public void Stop()
    {
        if (!IsActive)
            return;

        IsActive = false;
        _cancelTimeout?.Invoke();
        _sound.Stop();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void AddMinute() => _timer.Start(TimeSpan.FromMinutes(1));

    public FrameworkElement CreateCompactView() => CreateExpandedView();
    public FrameworkElement CreateExpandedView() => new TimerAlertView(this);
    public FrameworkElement CreateBubbleView() => CreateExpandedView();

    private void Start()
    {
        IsActive = true;
        _sound.Play();
        _cancelTimeout = _schedule(Duration, Stop);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
