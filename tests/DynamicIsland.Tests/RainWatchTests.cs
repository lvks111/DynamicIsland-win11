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
    public void Avisa_si_va_a_llover_en_la_proxima_hora(int minutes, int announced) =>
        Assert.Equal(announced, Update(at: 0, rainIn: minutes));

    [Fact]
    public void Avisa_una_sola_vez_por_episodio()
    {
        Assert.Equal(50, Update(at: 0, rainIn: 50));
        Assert.Null(Update(at: 30, rainIn: 20));
        Assert.Null(Update(at: 60, rainIn: 0, code: Rain));
        Assert.Null(Update(at: 90, rainIn: null));
    }

    [Fact]
    public void Si_la_lluvia_se_atrasa_un_poco_no_vuelve_a_avisar()
    {
        Update(at: 0, rainIn: 50);

        Assert.Null(Update(at: 30, rainIn: 90));
        Assert.Null(Update(at: 60, rainIn: 45));
    }

    [Fact]
    public void Una_pausa_corta_es_el_mismo_episodio()
    {
        Update(at: 0, rainIn: 0, code: Rain);

        Assert.Null(Update(at: 30, rainIn: 30));
    }

    [Fact]
    public void Cuando_deja_de_llover_el_proximo_episodio_se_avisa()
    {
        Update(at: 0, rainIn: 50);
        Update(at: 60, rainIn: 0, code: Rain);
        Update(at: 120, rainIn: null);

        Assert.Equal(30, Update(at: 150, rainIn: 30));
    }

    [Fact]
    public void Si_ya_esta_lloviendo_no_avisa()
    {
        Assert.Null(Update(at: 0, rainIn: 15, code: Rain));
        Assert.True(_watch.IsInEpisode);
    }

    [Fact]
    public void Lejos_todavia_no_avisa_pero_despues_si()
    {
        Assert.Null(Update(at: 0, rainIn: 80));
        Assert.Equal(50, Update(at: 30, rainIn: 50));
    }

    [Fact]
    public void La_nieve_y_la_lluvia_sin_agua_no_cuentan()
    {
        Assert.Null(_watch.Update(Report(0, Cloudy, new RainForecast(Start.AddMinutes(35), 0.4, Code: 73)), null));
        Assert.Null(_watch.Update(Report(0, Cloudy, new RainForecast(Start.AddMinutes(35), 0, Rain)), null));
    }

    [Fact]
    public void Tras_muchas_horas_apagado_empieza_de_cero()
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
