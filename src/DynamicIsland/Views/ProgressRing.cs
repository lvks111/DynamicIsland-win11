using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace DynamicIsland.Views;

/// <summary>Ring that empties clockwise, from the top.</summary>
public sealed class ProgressRing : FrameworkElement
{
    private const double TrackOpacity = 0.25;

    public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        nameof(Progress), typeof(double), typeof(ProgressRing),
        new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public Brush Stroke { get; set; } = Brushes.White;

    public double Thickness { get; set; } = IslandMetrics.RingThickness;

    /// <summary>From 0 (empty) to 1 (full).</summary>
    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    /// <summary>Moves to the value, with a short animation if the jump can be noticed.</summary>
    public void AnimateTo(double progress)
    {
        double from = Progress;

        double step = Math.Abs(progress - from) * Math.PI * Math.Min(ActualWidth, ActualHeight);

        // Each animation takes several frames: on a long timer it would cost CPU without being seen.
        if (step < IslandMetrics.RingMinAnimatedStep)
        {
            BeginAnimation(ProgressProperty, null);
            Progress = progress;
            return;
        }

        // Stop: at the end the value stays fixed, with no live animation.
        var animation = new DoubleAnimation(from, progress, IslandMetrics.RingStepDuration) { FillBehavior = FillBehavior.Stop };
        Timeline.SetDesiredFrameRate(animation, IslandMetrics.RingFrameRate);

        Progress = progress;
        BeginAnimation(ProgressProperty, animation);
    }

    protected override void OnRender(DrawingContext context)
    {
        double radius = (Math.Min(ActualWidth, ActualHeight) - Thickness) / 2;

        if (radius <= 0)
            return;

        var center = new Point(ActualWidth / 2, ActualHeight / 2);

        context.PushOpacity(TrackOpacity);
        context.DrawEllipse(null, new Pen(Stroke, Thickness), center, radius, radius);
        context.Pop();

        double progress = Math.Clamp(Progress, 0, 1);
        var pen = new Pen(Stroke, Thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };

        // An arc can't go all the way around.
        if (progress >= 0.999)
            context.DrawEllipse(null, pen, center, radius, radius);
        else if (progress > 0)
            context.DrawGeometry(null, pen, CreateArc(center, radius, progress));
    }

    private static Geometry CreateArc(Point center, double radius, double progress)
    {
        // What remains is the last stretch of the turn: the gap grows from the top, to the right.
        double angle = 2 * Math.PI * (1 - progress);
        var start = new Point(center.X + radius * Math.Sin(angle), center.Y - radius * Math.Cos(angle));
        var end = new Point(center.X, center.Y - radius);

        var geometry = new StreamGeometry();

        using (StreamGeometryContext arc = geometry.Open())
        {
            arc.BeginFigure(start, isFilled: false, isClosed: false);
            arc.ArcTo(end, new Size(radius, radius), 0, progress > 0.5, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
        }

        return geometry;
    }
}
