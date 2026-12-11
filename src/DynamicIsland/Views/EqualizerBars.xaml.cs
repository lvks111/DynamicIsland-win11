using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace DynamicIsland.Views;

/// <summary>Las tres barras de la píldora compacta. Quietas, no consumen CPU.</summary>
public partial class EqualizerBars : UserControl
{
    private const double RestScale = 0.3;
    private const int FrameRate = 30;

    private static readonly TimeSpan SettleDuration = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan ColorDuration = TimeSpan.FromMilliseconds(300);

    /// <summary>Altura máxima, duración de cada subida o bajada y desfase inicial, en segundos.</summary>
    private static readonly (double Peak, double Duration, double Offset)[] Rhythms =
    [
        (0.75, 0.62, 0.00),
        (1.00, 0.45, 0.15),
        (0.85, 0.80, 0.07),
    ];

    private readonly ScaleTransform[] _scales;
    private readonly AnimationClock?[] _clocks;
    private readonly SolidColorBrush _brush = new(Colors.White);
    private bool _isAnimating;
    private int _run;

    public EqualizerBars()
    {
        InitializeComponent();

        _scales = Bars.Children.Cast<Rectangle>().Select(bar =>
        {
            var scale = new ScaleTransform(1, RestScale);
            bar.Fill = _brush;
            bar.RenderTransform = scale;
            return scale;
        }).ToArray();

        _clocks = new AnimationClock?[_scales.Length];
    }

    public bool IsAnimating
    {
        get => _isAnimating;
        set
        {
            if (_isAnimating == value)
                return;

            _isAnimating = value;
            _run++;

            for (int i = 0; i < _scales.Length; i++)
            {
                if (value)
                    Rise(i, _run);
                else
                    Animate(i, new DoubleAnimation(RestScale, SettleDuration));
            }
        }
    }

    public void SetColor(Color color) =>
        _brush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(color, ColorDuration));

    /// <summary>Primera subida, desde la altura actual. Al llegar arriba comienza el ciclo.</summary>
    private void Rise(int index, int run)
    {
        var (peak, duration, offset) = Rhythms[index];
        var rise = new DoubleAnimation(peak, TimeSpan.FromSeconds(duration))
        {
            BeginTime = TimeSpan.FromSeconds(offset),
        };

        rise.Completed += (_, _) =>
        {
            // Pudo detenerse o reiniciarse mientras tanto.
            if (run == _run)
                Loop(index);
        };

        Animate(index, rise);
    }

    private void Loop(int index)
    {
        var (peak, duration, _) = Rhythms[index];
        Animate(index, new DoubleAnimation(peak, RestScale, TimeSpan.FromSeconds(duration))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
        });
    }

    private void Animate(int index, DoubleAnimation animation)
    {
        animation.EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut };
        Timeline.SetDesiredFrameRate(animation, FrameRate);

        AnimationClock clock = animation.CreateClock();
        _scales[index].ApplyAnimationClock(ScaleTransform.ScaleYProperty, clock);

        // Al reemplazar una animación, WPF deja correr su reloj hasta que pase el recolector de basura.
        // Como el ciclo es infinito, consumiría CPU en reposo si no se quita a mano.
        _clocks[index]?.Controller?.Remove();
        _clocks[index] = clock;
    }
}
