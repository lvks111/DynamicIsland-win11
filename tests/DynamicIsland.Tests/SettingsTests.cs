using System.IO;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"di-settings-{Guid.NewGuid():N}.json");

    [Fact]
    public void Sin_archivo_usa_los_valores_por_defecto()
    {
        AppSettings settings = new SettingsService(_path).Current;

        Assert.Equal(FullscreenMode.OnlyAlerts, settings.FullscreenMode);
        Assert.Equal(MonitorMode.Primary, settings.MonitorMode);
    }

    [Fact]
    public void Guarda_los_modos_por_nombre_y_los_vuelve_a_leer()
    {
        var service = new SettingsService(_path);
        service.Current.FullscreenMode = FullscreenMode.HideAlways;
        service.Current.MonitorMode = MonitorMode.Fixed;
        service.Current.MonitorDevice = @"\\.\DISPLAY2";
        service.Save();

        Assert.Contains("\"HideAlways\"", File.ReadAllText(_path));

        AppSettings loaded = new SettingsService(_path).Current;
        Assert.Equal(FullscreenMode.HideAlways, loaded.FullscreenMode);
        Assert.Equal(MonitorMode.Fixed, loaded.MonitorMode);
        Assert.Equal(@"\\.\DISPLAY2", loaded.MonitorDevice);
    }

    [Fact]
    public void Un_modo_desconocido_vuelve_a_los_valores_por_defecto()
    {
        File.WriteAllText(_path, """{ "FullscreenMode": "Inventado" }""");

        Assert.Equal(FullscreenMode.OnlyAlerts, new SettingsService(_path).Current.FullscreenMode);
    }

    public void Dispose() => File.Delete(_path);
}
