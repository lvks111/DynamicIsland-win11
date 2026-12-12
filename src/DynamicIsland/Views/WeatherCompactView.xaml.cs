using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Activities;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>Ícono y temperatura a la derecha de la píldora, o nada si no se eligió mostrarlos.</summary>
public partial class WeatherCompactView : UserControl
{
    /// <summary>Aquí no cabe la hora de un dato atrasado.</summary>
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
