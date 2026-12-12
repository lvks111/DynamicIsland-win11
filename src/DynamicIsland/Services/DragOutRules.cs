using System.Windows;
using DynamicIsland.Models;

namespace DynamicIsland.Services;

/// <summary>What another app can do with what is dragged from the file shelf.</summary>
public static class DragOutRules
{
    /// <summary>Copy, unless Shift asks to move. A link isn't moved: it is only copied or linked.</summary>
    public static DragDropEffects GetAllowedEffects(ShelfItemKind kind, bool isShiftDown)
    {
        if (kind == ShelfItemKind.Link)
            return DragDropEffects.Copy | DragDropEffects.Link;

        // With Shift, copying is also allowed, for the apps that don't know how to move.
        return isShiftDown ? DragDropEffects.Copy | DragDropEffects.Move : DragDropEffects.Copy;
    }

    /// <summary>Whether the item leaves the shelf after being dropped.</summary>
    /// <param name="exists">When moving, Explorer may answer None even though it did move it: the file is no longer there.</param>
    public static bool ShouldRemove(DragDropEffects effect, bool exists, bool removeAfterDrag) =>
        effect.HasFlag(DragDropEffects.Move) || !exists || (effect != DragDropEffects.None && removeAfterDrag);
}
