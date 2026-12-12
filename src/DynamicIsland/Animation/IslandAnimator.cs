using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DynamicIsland.Services;

namespace DynamicIsland.Animation;

/// <summary>Animates the shape of the pill and the secondary bubble.</summary>
public sealed class IslandAnimator
{
    private readonly Border _pill;
    private readonly RectangleGeometry _contentClip;
    private readonly ScaleTransform _bubbleScale;
    private readonly TranslateTransform _bubbleOffset;
    private readonly ScaleTransform _islandScale;
    private readonly Spring _width;
    private readonly Spring _height;
    private readonly Spring _radius;

    // As a percentage (0 inside the pill, 100 outside): the spring's thresholds are meant for values of that magnitude.
    private readonly Spring _bubble = new(0);
    private readonly Spring _scale = new(100);
    private readonly SpringRunner _runner;
    private Action? _cancelPulse;

    /// <param name="pill">The pill.</param>
    /// <param name="contentClip">Clip of the content, in canvas coordinates.</param>
    /// <param name="bubbleScale">Scale of the bubble.</param>
    /// <param name="bubbleOffset">Offset of the bubble from the center of the pill.</param>
    /// <param name="islandScale">Scale of the whole pill, with its content.</param>
    /// <param name="initial">Initial shape.</param>
    public IslandAnimator(
        Border pill,
        RectangleGeometry contentClip,
        ScaleTransform bubbleScale,
        TranslateTransform bubbleOffset,
        ScaleTransform islandScale,
        IslandShape initial)
    {
        _pill = pill;
        _contentClip = contentClip;
        _bubbleScale = bubbleScale;
        _bubbleOffset = bubbleOffset;
        _islandScale = islandScale;
        _width = new Spring(initial.Width);
        _height = new Spring(initial.Height);
        _radius = new Spring(initial.CornerRadius);
        _runner = new SpringRunner(ApplyShape, _width, _height, _radius, _bubble, _scale);

        ApplyShape();
    }

    /// <summary>Speed and bounce of every movement.</summary>
    public void Configure(double response, double dampingRatio)
    {
        foreach (Spring spring in new[] { _width, _height, _radius, _bubble, _scale })
            spring.Configure(response, dampingRatio);
    }

    public void AnimateTo(IslandShape shape)
    {
        _width.Target = shape.Width;
        _height.Target = shape.Height;
        _radius.Target = shape.CornerRadius;

        _runner.Start();
    }

    /// <summary>Brings the bubble out of the right edge of the pill, or puts it back in.</summary>
    public void ShowBubble(bool isVisible)
    {
        double target = isVisible ? 100 : 0;

        if (_bubble.Target == target)
            return;

        _bubble.Target = target;
        _runner.Start();
    }

    /// <summary>Grows a little and comes back, several times.</summary>
    public void Pulse(int times)
    {
        StopPulse();

        if (times <= 0)
            return;

        ScaleTo(IslandMetrics.PulseScale);

        _cancelPulse = UiScheduler.After(IslandMetrics.PulseHalfBeat, () =>
        {
            ScaleTo(1);
            _cancelPulse = UiScheduler.After(IslandMetrics.PulseHalfBeat, () => Pulse(times - 1));
        });
    }

    public void StopPulse()
    {
        _cancelPulse?.Invoke();
        _cancelPulse = null;
        ScaleTo(1);
    }

    public void Stop()
    {
        _cancelPulse?.Invoke();
        _runner.Stop();
    }

    private void ScaleTo(double scale)
    {
        double target = scale * 100;

        if (_scale.Target == target)
            return;

        _scale.Target = target;
        _runner.Start();
    }

    private void ApplyShape()
    {
        double width = _width.Value;
        double height = _height.Value;

        _islandScale.ScaleX = _scale.Value / 100;
        _islandScale.ScaleY = _scale.Value / 100;

        _pill.Width = width;
        _pill.Height = height;

        // The bounce can take the height below the target: the radius never exceeds the capsule.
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
