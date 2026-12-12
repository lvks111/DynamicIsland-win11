using System.Globalization;
using System.Text.Json;
using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class OpenMeteoClientTests
{
    // Respuestas reales, recortadas. La primera hora son las 23:00 en Santiago, y el segundo día empieza con la siguiente.
    private const string Forecast = """
        {"latitude":-33.427067,"longitude":-70.64276,"utc_offset_seconds":-10800,"timezone":"America/Santiago",
        "current":{"time":1797041700,"interval":900,"temperature_2m":16.8,"weather_code":53,"is_day":0},
        "minutely_15":{"time":[1797041700,1797042600,1797043500],"precipitation":[0.13,0.0,null],"weather_code":[53,3,3]},
        "hourly":{"time":[1797040800,1797044400,1797048000,1797051600],"temperature_2m":[16.7,16.8,null,16.5],
        "weather_code":[80,53,51,0],"is_day":[0,0,0,1]},
        "daily":{"time":[1796958000,1797044400],"temperature_2m_max":[24.8,21.4],"temperature_2m_min":[16.5,14.1]}}
        """;

    private const string Cities = """
        {"results":[
        {"id":3871336,"name":"Santiago de Chile","latitude":-33.45694,"longitude":-70.64827,"feature_code":"PPLC","country":"Chile","admin1":"Región Metropolitana"},
        {"id":2658798,"name":"Säntis","latitude":47.24943,"longitude":9.34324,"feature_code":"MT","country":"Suiza"},
        {"id":1,"name":"Santi","latitude":40.5,"longitude":15.1,"feature_code":"PPL","country":"Italia"}],
        "generationtime_ms":0.5}
        """;

    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1797041800);

    [Fact]
    public void Lee_el_clima_actual_en_la_hora_de_la_ciudad()
    {
        WeatherReport report = OpenMeteoClient.ParseForecast(Forecast, WeatherCity.Default, Now);

        Assert.Equal(16.8, report.Temperature);
        Assert.Equal(53, report.Code);
        Assert.False(report.IsDay);
        Assert.Equal(Now, report.UpdatedAt);
        Assert.Equal(TimeSpan.FromHours(-3), report.Hours[0].Time.Offset);
    }

    [Fact]
    public void Las_horas_sin_datos_se_saltan()
    {
        WeatherReport report = OpenMeteoClient.ParseForecast(Forecast, WeatherCity.Default, Now);

        Assert.Equal([16.7, 16.8, 16.5], report.Hours.Select(hour => hour.Temperature));
        Assert.Equal([0.13, 0], report.Rain.Select(slot => slot.Precipitation));
        Assert.True(report.Hours[^1].IsDay);
    }

    [Fact]
    public void Las_proximas_horas_no_incluyen_la_que_esta_corriendo()
    {
        WeatherReport report = OpenMeteoClient.ParseForecast(Forecast, WeatherCity.Default, Now);

        Assert.Equal(1797044400, report.GetNextHours(Now, 4).First().Time.ToUnixTimeSeconds());
        Assert.Single(report.GetNextHours(Now, 1));
    }

    [Fact]
    public void La_maxima_y_la_minima_son_las_del_dia_en_curso()
    {
        WeatherReport report = OpenMeteoClient.ParseForecast(Forecast, WeatherCity.Default, Now);
        DateTimeOffset midnight = DateTimeOffset.FromUnixTimeSeconds(1797044400);

        Assert.Equal(24.8, report.GetDay(Now)!.Max);
        Assert.Equal(14.1, report.GetDay(midnight)!.Min);
        Assert.Null(report.GetDay(midnight.AddDays(1)));
    }

    [Theory]
    [InlineData("""{"error":true,"reason":"Latitude must be in range"}""")]
    [InlineData("""{"current":{"temperature_2m":null,"weather_code":3,"is_day":1},"hourly":{"time":[]},"daily":{"time":[]}}""")]
    [InlineData("null")]
    [InlineData("<html>")]
    public void Una_respuesta_sin_lo_esperado_es_un_error(string json) =>
        Assert.Throws<JsonException>(() => OpenMeteoClient.ParseForecast(json, WeatherCity.Default, Now));

    [Fact]
    public void Las_sugerencias_son_solo_ciudades()
    {
        IReadOnlyList<WeatherCity> cities = OpenMeteoClient.ParseCities(Cities);

        Assert.Equal(["Santiago de Chile, Región Metropolitana, Chile", "Santi, Italia"], cities.Select(city => city.FullName));
        Assert.Equal(-33.45694, cities[0].Latitude);
    }

    [Fact]
    public void Sin_coincidencias_no_hay_sugerencias() =>
        Assert.Empty(OpenMeteoClient.ParseCities("""{"generationtime_ms":0.4}"""));

    [Fact]
    public void Las_direcciones_no_dependen_del_idioma()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("es-CL");

        try
        {
            Assert.Contains("latitude=-33.45694&longitude=-70.64827&", OpenMeteoClient.GetForecastUrl(WeatherCity.Default));
            Assert.Contains("name=Vi%C3%B1a%20del%20Mar&", OpenMeteoClient.GetSearchUrl(" Viña del Mar "));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
