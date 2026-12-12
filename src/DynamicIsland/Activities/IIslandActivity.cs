using System.Windows;

namespace DynamicIsland.Activities;

/// <summary>Something that can take up the island: music, a volume notice, a timer...</summary>
public interface IIslandActivity
{
    string Id { get; }

    /// <summary>When several are active, the one with the highest value takes the pill.</summary>
    int Priority { get; }

    bool IsActive { get; }

    /// <summary>Whether it is temporary: it takes the pill for Duration and leaves on its own.</summary>
    bool IsTransient { get; }

    /// <summary>Only used by transient ones.</summary>
    TimeSpan Duration { get; }

    /// <summary>Preferred size and maximum corner radius at rest.</summary>
    IslandShape CompactShape { get; }

    /// <summary>Preferred size and maximum corner radius with the mouse over it.</summary>
    IslandShape ExpandedShape { get; }

    /// <summary>Only shown when there is no other, transient ones aside. It never goes in the bubble.</summary>
    bool IsBackground => false;

    /// <summary>Looks the same with or without the mouse over it: it only uses the expanded view and shape.</summary>
    bool IsAlwaysExpanded => false;

    /// <summary>While true, the island doesn't collapse even if the mouse leaves.</summary>
    bool KeepsExpanded => false;

    /// <summary>With a full-screen app, in "Alerts only" mode, the island comes back to show it.</summary>
    bool ShowsOverFullscreen => false;

    /// <summary>How many times the island pulses when showing it.</summary>
    int PulsesOnShow => 0;

    // Each view is created once and reused. If it implements IIslandView, it is told when it is visible.
    FrameworkElement CreateCompactView();
    FrameworkElement CreateExpandedView();
    FrameworkElement CreateBubbleView();

    /// <summary>
    /// Only for transient ones: a row added to another activity if it is expanded, instead of replacing it.
    /// With null, it replaces it.
    /// </summary>
    FrameworkElement? CreateRowView() => null;

    /// <summary>
    /// IsActive or the content changed, always on the UI thread.
    /// In an active transient one, it also restarts its countdown.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>Something new happened, like another song: asks for the pill back if the user left another one in its place.</summary>
    event EventHandler? Reclaimed
    {
        add { }
        remove { }
    }
}
