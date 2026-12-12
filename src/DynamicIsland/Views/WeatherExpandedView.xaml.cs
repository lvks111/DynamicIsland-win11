using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DynamicIsland.Activities;
using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>The weather now, the high and low of the day, and the next hours.</summary>
public partial class WeatherExpandedView : UserControl, IIslandView
{
    private const int HourCount = 4;

    private readonly WeatherActivity _weather;
    private readonly HourColumn[] _columns = Enumerable.Range(0, HourCount).Select(_ => new HourColumn()).ToArray();

    public WeatherExpandedView(WeatherActivity weather)
    {
        InitializeComponent();

        foreach (HourColumn column in _columns)
            Hours.Children.Add(column);

        _weather = weather;
        _weather.Changed += (_, _) => Update();
        Update();
    }

    public bool IsShown
    {
        set
        {
            // Between one request and the next the time moves on, and the columns with it.
            if (value)
                Update();
        }
    }

    private void Update()
    {
        // When it runs out of data, it keeps the last one while it fades out.
        if (_weather.Source.Current is not { } report)
            return;

        DateTimeOffset now = _weather.Now;

        Icon.Show(report.Code, report.IsDay);
        Temperature.Text = WeatherFormat.Temperature(report.Temperature);
        Age.Text = _weather.Source.IsStale ? WeatherFormat.Age(report.UpdatedAt, now) : "";
        Condition.Text = WeatherCode.GetDescription(report.Code);
        Range.Text = report.GetDay(now) is { } day
            ? Localizer.Current.Format("HighLow", WeatherFormat.Temperature(day.Max), WeatherFormat.Temperature(day.Min))
            : "";

        HourForecast[] hours = report.GetNextHours(now, HourCount).ToArray();

        for (int i = 0; i < HourCount; i++)
            _columns[i].Show(hours.ElementAtOrDefault(i));
    }

    private sealed class HourColumn : StackPanel
    {
        private readonly TextBlock _hour = new()
        {
            FontSize = 10,
            Foreground = new SolidColorBrush(Color.FromRgb(0x8E, 0x8E, 0x93)),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        private readonly WeatherIcon _icon = new() { Width = 18, Height = 18, Margin = new Thickness(0, 5, 0, 4) };
        private readonly TextBlock _temperature = new()
        {
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
        };

        public HourColumn()
        {
            Width = IslandMetrics.WeatherHourWidth;
            Children.Add(_hour);
            Children.Add(_icon);
            Children.Add(_temperature);
        }

        /// <param name="hour">null if the forecast, already old, doesn't reach that far.</param>
        public void Show(HourForecast? hour)
        {
            Visibility = hour is null ? Visibility.Collapsed : Visibility.Visible;

            if (hour is null)
                return;

            _hour.Text = Localizer.Current.FormatHour(hour.Time);
            _icon.Show(hour.Code, hour.IsDay);
            _temperature.Text = WeatherFormat.Temperature(hour.Temperature);
        }
    }
}
