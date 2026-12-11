using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DynamicIsland.Activities;
using DynamicIsland.Animation;

namespace DynamicIsland.Views;

/// <summary>Contiene la vista de una actividad y la hace aparecer y desaparecer.</summary>
public sealed class ActivityLayer : Grid
{
    private readonly FrameworkElement _view;

    public ActivityLayer(FrameworkElement view)
    {
        _view = view;
        Children.Add(view);

        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Top;
        RenderTransform = new ScaleTransform();
        RenderTransformOrigin = new Point(0.5, 0.5);
        Opacity = 0;
        IsHitTestVisible = false;
    }

    public void Show(TimeSpan delay)
    {
        SetShown(true);
        ContentTransitions.Show(this, delay);
    }

    public void Hide()
    {
        SetShown(false);
        ContentTransitions.Hide(this);
    }

    private void SetShown(bool isShown)
    {
        IsHitTestVisible = isShown;

        if (_view is IIslandView islandView)
            islandView.IsShown = isShown;
    }
}
