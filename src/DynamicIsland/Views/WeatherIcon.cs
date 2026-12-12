using System.Windows;
using System.Windows.Media;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>
/// Ícono del clima. Segoe Fluent Icons tiene sol, luna, nube, gota y rayo, pero no lluvia, tormenta ni nieve:
/// se arman superponiendo esos glifos.
/// </summary>
public sealed class WeatherIcon : FrameworkElement
{
    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind), typeof(WeatherKind), typeof(WeatherIcon),
        new FrameworkPropertyMetadata(WeatherKind.Clear, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IsDayProperty = DependencyProperty.Register(
        nameof(IsDay), typeof(bool), typeof(WeatherIcon),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    private const string Sun = "";
    private const string Moon = "";
    private const string Cloud = "";
    private const string Raindrop = "";
    private const string Bolt = "";
    private const string Flake = "";

    /// <summary>Espacio que deja una figura alrededor de sí al tapar a otra, sobre un ícono de lado 1.</summary>
    private const double Gap = 0.12;

    private static readonly Brush SunBrush = CreateBrush(0xFF, 0xD6, 0x0A);
    private static readonly Brush MoonBrush = CreateBrush(0xD6, 0xDC, 0xFF);
    private static readonly Brush CloudBrush = CreateBrush(0xF2, 0xF2, 0xF7);
    private static readonly Brush RainCloudBrush = CreateBrush(0xC7, 0xC7, 0xCC);
    private static readonly Brush DropBrush = CreateBrush(0x64, 0xD2, 0xFF);
    private static readonly Brush FogBrush = CreateBrush(0xAE, 0xAE, 0xB2);

    // Cada dibujo se arma una sola vez, la primera vez que hace falta.
    private static readonly Dictionary<(WeatherKind, bool), Drawing> Drawings = [];

    public WeatherKind Kind
    {
        get => (WeatherKind)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public bool IsDay
    {
        get => (bool)GetValue(IsDayProperty);
        set => SetValue(IsDayProperty, value);
    }

    public void Show(int code, bool isDay)
    {
        Kind = WeatherCode.GetKind(code);
        IsDay = isDay;
    }

    protected override void OnRender(DrawingContext context)
    {
        if (!Drawings.TryGetValue((Kind, IsDay), out Drawing? drawing))
            Drawings[(Kind, IsDay)] = drawing = Draw(Kind, IsDay);

        double size = Math.Min(ActualWidth, ActualHeight);
        context.PushTransform(new MatrixTransform(size, 0, 0, size, (ActualWidth - size) / 2, (ActualHeight - size) / 2));
        context.DrawDrawing(drawing);
        context.Pop();
    }

    /// <summary>Sobre un cuadrado de lado 1.</summary>
    private static DrawingGroup Draw(WeatherKind kind, bool isDay)
    {
        var drawing = new DrawingGroup();

        using (DrawingContext context = drawing.Open())
        {
            switch (kind)
            {
                case WeatherKind.Clear when isDay:
                    context.DrawGeometry(SunBrush, null, Fit(Sun, new Rect(0.04, 0.04, 0.92, 0.92)));
                    break;

                case WeatherKind.Clear:
                    context.DrawGeometry(MoonBrush, null, Fit(Moon, new Rect(0.12, 0.12, 0.76, 0.76)));
                    break;

                case WeatherKind.PartlyCloudy:
                    Geometry front = Fit(Cloud, new Rect(0, 0.36, 0.86, 0.56));
                    Geometry back = isDay
                        ? Fit(Sun, new Rect(0.38, 0.04, 0.6, 0.6))
                        : Fit(Moon, new Rect(0.48, 0.08, 0.46, 0.46));
                    context.DrawGeometry(isDay ? SunBrush : MoonBrush, null, CutOut(back, front));
                    context.DrawGeometry(CloudBrush, null, front);
                    break;

                case WeatherKind.Cloudy:
                    context.DrawGeometry(CloudBrush, null, Fit(Cloud, new Rect(0.02, 0.14, 0.96, 0.72)));
                    break;

                case WeatherKind.Fog:
                    DrawHighCloud(context, CloudBrush);
                    context.DrawRoundedRectangle(FogBrush, null, new Rect(0.1, 0.7, 0.8, 0.08), 0.04, 0.04);
                    context.DrawRoundedRectangle(FogBrush, null, new Rect(0.22, 0.86, 0.56, 0.08), 0.04, 0.04);
                    break;

                case WeatherKind.Storm:
                    Geometry bolt = Fit(Bolt, new Rect(0.28, 0.46, 0.44, 0.52));
                    context.DrawGeometry(RainCloudBrush, null, CutOut(Fit(Cloud, new Rect(0.05, 0.06, 0.9, 0.6)), bolt));
                    context.DrawGeometry(SunBrush, null, bolt);
                    break;

                default:
                    bool isSnow = kind == WeatherKind.Snow;
                    DrawHighCloud(context, isSnow ? CloudBrush : RainCloudBrush);

                    foreach (double x in new[] { 0.14, 0.39, 0.64 })
                    {
                        context.DrawGeometry(isSnow ? CloudBrush : DropBrush, null,
                            Fit(isSnow ? Flake : Raindrop, new Rect(x, 0.7, 0.22, 0.26)));
                    }

                    break;
            }
        }

        drawing.Freeze();
        return drawing;
    }

    private static void DrawHighCloud(DrawingContext context, Brush brush) =>
        context.DrawGeometry(brush, null, Fit(Cloud, new Rect(0.08, 0.04, 0.84, 0.58)));

    private static Geometry CutOut(Geometry shape, Geometry front) =>
        Geometry.Combine(
            shape,
            Geometry.Combine(front, front.GetWidenedPathGeometry(new Pen(Brushes.Black, Gap), 0.001, ToleranceType.Absolute), GeometryCombineMode.Union, null, 0.001, ToleranceType.Absolute),
            GeometryCombineMode.Exclude, null, 0.001, ToleranceType.Absolute);

    /// <summary>El glifo relleno, centrado en el rectángulo y sin deformarlo.</summary>
    private static Geometry Fit(string glyph, Rect area)
    {
        var typeface = new Typeface(new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var text = new FormattedText(glyph, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 100, Brushes.Black, 1);

        // Casi todos son contornos: sin sus huecos quedan rellenos, que a 14 px se distinguen mejor.
        PathGeometry outline = PathGeometry.CreateFromGeometry(text.BuildGeometry(new Point()));
        var filled = new PathGeometry { FillRule = FillRule.Nonzero };

        foreach (PathFigure figure in outline.Figures)
            filled = Geometry.Combine(filled, new PathGeometry([figure]), GeometryCombineMode.Union, null, 0.1, ToleranceType.Absolute);

        Rect bounds = filled.Bounds;
        double scale = Math.Min(area.Width / bounds.Width, area.Height / bounds.Height);
        var matrix = new Matrix();
        matrix.Translate(-bounds.X - bounds.Width / 2, -bounds.Y - bounds.Height / 2);
        matrix.Scale(scale, scale);
        matrix.Translate(area.X + area.Width / 2, area.Y + area.Height / 2);

        filled.Transform = new MatrixTransform(matrix);
        return filled;
    }

    private static SolidColorBrush CreateBrush(byte red, byte green, byte blue)
    {
        var brush = new SolidColorBrush(Color.FromRgb(red, green, blue));
        brush.Freeze();
        return brush;
    }
}
