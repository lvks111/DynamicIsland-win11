using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using DynamicIsland.Animation;

namespace DynamicIsland.Views;

/// <summary>Las tres barras de la píldora compacta, que siguen el audio. Quietas, no consumen CPU.</summary>
public partial class EqualizerBars : UserControl
{
    private const double RestScale = 0.3;

    // Un poco menos que 1/30 s: el temporizador de Windows redondea hacia arriba.
    private static readonly TimeSpan SampleInterval = TimeSpan.FromMilliseconds(30);
    private static readonly TimeSpan SettleDuration = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan ColorDuration = TimeSpan.FromMilliseconds(300);

    private readonly ScaleTransform[] _scales;
    private readonly SolidColorBrush _brush = new(Colors.White);
    private readonly AudioLevels _levels = new();
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Render) { Interval = SampleInterval };
    private readonly Stopwatch _clock = new();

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

        _timer.Tick += (_, _) => Sample();
    }

    /// <summary>Nivel de audio instantáneo, de 0 a 1. Solo se consulta mientras las barras se mueven.</summary>
    public Func<double>? LevelSource { get; set; }

    public bool IsAnimating
    {
        get => _timer.IsEnabled;
        set
        {
            if (_timer.IsEnabled == value)
                return;

            if (value)
                Start();
            else
                Settle();
        }
    }

    public void SetColor(Color color) =>
        _brush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(color, ColorDuration));

    private void Start()
    {
        _levels.Reset();

        // Quita la animación de reposo, que tendría prioridad sobre los valores asignados.
        foreach (ScaleTransform scale in _scales)
        {
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            scale.ScaleY = RestScale;
        }

        _clock.Restart();
        _timer.Start();
    }

    private void Settle()
    {
        _timer.Stop();

        foreach (ScaleTransform scale in _scales)
        {
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(RestScale, SettleDuration)
            {
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            });
        }
    }

    private void Sample()
    {
        double elapsed = _clock.Elapsed.TotalSeconds;
        _clock.Restart();

        _levels.Advance(LevelSource?.Invoke() ?? 0, elapsed);

        for (int i = 0; i < _scales.Length; i++)
            _scales[i].ScaleY = RestScale + (1 - RestScale) * _levels[i];
    }
}
