using System.Windows;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

/// <summary>"Drop here": takes over the island while something is dragged over it.</summary>
public sealed class DropZoneActivity : IIslandActivity
{
    public string Id => "drop-zone";
    public int Priority => 1600;
    public bool IsActive { get; private set; }
    public bool IsTransient => false;
    public TimeSpan Duration => TimeSpan.Zero;
    public bool IsAlwaysExpanded => true;
    public IslandShape CompactShape => IslandMetrics.DropZone;
    public IslandShape ExpandedShape => IslandMetrics.DropZone;

    public event EventHandler? Changed;

    public void Show() => SetActive(true);

    public void Hide() => SetActive(false);

    public FrameworkElement CreateCompactView() => CreateExpandedView();
    public FrameworkElement CreateExpandedView() => new DropZoneView();
    public FrameworkElement CreateBubbleView() => CreateExpandedView();

    private void SetActive(bool isActive)
    {
        if (IsActive == isActive)
            return;

        IsActive = isActive;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
