using System.Windows;
using DynamicIsland.Activities;

namespace DynamicIsland.Tests;

internal sealed class FakeActivity(string id, int priority, TimeSpan? transientDuration = null, bool isAlwaysExpanded = false) : IIslandActivity
{
    public string Id => id;
    public int Priority => priority;
    public bool IsActive { get; private set; }
    public bool IsTransient => transientDuration is not null;
    public bool IsAlwaysExpanded => isAlwaysExpanded;
    public TimeSpan Duration => transientDuration ?? TimeSpan.Zero;
    public IslandShape CompactShape => IslandMetrics.Compact;
    public IslandShape ExpandedShape => IslandMetrics.Expanded;

    public event EventHandler? Changed;
    public event EventHandler? Reclaimed;

    public void Reclaim() => Reclaimed?.Invoke(this, EventArgs.Empty);

    public void Set(bool isActive)
    {
        IsActive = isActive;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public FrameworkElement CreateCompactView() => throw new NotSupportedException();
    public FrameworkElement CreateExpandedView() => throw new NotSupportedException();
    public FrameworkElement CreateBubbleView() => throw new NotSupportedException();
}
