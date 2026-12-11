using System.Windows.Threading;

namespace DynamicIsland.Services;

public static class UiScheduler
{
    /// <summary>Ejecuta la acción en el hilo de la interfaz tras la espera. Devuelve cómo cancelarla.</summary>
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
