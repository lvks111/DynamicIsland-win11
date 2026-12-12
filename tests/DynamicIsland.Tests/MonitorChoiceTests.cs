using System.Windows;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class MonitorChoiceTests
{
    private static readonly MonitorInfo Main = new(@"\\.\DISPLAY1", new Rect(0, 0, 1920, 1080), IsPrimary: true);
    private static readonly MonitorInfo Second = new(@"\\.\DISPLAY2", new Rect(1920, 0, 2560, 1440), IsPrimary: false);
    private static readonly MonitorInfo Third = new(@"\\.\DISPLAY3", new Rect(-1280, 0, 1280, 1024), IsPrimary: false);

    private static readonly MonitorInfo[] All = [Main, Second, Third];

    [Fact]
    public void Por_defecto_va_en_el_principal()
    {
        Assert.Same(Main, Choose(MonitorMode.Primary, foreground: Second.Device));
    }

    [Fact]
    public void El_principal_no_tiene_que_ser_el_primero()
    {
        MonitorInfo[] monitors = [Second, Third, Main];

        Assert.Same(Main, ScreenRules.ChooseMonitor(MonitorMode.Primary, null, monitors, null, null));
    }

    [Fact]
    public void Fijo_va_en_el_elegido()
    {
        Assert.Same(Third, Choose(MonitorMode.Fixed, fixedDevice: Third.Device));
    }

    [Fact]
    public void Si_el_elegido_se_desconecta_va_al_principal_y_regresa_al_reconectarlo()
    {
        Assert.Same(Main, ScreenRules.ChooseMonitor(MonitorMode.Fixed, Second.Device, [Main, Third], null, Second.Device));
        Assert.Same(Second, ScreenRules.ChooseMonitor(MonitorMode.Fixed, Second.Device, All, null, Main.Device));
    }

    [Fact]
    public void Siguiendo_la_ventana_activa_va_a_su_monitor()
    {
        Assert.Same(Second, Choose(MonitorMode.FollowActiveWindow, foreground: Second.Device, current: Main.Device));
    }

    [Fact]
    public void Siguiendo_sin_ventana_activa_se_queda_donde_esta()
    {
        Assert.Same(Third, Choose(MonitorMode.FollowActiveWindow, foreground: null, current: Third.Device));
    }

    [Fact]
    public void Siguiendo_con_todo_desconocido_va_al_principal()
    {
        Assert.Same(Main, Choose(MonitorMode.FollowActiveWindow, foreground: @"\\.\DISPLAY9", current: @"\\.\DISPLAY8"));
    }

    [Fact]
    public void Sin_monitores_no_elige_ninguno()
    {
        Assert.Null(ScreenRules.ChooseMonitor(MonitorMode.Primary, null, [], null, null));
    }

    [Fact]
    public void El_nombre_usa_el_numero_de_Windows_y_la_resolucion()
    {
        Assert.Equal("Monitor 2 — 2560x1440", Second.Name);
    }

    private static MonitorInfo? Choose(MonitorMode mode, string? fixedDevice = null, string? foreground = null, string? current = null) =>
        ScreenRules.ChooseMonitor(mode, fixedDevice, All, foreground, current);
}

public class MonitorOptionTests
{
    private static readonly MonitorInfo[] Monitors =
    [
        new(@"\\.\DISPLAY1", new Rect(0, 0, 1920, 1080), true),
        new(@"\\.\DISPLAY2", new Rect(1920, 0, 2560, 1440), false),
    ];

    [Theory]
    [InlineData(MonitorMode.Primary, null, 0, 4)]
    [InlineData(MonitorMode.Fixed, @"\\.\DISPLAY2", 2, 4)]
    [InlineData(MonitorMode.FollowActiveWindow, @"\\.\DISPLAY2", 3, 4)]
    [InlineData(MonitorMode.Fixed, @"\\.\DISPLAY7", 3, 5)]
    public void Siempre_hay_una_opcion_elegida(MonitorMode mode, string? device, int chosen, int count)
    {
        var settings = new AppSettings { MonitorMode = mode, MonitorDevice = device };

        IReadOnlyList<MonitorOption> options = MonitorOption.List(settings, Monitors);

        Assert.Equal(count, options.Count);
        Assert.Equal(options[chosen], Assert.Single(options, option => option.IsChosen));
    }

    [Fact]
    public void Al_elegir_otro_modo_recuerda_el_monitor_fijo()
    {
        var settings = new AppSettings { MonitorMode = MonitorMode.Fixed, MonitorDevice = @"\\.\DISPLAY2" };

        MonitorOption.List(settings, Monitors)[0].ApplyTo(settings);

        Assert.Equal((MonitorMode.Primary, @"\\.\DISPLAY2"), (settings.MonitorMode, settings.MonitorDevice));
    }
}
