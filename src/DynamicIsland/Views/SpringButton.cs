using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DynamicIsland.Animation;

namespace DynamicIsland.Views;

/// <summary>Button that shrinks with a spring while it is pressed.</summary>
public sealed class SpringButton : Button
{
    // As a percentage, because the spring's resting thresholds don't work for values as small as 0.88.
    private const double NormalPercent = 100;
    private const double DefaultPressedPercent = 88;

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

    /// <summary>Size while pressed, as a percentage.</summary>
    public double PressedPercent { get; set; } = DefaultPressedPercent;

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
