using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace DynamicIsland.Animation;

/// <summary>How content comes in and goes out. The shape of the pill is moved by IslandAnimator.</summary>
public static class ContentTransitions
{
    private const double HiddenScale = 0.92;
    private const double PopHiddenScale = 0.3;
    private static readonly Duration PopDuration = TimeSpan.FromMilliseconds(200);
    private static readonly Duration FadeInDuration = TimeSpan.FromMilliseconds(220);

    /// <summary>Appears with a fade and a scale. The element must have a ScaleTransform.</summary>
    public static void Show(UIElement element, TimeSpan delay)
    {
        // If it was still fading out, it continues from where it is.
        double? startScale = element.Opacity < 0.01 ? HiddenScale : null;
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };

        var fade = new DoubleAnimation(1, FadeInDuration) { BeginTime = delay };
        var scale = new DoubleAnimation(1, FadeInDuration) { From = startScale, BeginTime = delay, EasingFunction = easing };

        element.BeginAnimation(UIElement.OpacityProperty, fade);

        var transform = (ScaleTransform)element.RenderTransform;
        transform.BeginAnimation(ScaleTransform.ScaleXProperty, scale);
        transform.BeginAnimation(ScaleTransform.ScaleYProperty, scale);
    }

    /// <summary>Makes a small element appear or disappear. It must have a ScaleTransform.</summary>
    public static void Pop(UIElement element, bool isVisible)
    {
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        var scale = new DoubleAnimation(isVisible ? 1 : PopHiddenScale, PopDuration) { EasingFunction = easing };

        element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(isVisible ? 1 : 0, PopDuration));

        var transform = (ScaleTransform)element.RenderTransform;
        transform.BeginAnimation(ScaleTransform.ScaleXProperty, scale);
        transform.BeginAnimation(ScaleTransform.ScaleYProperty, scale);
    }

    public static void Hide(UIElement element) =>
        element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, IslandMetrics.ContentFadeOut));
}
