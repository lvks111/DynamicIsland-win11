using System.Windows.Threading;

namespace DynamicIsland.Services;

public static class UiScheduler
{
    /// <summary>Runs the action on the UI thread after the delay. Returns how to cancel it.</summary>
    public static Action After(TimeSpan delay, Action action)
    {
        var timer = new DispatcherTimer { Interval = delay };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            action();
        };
        timer.Start();

        return timer.Stop;
    }
}
