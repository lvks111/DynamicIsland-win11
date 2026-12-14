using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DynamicIsland.Activities;

/// <summary>A short message that shows up for a moment.</summary>
public sealed class NoticeActivity : IIslandActivity
{
    private string _text = "";

    public string Id => "notice";
    public int Priority => 1100;
    public bool IsActive { get; private set; }
    public bool IsTransient => true;
    public TimeSpan Duration => IslandMetrics.NoticeDuration;
    public IslandShape CompactShape => IslandMetrics.Notice;
    public IslandShape ExpandedShape => IslandMetrics.Notice;

    public event EventHandler? Changed;

    public void Show(string text)
    {
        _text = text;
        IsActive = true;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public FrameworkElement CreateCompactView() => CreateView();
    public FrameworkElement CreateExpandedView() => CreateView();
    public FrameworkElement CreateBubbleView() => CreateView();

    // Below the control center, instead of covering it.
    public FrameworkElement CreateRowView() => CreateView();

    private TextBlock CreateView()
    {
        var view = new TextBlock
        {
            Text = _text,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Changed += (_, _) => view.Text = _text;
        return view;
    }
}
