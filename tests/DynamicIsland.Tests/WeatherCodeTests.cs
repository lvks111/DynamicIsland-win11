using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class WeatherCodeTests
{
    // All the ones Open-Meteo documents.
    [Theory]
    [InlineData(0, WeatherKind.Clear, "Clear")]
    [InlineData(1, WeatherKind.Clear, "Mostly clear")]
    [InlineData(2, WeatherKind.PartlyCloudy, "Partly cloudy")]
    [InlineData(3, WeatherKind.Cloudy, "Cloudy")]
    [InlineData(45, WeatherKind.Fog, "Fog")]
    [InlineData(48, WeatherKind.Fog, "Icy fog")]
    [InlineData(51, WeatherKind.Rain, "Light drizzle")]
    [InlineData(53, WeatherKind.Rain, "Drizzle")]
    [InlineData(55, WeatherKind.Rain, "Heavy drizzle")]
    [InlineData(56, WeatherKind.Rain, "Freezing drizzle")]
    [InlineData(57, WeatherKind.Rain, "Freezing drizzle")]
    [InlineData(61, WeatherKind.Rain, "Light rain")]
    [InlineData(63, WeatherKind.Rain, "Rain")]
    [InlineData(65, WeatherKind.Rain, "Heavy rain")]
    [InlineData(66, WeatherKind.Rain, "Freezing rain")]
    [InlineData(67, WeatherKind.Rain, "Freezing rain")]
    [InlineData(71, WeatherKind.Snow, "Light snow")]
    [InlineData(73, WeatherKind.Snow, "Snow")]
    [InlineData(75, WeatherKind.Snow, "Heavy snow")]
    [InlineData(77, WeatherKind.Snow, "Snow grains")]
    [InlineData(80, WeatherKind.Rain, "Light showers")]
    [InlineData(81, WeatherKind.Rain, "Showers")]
    [InlineData(82, WeatherKind.Rain, "Heavy showers")]
    [InlineData(85, WeatherKind.Snow, "Snow showers")]
    [InlineData(86, WeatherKind.Snow, "Heavy snow showers")]
    [InlineData(95, WeatherKind.Storm, "Thunderstorm")]
    [InlineData(96, WeatherKind.Storm, "Storm with hail")]
    [InlineData(99, WeatherKind.Storm, "Storm with hail")]
    public void Every_code_has_its_icon_and_its_description(int code, WeatherKind kind, string description)
    {
        Assert.Equal(kind, WeatherCode.GetKind(code));
        Assert.Equal(description, WeatherCode.GetDescription(code));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(42)]
    [InlineData(100)]
    public void An_unknown_code_is_shown_as_a_cloud_without_a_description(int code)
    {
        Assert.Equal(WeatherKind.Cloudy, WeatherCode.GetKind(code));
        Assert.Equal("", WeatherCode.GetDescription(code));
    }

    [Theory]
    [InlineData(61, true)]
    [InlineData(95, true)]
    [InlineData(3, false)]
    [InlineData(73, false)]
    public void A_thunderstorm_is_rain_and_snow_is_not(int code, bool isRain) => Assert.Equal(isRain, WeatherCode.IsRain(code));

    [Theory]
    [InlineData(23.5, "24°")]
    [InlineData(-0.4, "0°")]
    [InlineData(-3.6, "-4°")]
    public void The_temperature_is_rounded(double value, string expected) => Assert.Equal(expected, WeatherFormat.Temperature(value));

    [Fact]
    public void Outdated_data_shows_its_time_or_its_day()
    {
        var updatedAt = new DateTimeOffset(2026, 12, 9, 14, 30, 0, TimeSpan.Zero);

        Assert.Equal("at 2:30 PM", WeatherFormat.Age(updatedAt, updatedAt.AddHours(3)));
        Assert.Equal("on Dec 9", WeatherFormat.Age(updatedAt, updatedAt.AddDays(1)));
    }
}
