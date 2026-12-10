using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace DynamicIsland.Animation;

/// <summary>Entrada y salida del contenido. La forma de la píldora la mueve IslandAnimator.</summary>
public static class ContentTransitions
{
    private const double HiddenScale = 0.92;
    private static readonly Duration FadeInDuration = TimeSpan.FromMilliseconds(220);

    /// <summary>Aparece con fundido y escala. El elemento debe tener un ScaleTransform.</summary>
    public static void Show(UIElement element, TimeSpan delay)
    {
        // Si todavía se estaba desvaneciendo, continúa desde donde está.
        double? startScale = element.Opacity < 0.01 ? HiddenScale : null;
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };

        var fade = new DoubleAnimation(1, FadeInDuration) { BeginTime = delay };
        var scale = new DoubleAnimation(1, FadeInDuration) { From = startScale, BeginTime = delay, EasingFunction = easing };

        element.BeginAnimation(UIElement.OpacityProperty, fade);

        var transform = (ScaleTransform)element.RenderTransform;
        transform.BeginAnimation(ScaleTransform.ScaleXProperty, scale);
        transform.BeginAnimation(ScaleTransform.ScaleYProperty, scale);
    }

    public static void Hide(UIElement element) =>
        element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, IslandMetrics.ContentFadeOut));
}
