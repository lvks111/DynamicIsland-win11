using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DynamicIsland.Animation;

/// <summary>Anima la forma de la píldora y la burbuja secundaria.</summary>
public sealed class IslandAnimator
{
    private readonly Border _pill;
    private readonly RectangleGeometry _contentClip;
    private readonly ScaleTransform _bubbleScale;
    private readonly TranslateTransform _bubbleOffset;
    private readonly Spring _width;
    private readonly Spring _height;
    private readonly Spring _radius;

    // En porcentaje (0 dentro de la píldora, 100 afuera): los umbrales del resorte son para valores de esa magnitud.
    private readonly Spring _bubble = new(0);
    private readonly SpringRunner _runner;

    /// <param name="pill">La píldora.</param>
    /// <param name="contentClip">Recorte del contenido, en coordenadas del lienzo.</param>
    /// <param name="bubbleScale">Escala de la burbuja.</param>
    /// <param name="bubbleOffset">Desplazamiento de la burbuja desde el centro de la píldora.</param>
    /// <param name="initial">Forma inicial.</param>
    public IslandAnimator(
        Border pill,
        RectangleGeometry contentClip,
        ScaleTransform bubbleScale,
        TranslateTransform bubbleOffset,
        IslandShape initial)
    {
        _pill = pill;
        _contentClip = contentClip;
        _bubbleScale = bubbleScale;
        _bubbleOffset = bubbleOffset;
        _width = new Spring(initial.Width);
        _height = new Spring(initial.Height);
        _radius = new Spring(initial.CornerRadius);
        _runner = new SpringRunner(ApplyShape, _width, _height, _radius, _bubble);

        ApplyShape();
    }

    public void AnimateTo(IslandShape shape)
    {
        _width.Target = shape.Width;
        _height.Target = shape.Height;
        _radius.Target = shape.CornerRadius;

        _runner.Start();
    }

    /// <summary>Saca la burbuja por el borde derecho de la píldora, o la vuelve a meter.</summary>
    public void ShowBubble(bool isVisible)
    {
        double target = isVisible ? 100 : 0;

        if (_bubble.Target == target)
            return;

        _bubble.Target = target;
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

        ApplyBubble(width);
    }

    private void ApplyBubble(double pillWidth)
    {
        double progress = _bubble.Value / 100;
        double scale = IslandMetrics.BubbleHiddenScale + (1 - IslandMetrics.BubbleHiddenScale) * progress;
        double hiddenOffset = (pillWidth - IslandMetrics.BubbleSize) / 2;

        _bubbleScale.ScaleX = scale;
        _bubbleScale.ScaleY = scale;
        _bubbleOffset.X = hiddenOffset + (IslandMetrics.BubbleSize + IslandMetrics.BubbleGap) * progress;
    }
}
