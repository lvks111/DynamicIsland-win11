using System.Windows;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class FullscreenTests
{
    private const string Main = @"\\.\DISPLAY1";
    private const string Second = @"\\.\DISPLAY2";
    private const int AcceptsNotifications = 5;

    private static readonly Rect MainBounds = new(0, 0, 1920, 1080);
    private static readonly Rect SecondBounds = new(1920, 0, 2560, 1440);

    [Fact]
    public void Una_ventana_que_cubre_el_monitor_es_pantalla_completa()
    {
        Assert.True(IsFullscreen(Window(MainBounds)));
    }

    [Fact]
    public void Una_ventana_que_se_pasa_del_monitor_tambien_cuenta()
    {
        Assert.True(IsFullscreen(Window(new Rect(-2, -2, 1924, 1084))));
    }

    [Fact]
    public void Cubrir_solo_el_area_de_trabajo_no_cuenta()
    {
        Assert.False(IsFullscreen(Window(new Rect(0, 0, 1920, 1032))));
    }

    [Fact]
    public void Una_maximizada_con_barra_de_titulo_no_cuenta_aunque_cubra_el_monitor()
    {
        // Con la barra de tareas oculta, sus bordes invisibles se salen del monitor por todos lados.
        Assert.False(IsFullscreen(Window(new Rect(-8, -8, 1936, 1096)) with { IsMaximizedWithCaption = true }));
    }

    [Theory]
    [InlineData("Progman")]
    [InlineData("WorkerW")]
    [InlineData("Shell_TrayWnd")]
    [InlineData("Shell_SecondaryTrayWnd")]
    public void El_escritorio_y_la_barra_de_tareas_no_cuentan(string className)
    {
        Assert.False(IsFullscreen(Window(MainBounds) with { ClassName = className }));
    }

    [Fact]
    public void En_otro_monitor_no_importa()
    {
        var other = Window(SecondBounds) with { MonitorDevice = Second, MonitorBounds = SecondBounds };

        Assert.False(IsFullscreen(other));
        Assert.True(ScreenRules.IsFullscreen(other, Second, AcceptsNotifications));
    }

    [Theory]
    [InlineData(ScreenRules.QunsRunningD3DFullScreen)]
    [InlineData(ScreenRules.QunsPresentationMode)]
    public void Juegos_exclusivos_y_presentaciones_cuentan_aunque_no_cubran(int state)
    {
        Assert.True(ScreenRules.IsFullscreen(Window(new Rect(100, 100, 800, 600)), Main, state));
    }

    [Fact]
    public void El_estado_de_Windows_no_cuenta_en_el_escritorio_ni_en_otro_monitor()
    {
        int state = ScreenRules.QunsRunningD3DFullScreen;

        Assert.False(ScreenRules.IsFullscreen(Window(MainBounds) with { ClassName = "Progman" }, Main, state));
        Assert.False(ScreenRules.IsFullscreen(Window(MainBounds) with { MonitorDevice = Second }, Main, state));
    }

    [Fact]
    public void Sin_ventana_activa_no_hay_pantalla_completa()
    {
        Assert.False(ScreenRules.IsFullscreen(null, Main, AcceptsNotifications));
    }

    [Theory]
    [InlineData(FullscreenMode.OnlyAlerts, false, false, true)]
    [InlineData(FullscreenMode.HideAlways, false, false, true)]
    [InlineData(FullscreenMode.OnlyAlerts, true, false, false)]
    [InlineData(FullscreenMode.OnlyAlerts, true, true, true)]
    [InlineData(FullscreenMode.HideAlways, true, true, false)]
    [InlineData(FullscreenMode.ShowAlways, true, false, true)]
    public void Se_muestra_segun_el_modo(FullscreenMode mode, bool isFullscreen, bool hasAlert, bool expected)
    {
        Assert.Equal(expected, ScreenRules.ShouldShow(mode, isFullscreen, hasAlert));
    }

    private static bool IsFullscreen(ForegroundInfo window) =>
        ScreenRules.IsFullscreen(window, Main, AcceptsNotifications);

    private static ForegroundInfo Window(Rect bounds) =>
        new("Chrome_WidgetWin_1", bounds, Main, MainBounds, IsMaximizedWithCaption: false);
}
