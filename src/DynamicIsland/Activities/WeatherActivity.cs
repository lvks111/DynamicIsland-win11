using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

/// <summary>El clima, en la píldora que de otro modo estaría vacía.</summary>
public sealed class WeatherActivity : IIslandActivity
{
    private readonly TimeProvider _time;
    private bool _showsTemperature;

    public WeatherActivity(IWeatherSource source, TimeProvider time)
    {
        Source = source;
        _time = time;
        Source.Changed += () => Changed?.Invoke(this, EventArgs.Empty);
    }

    public string Id => "weather";
    public int Priority => -10;
    public bool IsBackground => true;

    /// <summary>Sin datos, la píldora vacía se comporta como si no existiera.</summary>
    public bool IsActive => Source.Current is not null;

    public bool IsTransient => false;
    public TimeSpan Duration => TimeSpan.Zero;
    public IslandShape CompactShape => IslandMetrics.Compact;
    public IslandShape ExpandedShape => IslandMetrics.WeatherExpanded;

    public IWeatherSource Source { get; }

    public DateTimeOffset Now => _time.GetLocalNow();

    /// <summary>Si la temperatura se ve también sin el mouse encima.</summary>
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

    // Nunca llega a la burbuja.
    public FrameworkElement CreateBubbleView() => new Grid();
}
