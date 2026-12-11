using System.Windows;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

/// <summary>Menú para iniciar el cronómetro o un temporizador.</summary>
public sealed class LauncherActivity(StopwatchActivity stopwatch, TimerActivity timer) : IIslandActivity
{
    public string Id => "launcher";
    public int Priority => 1500;
    public bool IsActive { get; private set; }
    public bool IsTransient => false;
    public TimeSpan Duration => TimeSpan.Zero;
    public bool IsAlwaysExpanded => true;
    public IslandShape CompactShape => IslandMetrics.Launcher;
    public IslandShape ExpandedShape => IslandMetrics.Launcher;

    public event EventHandler? Changed;

    public void Toggle() => SetActive(!IsActive);

    public void Close() => SetActive(false);

    // Primero inicia y luego se cierra: así la píldora pasa directo a lo elegido.
    public void StartStopwatch()
    {
        stopwatch.Start();
        Close();
    }

    public void StartTimer(int minutes)
    {
        timer.Start(TimeSpan.FromMinutes(minutes));
        Close();
    }

    public FrameworkElement CreateCompactView() => CreateExpandedView();
    public FrameworkElement CreateExpandedView() => new LauncherView(this);
    public FrameworkElement CreateBubbleView() => CreateExpandedView();

    private void SetActive(bool isActive)
    {
        if (IsActive == isActive)
            return;

        IsActive = isActive;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
