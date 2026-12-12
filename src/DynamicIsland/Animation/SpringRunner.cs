using System.Diagnostics;
using System.Windows.Media;

namespace DynamicIsland.Animation;

/// <summary>Advances a group of springs. It only uses CPU while one of them is moving.</summary>
public sealed class SpringRunner
{
    // Cap per frame, so as not to jump if the app freezes for a moment.
    private const double MaxFrameSeconds = 0.1;

    private readonly Action _apply;
    private readonly Spring[] _springs;
    private readonly Stopwatch _clock = new();
    private bool _isRunning;

    /// <param name="apply">Called on every frame, with the springs already updated.</param>
    /// <param name="springs">The springs of the group.</param>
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
