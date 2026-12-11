#if DEBUG
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DynamicIsland.Activities;

/// <summary>Actividad de prueba, para ver la burbuja secundaria. Solo existe en builds DEBUG.</summary>
public sealed class TestActivity : IIslandActivity
{
    private bool _isActive;

    public string Id => "test";
    public int Priority => 10;
    public bool IsTransient => false;
    public TimeSpan Duration => TimeSpan.Zero;
    public IslandShape CompactShape => IslandMetrics.Compact;
    public IslandShape ExpandedShape => IslandMetrics.Expanded;

    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (_isActive == value)
                return;

            _isActive = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? Changed;

    public FrameworkElement CreateCompactView() => CreateIcon(16);
    public FrameworkElement CreateExpandedView() => CreateIcon(32);
    public FrameworkElement CreateBubbleView() => CreateIcon(16);

    private static TextBlock CreateIcon(double size) => new()
    {
        Text = "",
        FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
        FontSize = size,
        Foreground = Brushes.White,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
    };
}
#endif
