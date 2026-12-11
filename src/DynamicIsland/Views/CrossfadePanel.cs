using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace DynamicIsland.Views;

/// <summary>Muestra un dato con una plantilla y funde el anterior con el nuevo al cambiar.</summary>
public sealed class CrossfadePanel : Grid
{
    public DataTemplate? ItemTemplate { get; set; }

    /// <summary>Para imágenes opacas: la anterior se queda debajo hasta el final, sin oscurecerse a medio camino.</summary>
    public bool KeepOldOpaque { get; set; }

    public TimeSpan FadeDuration { get; set; } = IslandMetrics.CrossfadeDuration;

    public void Show(object item, bool animate)
    {
        var incoming = new ContentPresenter { Content = item, ContentTemplate = ItemTemplate };
        UIElement[] outgoing = Children.Cast<UIElement>().ToArray();
        Children.Add(incoming);

        if (!animate)
        {
            Remove(outgoing);
            return;
        }

        Duration duration = FadeDuration;
        var fadeIn = new DoubleAnimation(0, 1, duration);
        fadeIn.Completed += (_, _) => Remove(outgoing);
        incoming.BeginAnimation(OpacityProperty, fadeIn);

        if (KeepOldOpaque)
            return;

        foreach (UIElement element in outgoing)
            element.BeginAnimation(OpacityProperty, new DoubleAnimation(0, duration));
    }

    private void Remove(UIElement[] elements)
    {
        foreach (UIElement element in elements)
            Children.Remove(element);
    }
}
