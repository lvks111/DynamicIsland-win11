using System.Windows;
using DynamicIsland.Native;

namespace DynamicIsland.Views;

/// <summary>The real position of the mouse, even if WPF didn't learn that it moved.</summary>
public static class ScreenCursor
{
    public static bool IsOver(FrameworkElement element) =>
        Win32.GetCursorPos(out Win32.POINT cursor)
        && new Rect(element.RenderSize).Contains(element.PointFromScreen(new Point(cursor.X, cursor.Y)));
}
