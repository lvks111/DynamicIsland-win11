using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Activities;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>Icon and temperature on the right of the pill, or nothing if they weren't chosen to be shown.</summary>
public partial class WeatherCompactView : UserControl
{
    /// <summary>There is no room here for the time of outdated data.</summary>
    private const double StaleOpacity = 0.5;

    private readonly WeatherActivity _weather;

    public WeatherCompactView(WeatherActivity weather)
    {
        InitializeComponent();

        _weather = weather;
        _weather.Changed += (_, _) => Update();
        Update();
    }

    private void Update()
    {
        Row.Visibility = _weather.ShowsTemperature ? Visibility.Visible : Visibility.Collapsed;

        if (_weather.Source.Current is not { } report)
            return;

        Icon.Show(report.Code, report.IsDay);
        Temperature.Text = WeatherFormat.Temperature(report.Temperature);
        Row.Opacity = _weather.Source.IsStale ? StaleOpacity : 1;
    }
}
