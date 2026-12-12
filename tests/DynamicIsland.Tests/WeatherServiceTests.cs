using System.IO;
using System.Net.Http;
using DynamicIsland.Activities;
using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public sealed class WeatherServiceTests : IDisposable
{
    private const double Minute = 60;

    private static readonly WeatherCity Other = new("Lima", "", "Perú", -12.04, -77.03);

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"di-weather-{Guid.NewGuid():N}.json");
    private readonly FakeClock _clock = new();
    private readonly FakeClient _client;
    private readonly WeatherService _service;

    public WeatherServiceTests()
    {
        _client = new FakeClient(_clock);
        _service = CreateService();
    }

    [Fact]
    public void Not_started_it_makes_no_requests()
    {
        _service.City = Other;
        _service.RefreshSoon();
        _clock.Advance(120 * Minute);

        Assert.Equal(0, _client.Requests);
    }

    [Fact]
    public void Updates_on_start_and_every_30_minutes()
    {
        _service.Start();
        Assert.Equal(1, _client.Requests);
        Assert.NotNull(_service.Current);

        _clock.Advance(29 * Minute);
        Assert.Equal(1, _client.Requests);

        _clock.Advance(1 * Minute);
        Assert.Equal(2, _client.Requests);
        Assert.Equal(1, _clock.PendingCount);
    }

    [Fact]
    public void Without_internet_retries_with_a_growing_delay()
    {
        _client.IsOnline = false;
        _service.Start();

        // After one minute, after 5 and, from then on, every 15.
        foreach ((double wait, int requests) in new[] { (1, 2), (5, 3), (15, 4), (15, 5) })
        {
            _clock.Advance(wait * Minute - 1);
            Assert.Equal(requests - 1, _client.Requests);

            _clock.Advance(1);
            Assert.Equal(requests, _client.Requests);
        }

        Assert.Null(_service.Current);
    }

    [Fact]
    public void Recovering_resets_the_retry_delay()
    {
        _client.IsOnline = false;
        _service.Start();
        _clock.Advance(1 * Minute);

        _client.IsOnline = true;
        _clock.Advance(5 * Minute);
        Assert.Equal(3, _client.Requests);

        _client.IsOnline = false;
        _clock.Advance(30 * Minute);
        _clock.Advance(1 * Minute);
        Assert.Equal(5, _client.Requests);
    }

    [Fact]
    public void On_failure_keeps_the_last_data_and_marks_it_as_stale()
    {
        _service.Start();
        WeatherReport report = _service.Current!;
        Assert.False(_service.IsStale);

        _client.IsOnline = false;
        _clock.Advance(30 * Minute);

        Assert.Same(report, _service.Current);
        Assert.True(_service.IsStale);
    }

    [Fact]
    public void When_internet_comes_back_updates_right_away_and_only_once()
    {
        _client.IsOnline = false;
        _service.Start();
        _client.IsOnline = true;

        _service.RefreshSoon();
        _service.RefreshSoon();
        _clock.Advance(10);

        Assert.Equal(2, _client.Requests);
        Assert.NotNull(_service.Current);
    }

    [Fact]
    public void With_recent_data_does_not_request_again_on_wake()
    {
        _service.Start();
        _service.RefreshSoon();
        _clock.Advance(10);
        Assert.Equal(1, _client.Requests);

        _clock.Advance(10 * Minute);
        _service.RefreshSoon();
        _clock.Advance(10);
        Assert.Equal(2, _client.Requests);
    }

    [Fact]
    public void On_start_shows_what_was_stored_even_without_internet()
    {
        _service.Start();
        _service.Stop();
        _clock.Advance(60 * Minute);
        _client.IsOnline = false;

        WeatherService next = CreateService();
        next.Start();

        Assert.Equal(21, next.Current!.Temperature);
        Assert.Equal(2, next.Current.Hours.Count);
        Assert.Equal(WeatherCity.Default, next.Current.City);
        Assert.True(next.IsStale);
    }

    [Theory]
    [InlineData("{ broken")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"Report":{"City":null,"Temperature":3}}""")]
    public void A_damaged_file_is_ignored(string content)
    {
        File.WriteAllText(_path, content);
        _client.IsOnline = false;

        _service.Start();

        Assert.Null(_service.Current);
    }

    [Fact]
    public void Changing_the_city_forgets_the_previous_one()
    {
        _service.Start();
        _client.IsOnline = false;

        _service.City = Other;
        Assert.Null(_service.Current);

        _client.IsOnline = true;
        _clock.Advance(1 * Minute);
        Assert.Equal(Other, _service.Current!.City);
        Assert.Equal(1, _clock.PendingCount);
    }

    [Fact]
    public void Stopped_leaves_nothing_pending_and_discards_the_answer_that_arrives()
    {
        var answer = new TaskCompletionSource();
        _client.Gate = answer.Task;
        _service.Start();

        _service.Stop();
        answer.SetResult();

        Assert.Null(_service.Current);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void The_rain_warning_is_not_repeated_on_reopening()
    {
        var warnings = new List<int>();
        _client.RainInMinutes = 40;
        _service.RainExpected += warnings.Add;
        _service.Start();
        Assert.Equal([40], warnings);

        _clock.Advance(10 * Minute);
        _service.Dispose();
        WeatherService next = CreateService();
        next.RainExpected += warnings.Add;
        next.Start();

        Assert.Equal(2, _client.Requests);
        Assert.Single(warnings);
    }

    [Fact]
    public void The_weather_only_shows_when_there_is_nothing_else()
    {
        var controller = new IslandController(_clock.Schedule);
        var weather = new WeatherActivity(_service, _clock);
        var rain = new RainAlertActivity();
        var music = new FakeActivity("music", priority: 100);
        var preview = new PreviewActivity();
        controller.Add(weather);
        controller.Add(rain);
        controller.Add(music);
        controller.Add(preview);
        Assert.Null(controller.Main);

        _service.Start();
        Assert.Same(weather, controller.Main);

        // Never in the bubble.
        music.Set(true);
        Assert.Same(music, controller.Main);
        Assert.Null(controller.Secondary);

        music.Set(false);
        rain.Show(20);
        Assert.Same(rain, controller.Main);
        Assert.Same(weather, controller.Underlying);

        _clock.Advance(4);
        Assert.Same(weather, controller.Main);

        _service.Stop();
        Assert.Null(controller.Main);
    }

    public void Dispose()
    {
        _service.Dispose();
        File.Delete(_path);
    }

    private WeatherService CreateService() => new(_client, _path, _clock.Schedule, _clock);

    private sealed class FakeClient(TimeProvider time) : IWeatherClient
    {
        public bool IsOnline { get; set; } = true;
        public int? RainInMinutes { get; set; }
        public int Requests { get; private set; }

        /// <summary>Holds the answers back until it completes.</summary>
        public Task Gate { get; set; } = Task.CompletedTask;

        public async Task<WeatherReport> GetForecastAsync(WeatherCity city, CancellationToken cancellation)
        {
            Requests++;
            await Gate;

            if (!IsOnline)
                throw new HttpRequestException();

            DateTimeOffset now = time.GetLocalNow();
            RainForecast[] rain = RainInMinutes is { } minutes ? [new RainForecast(now.AddMinutes(minutes + 15), 1, 61)] : [];
            HourForecast[] hours = [new(now.AddHours(1), 22, 0, true), new(now.AddHours(2), 23, 0, true)];

            return new WeatherReport(city, now, 21, 2, true, [new DayForecast(now, 25, 10)], hours, rain);
        }

        public Task<IReadOnlyList<WeatherCity>> SearchCitiesAsync(string text, CancellationToken cancellation) =>
            throw new NotSupportedException();
    }
}
