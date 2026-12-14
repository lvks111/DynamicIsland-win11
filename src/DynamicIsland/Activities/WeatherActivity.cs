using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

/// <summary>The weather, in the pill that would otherwise be empty.</summary>
public sealed class WeatherActivity : IIslandActivity
{
    private readonly TimeProvider _time;
    private bool _showsTemperature;
    private bool _isSilenced;

    public WeatherActivity(IWeatherSource source, TimeProvider time)
    {
        Source = source;
        _time = time;
        Source.Changed += () => Changed?.Invoke(this, EventArgs.Empty);
    }

    public string Id => "weather";
    public int Priority => -10;
    public bool IsBackground => true;

    /// <summary>Without data, the empty pill behaves as if this didn't exist.</summary>
    public bool IsActive => Source.Current is not null && !IsSilenced;

    /// <summary>It steps aside, for example during a game.</summary>
    public bool IsSilenced
    {
        get => _isSilenced;
        set
        {
            if (value == _isSilenced)
                return;

            _isSilenced = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool IsTransient => false;
    public TimeSpan Duration => TimeSpan.Zero;
    public IslandShape CompactShape => IslandMetrics.Compact;
    public IslandShape ExpandedShape => IslandMetrics.WeatherExpanded;

    public IWeatherSource Source { get; }

    public DateTimeOffset Now => _time.GetLocalNow();

    /// <summary>Whether the temperature is also visible without the mouse over it.</summary>
    public bool ShowsTemperature
    {
        get => _showsTemperature;
        set
        {
            if (value == _showsTemperature)
                return;

            _showsTemperature = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? Changed;

    public FrameworkElement CreateCompactView() => new WeatherCompactView(this);
    public FrameworkElement CreateExpandedView() => new WeatherExpandedView(this);

    // It never reaches the bubble.
    public FrameworkElement CreateBubbleView() => new Grid();
}
