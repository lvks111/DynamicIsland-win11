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
    public void Sin_iniciar_no_hace_ninguna_peticion()
    {
        _service.City = Other;
        _service.RefreshSoon();
        _clock.Advance(120 * Minute);

        Assert.Equal(0, _client.Requests);
    }

    [Fact]
    public void Actualiza_al_iniciar_y_cada_30_minutos()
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
    public void Sin_internet_reintenta_con_espera_creciente()
    {
        _client.IsOnline = false;
        _service.Start();

        // Al minuto, a los 5 y, desde ahí, cada 15.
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
    public void Al_recuperarse_la_espera_vuelve_a_empezar()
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
    public void Si_falla_conserva_el_ultimo_dato_y_lo_marca_atrasado()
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
    public void Al_volver_internet_actualiza_enseguida_y_una_sola_vez()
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
    public void Con_un_dato_reciente_no_consulta_de_nuevo_al_volver()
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
    public void Al_arrancar_muestra_lo_guardado_aunque_no_haya_internet()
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
    [InlineData("{ roto")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"Report":{"City":null,"Temperature":3}}""")]
    public void Un_archivo_danado_se_ignora(string content)
    {
        File.WriteAllText(_path, content);
        _client.IsOnline = false;

        _service.Start();

        Assert.Null(_service.Current);
    }

    [Fact]
    public void Al_cambiar_de_ciudad_olvida_la_anterior()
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
    public void Detenido_no_queda_nada_pendiente_y_descarta_la_respuesta_que_llegue()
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
    public void El_aviso_de_lluvia_no_se_repite_al_reabrir()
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
    public void El_clima_solo_se_ve_si_no_hay_nada_mas()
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

        // Nunca en la burbuja.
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

        /// <summary>Retiene las respuestas hasta que termine.</summary>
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
