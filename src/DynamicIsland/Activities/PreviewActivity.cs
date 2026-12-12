using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DynamicIsland.Services;

namespace DynamicIsland.Activities;

/// <summary>Sample content while adjusting the appearance, for when there is nothing else to expand.</summary>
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

    public FrameworkElement CreateExpandedView()
    {
        var text = new TextBlock
        {
            FontSize = IslandMetrics.ExpandedTitleSize,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Changed += (_, _) => text.Text = Localizer.Current.Get("Preview");
        text.Text = Localizer.Current.Get("Preview");
        return text;
    }

    private void SetActive(bool isActive)
    {
        if (IsActive == isActive)
            return;

        IsActive = isActive;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
