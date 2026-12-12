using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

/// <summary>Aviso de que va a llover.</summary>
public sealed class RainAlertActivity : IIslandActivity
{
    private string _text = "";

    public string Id => "rain-alert";

    // Sobre el aviso de los audífonos: ese se repite, y este sale una sola vez.
    public int Priority => 950;

    public bool IsActive { get; private set; }
    public bool IsTransient => true;
    public TimeSpan Duration => IslandMetrics.RainAlertDuration;
    public IslandShape CompactShape => IslandMetrics.RainAlert;
    public IslandShape ExpandedShape => IslandMetrics.RainAlert;

    public event EventHandler? Changed;

    public void Show(int minutes)
    {
        _text = $"Lluvia en ~{minutes} min";
        IsActive = true;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Quita el aviso: se desactivó el clima.</summary>
    public void Hide()
    {
        if (!IsActive)
            return;

        IsActive = false;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public FrameworkElement CreateCompactView() => CreateView();
    public FrameworkElement CreateExpandedView() => CreateView();
    public FrameworkElement CreateBubbleView() => CreateView();
    public FrameworkElement CreateRowView() => CreateView();

    private StackPanel CreateView()
    {
        var text = new TextBlock
        {
            Text = _text,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        Changed += (_, _) => text.Text = _text;

        return new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Children =
            {
                new WeatherIcon { Kind = WeatherKind.Rain, Width = 20, Height = 20, VerticalAlignment = VerticalAlignment.Center },
                text,
            },
        };
    }
}
