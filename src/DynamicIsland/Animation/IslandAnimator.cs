using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DynamicIsland.Animation;

/// <summary>Anima la forma de la píldora. Solo consume CPU mientras hay movimiento.</summary>
public sealed class IslandAnimator
{
    // Tope por cuadro, para no dar un salto si la app se congela un momento.
    private const double MaxFrameSeconds = 0.1;

    private readonly Border _pill;
    private readonly Spring _width;
    private readonly Spring _height;
    private readonly Spring _radius;
    private readonly Spring[] _springs;
    private readonly Stopwatch _clock = new();
    private bool _isRunning;

    public IslandAnimator(Border pill, IslandShape initial)
    {
        _pill = pill;
        _width = new Spring(initial.Width);
        _height = new Spring(initial.Height);
        _radius = new Spring(initial.CornerRadius);
        _springs = [_width, _height, _radius];

        ApplyShape();
    }

    public void AnimateTo(IslandShape shape)
    {
        _width.Target = shape.Width;
        _height.Target = shape.Height;
        _radius.Target = shape.CornerRadius;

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

        ApplyShape();
    }

    private void ApplyShape()
    {
        double height = _height.Value;

        _pill.Width = _width.Value;
        _pill.Height = height;

        // El rebote puede dejar el alto por debajo del destino: el radio nunca supera la cápsula.
        _pill.CornerRadius = new CornerRadius(Math.Min(_radius.Value, height / 2));
    }
}
