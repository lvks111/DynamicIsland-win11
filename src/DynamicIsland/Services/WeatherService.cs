using System.Diagnostics;
using System.IO;
using System.Text.Json;
using DynamicIsland.Activities;
using DynamicIsland.Models;

namespace DynamicIsland.Services;

/// <summary>De dónde sale el clima que se muestra.</summary>
public interface IWeatherSource
{
    /// <summary>null mientras no haya datos.</summary>
    WeatherReport? Current { get; }

    /// <summary>No se ha podido actualizar: hay que mostrar de qué hora es.</summary>
    bool IsStale { get; }

    event Action? Changed;
}

/// <summary>
/// Mantiene al día el clima de una ciudad. Entre consultas solo queda un timer esperando.
/// Debe usarse siempre desde el hilo de la interfaz.
/// </summary>
public sealed class WeatherService : IWeatherSource, IDisposable
{
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(30);

    /// <summary>Si el equipo despierta o vuelve internet, un dato más nuevo que esto todavía sirve.</summary>
    private static readonly TimeSpan FreshTime = TimeSpan.FromMinutes(5);

    // Al volver, la conexión suele tardar un momento. También junta varios avisos seguidos en una sola consulta.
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

    /// <summary>Al cambiarla, olvida el clima de la anterior y consulta el de la nueva.</summary>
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

    /// <summary>Va a llover, en los minutos indicados.</summary>
    public event Action<int>? RainExpected;

    /// <summary>Un dato "del futuro", porque se corrigió el reloj del equipo, cuenta como viejo.</summary>
    private TimeSpan Age => Current is { } report && _time.GetUtcNow() >= report.UpdatedAt
        ? _time.GetUtcNow() - report.UpdatedAt
        : TimeSpan.MaxValue;

    /// <summary>Muestra lo último que se guardó y lo actualiza.</summary>
    public void Start()
    {
        _isRunning = true;
        LoadCache();

        if (Current is not null)
            Changed?.Invoke();

        // Al abrir la app dos veces seguidas no hace falta consultar de nuevo.
        if (Age < FreshTime)
            Schedule(RefreshInterval - Age);
        else
            _ = RefreshAsync();
    }

    /// <summary>Desde aquí no hay peticiones de red. Se puede volver a iniciar.</summary>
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

    /// <summary>El equipo despertó o volvió internet: actualiza sin esperar el próximo turno.</summary>
    public void RefreshSoon()
    {
        if (_isRunning && (_failures > 0 || Age > FreshTime))
            Schedule(WakeDelay);
    }

    public void Dispose() => Stop();

    /// <param name="failures">Cuántas consultas seguidas fallaron.</param>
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

        // Si otra consulta la reemplaza, o se detiene, su resultado se descarta.
        var request = new CancellationTokenSource();
        _request = request;
        WeatherReport? report = null;

        try
        {
            report = await _client.GetForecastAsync(_city, request.Token);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"No se pudo consultar el clima: {ex.Message}");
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

            // De otra ciudad, o editado a mano.
            if (report.City != _city || report is not { Days: not null, Hours: not null, Rain: not null })
                return;

            Current = report;
            _rain.Restore(cache.IsRainAnnounced);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"No se pudo leer el clima guardado: {ex.Message}");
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
            Debug.WriteLine($"No se pudo guardar el clima: {ex.Message}");
        }
    }

    private sealed record Cache(WeatherReport? Report, bool IsRainAnnounced);
}
