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
    private readonly RectangleGeometry _contentClip;
    private readonly Spring _width;
    private readonly Spring _height;
    private readonly Spring _radius;
    private readonly Spring[] _springs;
    private readonly Stopwatch _clock = new();
    private bool _isRunning;

    /// <param name="pill">La píldora.</param>
    /// <param name="contentClip">Recorte del contenido, en coordenadas del lienzo.</param>
    /// <param name="initial">Forma inicial.</param>
    public IslandAnimator(Border pill, RectangleGeometry contentClip, IslandShape initial)
    {
        _pill = pill;
        _contentClip = contentClip;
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
        double width = _width.Value;
        double height = _height.Value;

        _pill.Width = width;
        _pill.Height = height;

        // El rebote puede dejar el alto por debajo del destino: el radio nunca supera la cápsula.
        double radius = Math.Min(_radius.Value, height / 2);
        _pill.CornerRadius = new CornerRadius(radius);

        _contentClip.Rect = new Rect((IslandMetrics.CanvasWidth - width) / 2, 0, width, height);
        _contentClip.RadiusX = radius;
        _contentClip.RadiusY = radius;
    }
}
