using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DynamicIsland.Activities;
using DynamicIsland.Animation;

namespace DynamicIsland.Views;

/// <summary>Holds the view of an activity and makes it appear and disappear.</summary>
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

    private bool _isShown;
    private bool _isSuspended;

    /// <summary>With the island hidden, the view learns that it isn't visible, even if its layer is still active.</summary>
    public void SetSuspended(bool isSuspended)
    {
        _isSuspended = isSuspended;
        NotifyView();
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
        _isShown = isShown;
        NotifyView();
    }

    private void NotifyView()
    {
        if (_view is IIslandView islandView)
            islandView.IsShown = _isShown && !_isSuspended;
    }
}
