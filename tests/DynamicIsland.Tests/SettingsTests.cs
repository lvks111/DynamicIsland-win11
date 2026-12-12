using System.IO;
using System.Text.Json.Nodes;
using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public sealed class SettingsTests : IDisposable
{
    // Tal como lo escribe la 0.2.0.
    private const string Version1 = """
        {
          "StartWithWindows": true,
          "FullscreenMode": "HideAlways",
          "ShelfRemoveAfterDrag": false,
          "MonitorMode": "Fixed",
          "MonitorDevice": "\\\\.\\DISPLAY2"
        }
        """;

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"di-settings-{Guid.NewGuid():N}.json");
    private readonly FakeClock _clock = new();

    [Fact]
    public void Sin_archivo_usa_los_valores_por_defecto()
    {
        AppSettings settings = new SettingsService(_path).Current;

        Assert.Equal(FullscreenMode.OnlyAlerts, settings.FullscreenMode);
        Assert.Equal(MonitorMode.Primary, settings.MonitorMode);
        Assert.False(File.Exists(_path));
    }

    [Fact]
    public void Guarda_los_modos_por_nombre_y_los_vuelve_a_leer()
    {
        new SettingsService(_path).Update(settings =>
        {
            settings.FullscreenMode = FullscreenMode.HideAlways;
            settings.MonitorMode = MonitorMode.Fixed;
            settings.MonitorDevice = @"\\.\DISPLAY2";
            settings.Bounce = IslandBounce.Strong;
            settings.IslandSize = 115;
        });

        Assert.Contains("\"HideAlways\"", File.ReadAllText(_path));

        AppSettings loaded = new SettingsService(_path).Current;
        Assert.Equal(FullscreenMode.HideAlways, loaded.FullscreenMode);
        Assert.Equal(MonitorMode.Fixed, loaded.MonitorMode);
        Assert.Equal(@"\\.\DISPLAY2", loaded.MonitorDevice);
        Assert.Equal(IslandBounce.Strong, loaded.Bounce);
        Assert.Equal(115, loaded.IslandSize);
    }

    [Fact]
    public void Migra_un_archivo_sin_version_sin_perder_nada()
    {
        File.WriteAllText(_path, Version1);

        AppSettings settings = new SettingsService(_path).Current;

        Assert.True(settings.StartWithWindows);
        Assert.Equal(FullscreenMode.HideAlways, settings.FullscreenMode);
        Assert.False(settings.ShelfRemoveAfterDrag);
        Assert.Equal(MonitorMode.Fixed, settings.MonitorMode);
        Assert.Equal(@"\\.\DISPLAY2", settings.MonitorDevice);

        // Lo nuevo empieza igual a como se comportaba antes.
        Assert.Equal(IslandAppearance.Default, IslandAppearance.From(settings));
        Assert.Equal(IslandMetrics.ExpandDelay.TotalMilliseconds, settings.ExpandDelay);
        Assert.Equal(IslandMetrics.CollapseDelay.TotalMilliseconds, settings.CollapseDelay);
        Assert.True(settings is
        {
            MusicEnabled: true, VolumeEnabled: true, MicrophoneEnabled: true,
            HeadphonesEnabled: true, ShelfEnabled: true, TimersEnabled: true,
        });
    }

    [Fact]
    public void Al_migrar_deja_el_archivo_en_la_version_actual_con_sus_valores()
    {
        File.WriteAllText(_path, Version1);

        _ = new SettingsService(_path);

        var file = JsonNode.Parse(File.ReadAllText(_path))!.AsObject();
        Assert.Equal(SettingsFile.CurrentVersion, (int)file["SchemaVersion"]!);

        foreach ((string name, JsonNode? value) in JsonNode.Parse(Version1)!.AsObject())
            Assert.True(JsonNode.DeepEquals(value, file[name]), name);
    }

    [Fact]
    public void Un_archivo_actual_no_se_migra()
    {
        SettingsFile.Read(SettingsFile.Write(new AppSettings()), out bool isMigrated);

        Assert.False(isMigrated);
    }

    [Fact]
    public void Conserva_la_version_y_lo_que_no_conoce_de_una_version_mas_nueva()
    {
        AppSettings settings = SettingsFile.Read("""{ "SchemaVersion": 9, "IslandSize": 90, "Futuro": [1, 2] }""", out bool isMigrated);
        var file = JsonNode.Parse(SettingsFile.Write(settings))!;

        Assert.False(isMigrated);
        Assert.Equal(90, settings.IslandSize);
        Assert.Equal(9, (int)file["SchemaVersion"]!);
        Assert.Equal(2, (int)file["Futuro"]![1]!);
    }

    [Theory]
    [InlineData("\"Inventado\"")]
    [InlineData("99")]
    [InlineData("null")]
    public void Un_valor_que_no_se_entiende_vuelve_al_valor_por_defecto_sin_arrastrar_a_los_demas(string mode)
    {
        File.WriteAllText(_path, $$"""{ "SchemaVersion": "dos", "FullscreenMode": {{mode}}, "StartWithWindows": true }""");

        AppSettings settings = new SettingsService(_path).Current;

        Assert.Equal(FullscreenMode.OnlyAlerts, settings.FullscreenMode);
        Assert.True(settings.StartWithWindows);
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{ \"IslandSize\": ")]
    [InlineData("{ \"IslandSize\": 90, \"IslandSize\": 95 }")]
    public void Un_archivo_danado_no_impide_abrir(string content)
    {
        File.WriteAllText(_path, content);

        Assert.InRange(new SettingsService(_path).Current.IslandSize, 80, 130);
    }

    [Fact]
    public void Lleva_los_numeros_a_su_rango()
    {
        AppSettings settings = SettingsFile.Read(
            """{ "IslandSize": 900, "TopMargin": -5, "ExpandDelay": 9999, "CollapseDelay": 0, "VolumeStep": 0 }""", out _);

        Assert.Equal((130, 0, 300, 100, 1),
            (settings.IslandSize, settings.TopMargin, settings.ExpandDelay, settings.CollapseDelay, settings.VolumeStep));
    }

    [Fact]
    public void Avisa_al_instante_pero_guarda_una_sola_vez_cuando_el_valor_se_queda_quieto()
    {
        var service = new SettingsService(_path, _clock.Schedule);
        int changes = 0;
        service.Changed += () => changes++;

        for (int size = 101; size <= 110; size++)
        {
            service.Update(settings => settings.IslandSize = size);
            _clock.Advance(0.1);
        }

        Assert.Equal(10, changes);
        Assert.False(File.Exists(_path));
        Assert.Equal(1, _clock.PendingCount);

        _clock.Advance(0.5);
        Assert.Equal(110, new SettingsService(_path).Current.IslandSize);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void Al_cerrar_guarda_lo_que_estaba_esperando()
    {
        var service = new SettingsService(_path, _clock.Schedule);
        service.Update(settings => settings.TopMargin = 12);

        service.Flush();

        Assert.Equal(12, new SettingsService(_path).Current.TopMargin);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void Si_Windows_no_permite_el_inicio_automatico_el_ajuste_vuelve_a_como_estaba()
    {
        var service = new SettingsService(_path, setStartup: _ => false);

        service.Update(settings => settings.StartWithWindows = true);

        Assert.False(service.Current.StartWithWindows);
    }

    [Fact]
    public void Guarda_la_ciudad_del_clima_y_la_vuelve_a_leer()
    {
        var city = new WeatherCity("Viña del Mar", "Valparaíso", "Chile", -33.02457, -71.55183);
        new SettingsService(_path).Update(settings => settings.WeatherCity = city);

        Assert.Equal(city, new SettingsService(_path).Current.WeatherCity);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"Lima\"")]
    [InlineData("{}")]
    [InlineData("""{ "Name": "Lima", "Latitude": 912, "Longitude": 0 }""")]
    public void Una_ciudad_que_no_se_entiende_vuelve_a_la_inicial(string city)
    {
        File.WriteAllText(_path, $$"""{ "SchemaVersion": 2, "IslandSize": 115, "WeatherCity": {{city}} }""");

        AppSettings settings = new SettingsService(_path).Current;

        Assert.Equal(WeatherCity.Default, settings.WeatherCity);
        Assert.Equal(115, settings.IslandSize);
    }

    [Fact]
    public void Restaurar_vuelve_todo_a_los_valores_por_defecto_en_el_mismo_objeto()
    {
        File.WriteAllText(_path, Version1);
        var startup = new List<bool>();
        var service = new SettingsService(_path, setStartup: isEnabled =>
        {
            startup.Add(isEnabled);
            return true;
        });
        AppSettings current = service.Current;
        service.Update(settings => settings.MusicEnabled = false);

        service.Update(settings => settings.Reset());

        Assert.Same(current, service.Current);
        Assert.Equal(SettingsFile.Write(new AppSettings()), SettingsFile.Write(service.Current));
        Assert.Equal([false], startup);
    }

    public void Dispose() => File.Delete(_path);
}
