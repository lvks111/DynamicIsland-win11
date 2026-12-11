using System.Windows;
using DynamicIsland.Native;

namespace DynamicIsland.Views;

/// <summary>La posición real del mouse, aunque WPF no se haya enterado de que se movió.</summary>
public static class ScreenCursor
{
    public static bool IsOver(FrameworkElement element) =>
        Win32.GetCursorPos(out Win32.POINT cursor)
        && new Rect(element.RenderSize).Contains(element.PointFromScreen(new Point(cursor.X, cursor.Y)));
}
