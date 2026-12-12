using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace DynamicIsland.Views;

/// <summary>Single-line text that scrolls if it doesn't fit.</summary>
public sealed class MarqueeText : Decorator
{
    private const double Speed = 30;
    private const double FadeWidth = 16;

    // At 30 DIP/s it is 1 per frame: more frames can't be noticed and cost twice as much.
    private const int FrameRate = 30;

    private static readonly TimeSpan StartPause = TimeSpan.FromSeconds(1.5);
    private static readonly TimeSpan EndPause = TimeSpan.FromSeconds(1.5);
    private static readonly TimeSpan EdgeFade = TimeSpan.FromMilliseconds(300);
    private static readonly TimeSpan RestartFade = TimeSpan.FromMilliseconds(250);

    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(MarqueeText),
        new FrameworkPropertyMetadata("", OnTextChanged));

    /// <summary>Inherited: setting it on the container is enough to stop everything when it isn't visible.</summary>
    public static readonly DependencyProperty IsRunningProperty = DependencyProperty.RegisterAttached(
        "IsRunning", typeof(bool), typeof(MarqueeText),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits, OnIsRunningChanged));

    private readonly TextBlock _text = new();
    private readonly TranslateTransform _offset = new();
    private ClockGroup? _clock;
    private double _overflow;

    public MarqueeText()
    {
        ClipToBounds = true;
        Child = _text;
        _text.RenderTransform = _offset;

        // The elements CrossfadePanel replaces leave the tree.
        Loaded += (_, _) => Restart();
        Unloaded += (_, _) => StopScrolling();
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public static void SetIsRunning(DependencyObject element, bool value) => element.SetValue(IsRunningProperty, value);

    public static bool GetIsRunning(DependencyObject element) => (bool)element.GetValue(IsRunningProperty);

    protected override Size MeasureOverride(Size constraint)
    {
        _text.Measure(new Size(double.PositiveInfinity, constraint.Height));
        return new Size(Math.Min(_text.DesiredSize.Width, constraint.Width), _text.DesiredSize.Height);
    }

    protected override Size ArrangeOverride(Size size)
    {
        double textWidth = _text.DesiredSize.Width;
        _text.Arrange(new Rect(0, 0, Math.Max(textWidth, size.Width), size.Height));

        // With some slack, because of pixel rounding.
        double overflow = textWidth > size.Width + 1 ? textWidth - size.Width : 0;

        if (overflow != _overflow)
        {
            _overflow = overflow;
            Restart();
        }

        return size;
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        Restart();
    }

    private static void OnTextChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        var marquee = (MarqueeText)element;
        marquee._text.Text = (string)e.NewValue;
        marquee.InvalidateMeasure();
        marquee.Restart();
    }

    private static void OnIsRunningChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        // It is also called on the containers that inherit the value.
        if (element is MarqueeText marquee)
            marquee.Restart();
    }

    private void Restart()
    {
        StopScrolling();

        if (_overflow == 0 || ActualWidth <= FadeWidth * 2)
        {
            OpacityMask = null;
            return;
        }

        // At the start only the right edge fades: the beginning of the text is on the left.
        double edge = FadeWidth / ActualWidth;
        var leftEdge = new GradientStop(Colors.Black, 0);
        OpacityMask = new LinearGradientBrush(
            [leftEdge, new GradientStop(Colors.Black, edge), new GradientStop(Colors.Black, 1 - edge), new GradientStop(Colors.Transparent, 1)],
            new Point(0, 0),
            new Point(ActualWidth, 0))
        {
            MappingMode = BrushMappingMode.Absolute,
        };

        if (GetIsRunning(this) && IsLoaded)
            StartScrolling(leftEdge);
    }

    private void StartScrolling(GradientStop leftEdge)
    {
        // It goes a little further, so that the end of the text isn't left under the fade.
        double distance = _overflow + FadeWidth;
        TimeSpan start = StartPause;
        TimeSpan arrive = start + TimeSpan.FromSeconds(distance / Speed);
        TimeSpan leave = arrive + EndPause;
        TimeSpan reset = leave + RestartFade;
        TimeSpan end = reset + RestartFade;

        var scroll = new DoubleAnimationUsingKeyFrames { Duration = end };
        scroll.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, TimeSpan.Zero));
        scroll.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, start));
        scroll.KeyFrames.Add(new LinearDoubleKeyFrame(-distance, arrive));
        scroll.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, reset));

        // It fades when going back to the start, so as not to jump.
        var fade = new DoubleAnimationUsingKeyFrames { Duration = end };
        fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, TimeSpan.Zero));
        fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, leave));
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(0, reset));
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(1, end));

        var edge = new ColorAnimationUsingKeyFrames { Duration = end };
        edge.KeyFrames.Add(new DiscreteColorKeyFrame(Colors.Black, TimeSpan.Zero));
        edge.KeyFrames.Add(new DiscreteColorKeyFrame(Colors.Black, start));
        edge.KeyFrames.Add(new LinearColorKeyFrame(Colors.Transparent, start + EdgeFade));
        edge.KeyFrames.Add(new DiscreteColorKeyFrame(Colors.Black, reset));

        var cycle = new ParallelTimeline { Duration = end, RepeatBehavior = RepeatBehavior.Forever };
        Timeline.SetDesiredFrameRate(cycle, FrameRate);
        cycle.Children.Add(scroll);
        cycle.Children.Add(fade);
        cycle.Children.Add(edge);

        _clock = cycle.CreateClock();
        _offset.ApplyAnimationClock(TranslateTransform.XProperty, (AnimationClock)_clock.Children[0]);
        _text.ApplyAnimationClock(OpacityProperty, (AnimationClock)_clock.Children[1]);
        leftEdge.ApplyAnimationClock(GradientStop.ColorProperty, (AnimationClock)_clock.Children[2]);
    }

    private void StopScrolling()
    {
        // Removing it by hand is necessary: an endless clock keeps running until the garbage collector comes by.
        _clock?.Controller?.Remove();
        _clock = null;

        _offset.BeginAnimation(TranslateTransform.XProperty, null);
        _text.BeginAnimation(OpacityProperty, null);
    }
}
