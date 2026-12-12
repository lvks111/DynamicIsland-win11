using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DynamicIsland.Activities;

/// <summary>Contenido de muestra al ajustar la apariencia, para cuando no hay nada más que expandir.</summary>
public sealed class PreviewActivity : IIslandActivity
{
    public string Id => "preview";
    public int Priority => 0;
    public bool IsActive { get; private set; }
    public bool IsTransient => false;
    public TimeSpan Duration => TimeSpan.Zero;
    public IslandShape CompactShape => IslandMetrics.Compact;
    public IslandShape ExpandedShape => IslandMetrics.Expanded;

    public event EventHandler? Changed;

    public void Show() => SetActive(true);

    public void Hide() => SetActive(false);

    public FrameworkElement CreateCompactView() => new Grid();
    public FrameworkElement CreateBubbleView() => new Grid();

    public FrameworkElement CreateExpandedView() => new TextBlock
    {
        Text = "Vista previa",
        FontSize = IslandMetrics.ExpandedTitleSize,
        FontWeight = FontWeights.SemiBold,
        Foreground = Brushes.White,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
    };

    private void SetActive(bool isActive)
    {
        if (IsActive == isActive)
            return;

        IsActive = isActive;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
