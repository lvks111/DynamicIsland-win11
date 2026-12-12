using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using DynamicIsland.Models;

namespace DynamicIsland.Services;

public interface IWeatherClient
{
    /// <exception cref="Exception">No internet, or an answer that can't be understood.</exception>
    Task<WeatherReport> GetForecastAsync(WeatherCity city, CancellationToken cancellation);

    /// <inheritdoc cref="GetForecastAsync" path="/exception"/>
    Task<IReadOnlyList<WeatherCity>> SearchCitiesAsync(string text, CancellationToken cancellation);
}

/// <summary>Weather and city search from Open-Meteo, which needs no key.</summary>
public sealed class OpenMeteoClient(TimeProvider time) : IWeatherClient
{
    /// <summary>The search returns nothing with fewer letters.</summary>
    public const int MinSearchLength = 2;

    private const int MaxCities = 6;

    // A single one for the whole app: each new HttpClient opens new connections.
    private readonly HttpClient _http = new(new SocketsHttpHandler { AutomaticDecompression = DecompressionMethods.All })
    {
        Timeout = TimeSpan.FromSeconds(10),
    };

    public async Task<WeatherReport> GetForecastAsync(WeatherCity city, CancellationToken cancellation) =>
        ParseForecast(await _http.GetStringAsync(GetForecastUrl(city), cancellation), city, time.GetLocalNow());

    public async Task<IReadOnlyList<WeatherCity>> SearchCitiesAsync(string text, CancellationToken cancellation) =>
        ParseCities(await _http.GetStringAsync(GetSearchUrl(text, Localizer.Current.Culture), cancellation));

    // Two days of forecast, so that it stays useful for a good while without internet. Metric units are the default.
    public static string GetForecastUrl(WeatherCity city) => string.Create(CultureInfo.InvariantCulture,
        $"https://api.open-meteo.com/v1/forecast?latitude={city.Latitude}&longitude={city.Longitude}"
        + $"&current=temperature_2m,weather_code,is_day"
        + $"&hourly=temperature_2m,weather_code,is_day"
        + $"&daily=temperature_2m_max,temperature_2m_min"
        + $"&minutely_15=precipitation,weather_code&forecast_minutely_15=16"
        + $"&forecast_days=2&timezone=auto&timeformat=unixtime");

    // More are requested because mountains, airports and other places also come back.
    public static string GetSearchUrl(string text, CultureInfo language) =>
        $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(text.Trim())}&count=20&language={language.TwoLetterISOLanguageName}&format=json";

    /// <exception cref="JsonException">The answer doesn't have what was expected.</exception>
    public static WeatherReport ParseForecast(string json, WeatherCity city, DateTimeOffset now)
    {
        ForecastResponse response = JsonSerializer.Deserialize<ForecastResponse>(json) ?? throw new JsonException("Empty response.");

        if (response is not { Current: { Temperature: { } temperature, Code: { } code } current, Hourly: { } hourly, Daily: { } daily })
            throw new JsonException("The forecast is missing data.");

        TimeSpan offset = TimeSpan.FromSeconds(response.UtcOffsetSeconds);
        DateTimeOffset At(long seconds) => DateTimeOffset.FromUnixTimeSeconds(seconds).ToOffset(offset);

        // A model may not cover every hour: those that come without data are skipped.
        var hours = new List<HourForecast>();
        for (int i = 0; i < hourly.Time.Length; i++)
        {
            if (Get(hourly.Temperature, i) is { } hourTemperature && Get(hourly.Code, i) is { } hourCode)
                hours.Add(new HourForecast(At(hourly.Time[i]), hourTemperature, hourCode, Get(hourly.IsDay, i) != 0));
        }

        var days = new List<DayForecast>();
        for (int i = 0; i < daily.Time.Length; i++)
        {
            if (Get(daily.Max, i) is { } max && Get(daily.Min, i) is { } min)
                days.Add(new DayForecast(At(daily.Time[i]), max, min));
        }

        var rain = new List<RainForecast>();
        for (int i = 0; i < (response.Minutely?.Time.Length ?? 0); i++)
        {
            if (Get(response.Minutely!.Precipitation, i) is { } precipitation && Get(response.Minutely.Code, i) is { } slotCode)
                rain.Add(new RainForecast(At(response.Minutely.Time[i]), precipitation, slotCode));
        }

        return new WeatherReport(city, now, temperature, code, current.IsDay != 0, days, hours, rain);
    }

    /// <exception cref="JsonException">The answer isn't valid JSON.</exception>
    public static IReadOnlyList<WeatherCity> ParseCities(string json)
    {
        SearchResponse? response = JsonSerializer.Deserialize<SearchResponse>(json);

        return (response?.Results ?? [])
            // PPL, PPLA, PPLC...: populated places.
            .Where(result => !string.IsNullOrWhiteSpace(result.Name) && result.FeatureCode?.StartsWith("PPL", StringComparison.Ordinal) == true)
            .Select(result => new WeatherCity(result.Name!, result.Region ?? "", result.Country ?? "", result.Latitude, result.Longitude))
            .DistinctBy(city => city.FullName)
            .Take(MaxCities)
            .ToList();
    }

    private static T? Get<T>(T?[]? values, int index) where T : struct => index < values?.Length ? values[index] : null;

    private sealed record ForecastResponse(
        [property: JsonPropertyName("utc_offset_seconds")] int UtcOffsetSeconds,
        [property: JsonPropertyName("current")] CurrentData? Current,
        [property: JsonPropertyName("hourly")] HourlyData? Hourly,
        [property: JsonPropertyName("daily")] DailyData? Daily,
        [property: JsonPropertyName("minutely_15")] MinutelyData? Minutely);

    private sealed record CurrentData(
        [property: JsonPropertyName("temperature_2m")] double? Temperature,
        [property: JsonPropertyName("weather_code")] int? Code,
        [property: JsonPropertyName("is_day")] int IsDay);

    private sealed record HourlyData(
        [property: JsonPropertyName("temperature_2m")] double?[]? Temperature,
        [property: JsonPropertyName("weather_code")] int?[]? Code,
        [property: JsonPropertyName("is_day")] int?[]? IsDay)
    {
        [JsonPropertyName("time")]
        public long[] Time { get; init; } = [];
    }

    private sealed record DailyData(
        [property: JsonPropertyName("temperature_2m_max")] double?[]? Max,
        [property: JsonPropertyName("temperature_2m_min")] double?[]? Min)
    {
        [JsonPropertyName("time")]
        public long[] Time { get; init; } = [];
    }

    private sealed record MinutelyData(
        [property: JsonPropertyName("precipitation")] double?[]? Precipitation,
        [property: JsonPropertyName("weather_code")] int?[]? Code)
    {
        [JsonPropertyName("time")]
        public long[] Time { get; init; } = [];
    }

    private sealed record SearchResponse([property: JsonPropertyName("results")] CityResult[]? Results);

    private sealed record CityResult(
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("admin1")] string? Region,
        [property: JsonPropertyName("country")] string? Country,
        [property: JsonPropertyName("feature_code")] string? FeatureCode,
        [property: JsonPropertyName("latitude")] double Latitude,
        [property: JsonPropertyName("longitude")] double Longitude);
}
