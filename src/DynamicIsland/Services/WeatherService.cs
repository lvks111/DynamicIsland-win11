using System.Diagnostics;
using System.IO;
using System.Text.Json;
using DynamicIsland.Activities;
using DynamicIsland.Models;

namespace DynamicIsland.Services;

/// <summary>Where the weather that is shown comes from.</summary>
public interface IWeatherSource
{
    /// <summary>null while there is no data.</summary>
    WeatherReport? Current { get; }

    /// <summary>It couldn't be updated: the time of the data has to be shown.</summary>
    bool IsStale { get; }

    event Action? Changed;
}

/// <summary>
/// Keeps the weather of a city up to date. Between requests there is only a waiting timer.
/// Always use it from the UI thread.
/// </summary>
public sealed class WeatherService : IWeatherSource, IDisposable
{
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(30);

    /// <summary>If the computer wakes up or internet comes back, data newer than this is still good.</summary>
    private static readonly TimeSpan FreshTime = TimeSpan.FromMinutes(5);

    // The connection usually takes a moment to come back. It also merges several events in a row into a single request.
    private static readonly TimeSpan WakeDelay = TimeSpan.FromSeconds(3);

    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15)];

    private readonly IWeatherClient _client;
    private readonly string _cachePath;
    private readonly Scheduler _schedule;
    private readonly TimeProvider _time;
    private readonly RainWatch _rain = new();
    private WeatherCity _city = WeatherCity.Default;
    private Action? _cancelTimer;
    private CancellationTokenSource? _request;
    private int _failures;
    private bool _isRunning;

    public WeatherService(IWeatherClient client, string cachePath, Scheduler schedule, TimeProvider time)
    {
        _client = client;
        _cachePath = cachePath;
        _schedule = schedule;
        _time = time;
    }

    public WeatherReport? Current { get; private set; }

    public bool IsStale => Current is not null && (_failures > 0 || Age > RefreshInterval + FreshTime);

    /// <summary>Changing it forgets the weather of the previous one and requests that of the new one.</summary>
    public WeatherCity City
    {
        get => _city;
        set
        {
            if (value == _city)
                return;

            _city = value;

            if (!_isRunning)
                return;

            Stop();
            Start();
        }
    }

    public event Action? Changed;

    /// <summary>It is going to rain, in the given minutes.</summary>
    public event Action<int>? RainExpected;

    /// <summary>Data "from the future", because the clock of the computer was corrected, counts as old.</summary>
    private TimeSpan Age => Current is { } report && _time.GetUtcNow() >= report.UpdatedAt
        ? _time.GetUtcNow() - report.UpdatedAt
        : TimeSpan.MaxValue;

    /// <summary>Shows the last stored weather and updates it.</summary>
    public void Start()
    {
        _isRunning = true;
        LoadCache();

        if (Current is not null)
            Changed?.Invoke();

        // Opening the app twice in a row doesn't need another request.
        if (Age < FreshTime)
            Schedule(RefreshInterval - Age);
        else
            _ = RefreshAsync();
    }

    /// <summary>From here on there are no network requests. It can be started again.</summary>
    public void Stop()
    {
        _isRunning = false;
        _cancelTimer?.Invoke();
        _request?.Cancel();
        _request = null;
        _failures = 0;
        _rain.Restore(false);

        if (Current is null)
            return;

        Current = null;
        Changed?.Invoke();
    }

    /// <summary>The computer woke up or internet came back: updates without waiting for the next turn.</summary>
    public void RefreshSoon()
    {
        if (_isRunning && (_failures > 0 || Age > FreshTime))
            Schedule(WakeDelay);
    }

    public void Dispose() => Stop();

    /// <param name="failures">How many requests in a row failed.</param>
    public static TimeSpan GetRetryDelay(int failures) => RetryDelays[Math.Clamp(failures, 1, RetryDelays.Length) - 1];

    private void Schedule(TimeSpan delay)
    {
        _cancelTimer?.Invoke();
        _cancelTimer = _schedule(delay, () => _ = RefreshAsync());
    }

    private async Task RefreshAsync()
    {
        _cancelTimer?.Invoke();
        _request?.Cancel();

        // If another request replaces it, or the service stops, its result is discarded.
        var request = new CancellationTokenSource();
        _request = request;
        WeatherReport? report = null;

        try
        {
            report = await _client.GetForecastAsync(_city, request.Token);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Couldn't get the weather: {ex.Message}");
        }

        if (request != _request)
            return;

        if (report is null)
        {
            _failures++;
            Schedule(GetRetryDelay(_failures));
            Changed?.Invoke();
            return;
        }

        int? minutesToRain = _rain.Update(report, Current?.UpdatedAt);
        _failures = 0;
        Current = report;
        SaveCache();
        Schedule(RefreshInterval);
        Changed?.Invoke();

        if (minutesToRain is { } minutes)
            RainExpected?.Invoke(minutes);
    }

    private void LoadCache()
    {
        try
        {
            if (!File.Exists(_cachePath) || JsonSerializer.Deserialize<Cache>(File.ReadAllText(_cachePath)) is not { Report: { } report } cache)
                return;

            // From another city, or edited by hand.
            if (report.City != _city || report is not { Days: not null, Hours: not null, Rain: not null })
                return;

            Current = report;
            _rain.Restore(cache.IsRainAnnounced);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Couldn't read the stored weather: {ex.Message}");
        }
    }

    private void SaveCache()
    {
        try
        {
            SafeFile.Write(_cachePath, JsonSerializer.Serialize(new Cache(Current, _rain.IsInEpisode)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Couldn't store the weather: {ex.Message}");
        }
    }

    private sealed record Cache(WeatherReport? Report, bool IsRainAnnounced);
}
