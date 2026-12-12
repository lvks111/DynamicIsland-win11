using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class RainWatchTests
{
    private const int Rain = 61;
    private const int Cloudy = 3;

    private static readonly DateTimeOffset Start = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly RainWatch _watch = new();
    private DateTimeOffset? _previous;

    [Theory]
    [InlineData(20, 20)]
    [InlineData(22, 20)]
    [InlineData(1, 5)]
    [InlineData(60, 60)]
    public void Warns_if_it_is_going_to_rain_within_the_hour(int minutes, int announced) =>
        Assert.Equal(announced, Update(at: 0, rainIn: minutes));

    [Fact]
    public void Warns_once_per_episode()
    {
        Assert.Equal(50, Update(at: 0, rainIn: 50));
        Assert.Null(Update(at: 30, rainIn: 20));
        Assert.Null(Update(at: 60, rainIn: 0, code: Rain));
        Assert.Null(Update(at: 90, rainIn: null));
    }

    [Fact]
    public void If_the_rain_is_slightly_delayed_does_not_warn_again()
    {
        Update(at: 0, rainIn: 50);

        Assert.Null(Update(at: 30, rainIn: 90));
        Assert.Null(Update(at: 60, rainIn: 45));
    }

    [Fact]
    public void A_short_pause_is_the_same_episode()
    {
        Update(at: 0, rainIn: 0, code: Rain);

        Assert.Null(Update(at: 30, rainIn: 30));
    }

    [Fact]
    public void Once_the_rain_stops_the_next_episode_is_announced()
    {
        Update(at: 0, rainIn: 50);
        Update(at: 60, rainIn: 0, code: Rain);
        Update(at: 120, rainIn: null);

        Assert.Equal(30, Update(at: 150, rainIn: 30));
    }

    [Fact]
    public void If_it_is_already_raining_does_not_warn()
    {
        Assert.Null(Update(at: 0, rainIn: 15, code: Rain));
        Assert.True(_watch.IsInEpisode);
    }

    [Fact]
    public void Far_ahead_it_does_not_warn_yet_but_later_it_does()
    {
        Assert.Null(Update(at: 0, rainIn: 80));
        Assert.Equal(50, Update(at: 30, rainIn: 50));
    }

    [Fact]
    public void Snow_and_rain_without_water_do_not_count()
    {
        Assert.Null(_watch.Update(Report(0, Cloudy, new RainForecast(Start.AddMinutes(35), 0.4, Code: 73)), null));
        Assert.Null(_watch.Update(Report(0, Cloudy, new RainForecast(Start.AddMinutes(35), 0, Rain)), null));
    }

    [Fact]
    public void After_many_hours_off_starts_from_scratch()
    {
        Update(at: 0, rainIn: 50);

        Assert.Equal(30, Update(at: 600, rainIn: 30));
    }

    private int? Update(int at, int? rainIn, int code = Cloudy)
    {
        WeatherReport report = rainIn is { } minutes
            ? Report(at, code, new RainForecast(Start.AddMinutes(at + minutes + 15), 0.5, Rain))
            : Report(at, code);
        int? result = _watch.Update(report, _previous);
        _previous = report.UpdatedAt;
        return result;
    }

    private static WeatherReport Report(int at, int code, params RainForecast[] rain) =>
        new(WeatherCity.Default, Start.AddMinutes(at), 12, code, IsDay: true, [], [], rain);
}
