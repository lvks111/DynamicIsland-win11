using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DynamicIsland.Animation;

/// <summary>Anima la forma de la píldora.</summary>
public sealed class IslandAnimator
{
    private readonly Border _pill;
    private readonly RectangleGeometry _contentClip;
    private readonly Spring _width;
    private readonly Spring _height;
    private readonly Spring _radius;
    private readonly SpringRunner _runner;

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
        _runner = new SpringRunner(ApplyShape, _width, _height, _radius);

        ApplyShape();
    }

    public void AnimateTo(IslandShape shape)
    {
        _width.Target = shape.Width;
        _height.Target = shape.Height;
        _radius.Target = shape.CornerRadius;

        _runner.Start();
    }

    public void Stop() => _runner.Stop();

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
