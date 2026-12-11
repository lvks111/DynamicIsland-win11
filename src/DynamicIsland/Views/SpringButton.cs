using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DynamicIsland.Animation;

namespace DynamicIsland.Views;

/// <summary>Botón que se encoge con un resorte mientras está presionado.</summary>
public sealed class SpringButton : Button
{
    // En porcentaje, porque los umbrales de reposo del resorte no sirven para valores tan pequeños como 0.88.
    private const double NormalPercent = 100;
    private const double PressedPercent = 88;

    private readonly ScaleTransform _scale = new();
    private readonly Spring _spring = new(NormalPercent, response: 0.25, dampingRatio: 0.6);
    private readonly SpringRunner _runner;

    public SpringButton()
    {
        Focusable = false;
        RenderTransform = _scale;
        RenderTransformOrigin = new Point(0.5, 0.5);
        _runner = new SpringRunner(ApplyScale, _spring);
    }

    protected override void OnIsPressedChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsPressedChanged(e);

        _spring.Target = IsPressed ? PressedPercent : NormalPercent;
        _runner.Start();
    }

    private void ApplyScale()
    {
        _scale.ScaleX = _spring.Value / 100;
        _scale.ScaleY = _spring.Value / 100;
    }
}
