using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class WeatherCodeTests
{
    // Todos los que documenta Open-Meteo.
    [Theory]
    [InlineData(0, WeatherKind.Clear, "Despejado")]
    [InlineData(1, WeatherKind.Clear, "Mayormente despejado")]
    [InlineData(2, WeatherKind.PartlyCloudy, "Parcialmente nublado")]
    [InlineData(3, WeatherKind.Cloudy, "Nublado")]
    [InlineData(45, WeatherKind.Fog, "Niebla")]
    [InlineData(48, WeatherKind.Fog, "Niebla con escarcha")]
    [InlineData(51, WeatherKind.Rain, "Llovizna ligera")]
    [InlineData(53, WeatherKind.Rain, "Llovizna")]
    [InlineData(55, WeatherKind.Rain, "Llovizna intensa")]
    [InlineData(56, WeatherKind.Rain, "Llovizna helada")]
    [InlineData(57, WeatherKind.Rain, "Llovizna helada")]
    [InlineData(61, WeatherKind.Rain, "Lluvia ligera")]
    [InlineData(63, WeatherKind.Rain, "Lluvia")]
    [InlineData(65, WeatherKind.Rain, "Lluvia intensa")]
    [InlineData(66, WeatherKind.Rain, "Lluvia helada")]
    [InlineData(67, WeatherKind.Rain, "Lluvia helada")]
    [InlineData(71, WeatherKind.Snow, "Nieve ligera")]
    [InlineData(73, WeatherKind.Snow, "Nieve")]
    [InlineData(75, WeatherKind.Snow, "Nieve intensa")]
    [InlineData(77, WeatherKind.Snow, "Nieve granulada")]
    [InlineData(80, WeatherKind.Rain, "Chubascos ligeros")]
    [InlineData(81, WeatherKind.Rain, "Chubascos")]
    [InlineData(82, WeatherKind.Rain, "Chubascos fuertes")]
    [InlineData(85, WeatherKind.Snow, "Chubascos de nieve")]
    [InlineData(86, WeatherKind.Snow, "Nevadas fuertes")]
    [InlineData(95, WeatherKind.Storm, "Tormenta")]
    [InlineData(96, WeatherKind.Storm, "Tormenta con granizo")]
    [InlineData(99, WeatherKind.Storm, "Tormenta con granizo")]
    public void Cada_codigo_tiene_su_icono_y_su_descripcion(int code, WeatherKind kind, string description)
    {
        Assert.Equal(kind, WeatherCode.GetKind(code));
        Assert.Equal(description, WeatherCode.GetDescription(code));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(42)]
    [InlineData(100)]
    public void Un_codigo_desconocido_se_muestra_como_nube_sin_descripcion(int code)
    {
        Assert.Equal(WeatherKind.Cloudy, WeatherCode.GetKind(code));
        Assert.Equal("", WeatherCode.GetDescription(code));
    }

    [Theory]
    [InlineData(61, true)]
    [InlineData(95, true)]
    [InlineData(3, false)]
    [InlineData(73, false)]
    public void La_tormenta_es_lluvia_y_la_nieve_no(int code, bool isRain) => Assert.Equal(isRain, WeatherCode.IsRain(code));

    [Theory]
    [InlineData(23.5, "24°")]
    [InlineData(-0.4, "0°")]
    [InlineData(-3.6, "-4°")]
    public void La_temperatura_se_redondea(double value, string expected) => Assert.Equal(expected, WeatherFormat.Temperature(value));

    [Fact]
    public void Un_dato_atrasado_muestra_su_hora_o_su_dia()
    {
        var updatedAt = new DateTimeOffset(2026, 12, 9, 14, 30, 0, TimeSpan.Zero);

        Assert.Equal("a las 14:30", WeatherFormat.Age(updatedAt, updatedAt.AddHours(3)));
        Assert.Equal("el 9/12", WeatherFormat.Age(updatedAt, updatedAt.AddDays(1)));
    }
}
