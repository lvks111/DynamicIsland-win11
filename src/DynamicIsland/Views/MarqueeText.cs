using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace DynamicIsland.Views;

/// <summary>Texto de una línea que se desplaza si no cabe.</summary>
public sealed class MarqueeText : Decorator
{
    private const double Speed = 30;
    private const double FadeWidth = 16;

    // A 30 DIP/s equivale a 1 por cuadro: más cuadros no se notan y gastan el doble.
    private const int FrameRate = 30;

    private static readonly TimeSpan StartPause = TimeSpan.FromSeconds(1.5);
    private static readonly TimeSpan EndPause = TimeSpan.FromSeconds(1.5);
    private static readonly TimeSpan EdgeFade = TimeSpan.FromMilliseconds(300);
    private static readonly TimeSpan RestartFade = TimeSpan.FromMilliseconds(250);

    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(MarqueeText),
        new FrameworkPropertyMetadata("", OnTextChanged));

    /// <summary>Se hereda: basta con asignarla en el contenedor, para detener todo cuando no está a la vista.</summary>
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

        // Los elementos que reemplaza CrossfadePanel salen del árbol.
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

        // Con margen, por el redondeo a píxeles.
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
        // También se llama en los contenedores que heredan el valor.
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

        // Al inicio solo se desvanece el borde derecho: a la izquierda está el comienzo del texto.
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
        // Avanza un poco más, para que el final del texto no quede bajo el desvanecido.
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

        // Al volver al inicio se desvanece, para no dar un salto.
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
        // Quitarlo a mano es necesario: un reloj infinito sigue corriendo hasta que pase el recolector de basura.
        _clock?.Controller?.Remove();
        _clock = null;

        _offset.BeginAnimation(TranslateTransform.XProperty, null);
        _text.BeginAnimation(OpacityProperty, null);
    }
}
