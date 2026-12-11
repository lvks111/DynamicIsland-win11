using System.Diagnostics;
using System.Windows.Media;

namespace DynamicIsland.Animation;

/// <summary>Hace avanzar un grupo de resortes. Solo consume CPU mientras alguno se mueve.</summary>
public sealed class SpringRunner
{
    // Tope por cuadro, para no dar un salto si la app se congela un momento.
    private const double MaxFrameSeconds = 0.1;

    private readonly Action _apply;
    private readonly Spring[] _springs;
    private readonly Stopwatch _clock = new();
    private bool _isRunning;

    /// <param name="apply">Se llama en cada cuadro, con los resortes ya actualizados.</param>
    /// <param name="springs">Resortes del grupo.</param>
    public SpringRunner(Action apply, params Spring[] springs)
    {
        _apply = apply;
        _springs = springs;
    }

    public void Start()
    {
        if (_isRunning)
            return;

        _isRunning = true;
        _clock.Restart();
        CompositionTarget.Rendering += OnRendering;
    }

    public void Stop()
    {
        CompositionTarget.Rendering -= OnRendering;
        _isRunning = false;
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        double elapsed = Math.Min(_clock.Elapsed.TotalSeconds, MaxFrameSeconds);
        _clock.Restart();

        if (elapsed <= 0)
            return;

        foreach (Spring spring in _springs)
            spring.Advance(elapsed);

        if (Array.TrueForAll(_springs, spring => spring.IsSettled))
        {
            foreach (Spring spring in _springs)
                spring.SnapToTarget();

            Stop();
        }

        _apply();
    }
}
