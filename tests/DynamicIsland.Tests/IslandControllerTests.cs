using DynamicIsland.Activities;

namespace DynamicIsland.Tests;

public class IslandControllerTests
{
    private readonly FakeClock _clock = new();
    private readonly IslandController _controller;
    private readonly FakeActivity _music = new("music", priority: 100);
    private readonly FakeActivity _timer = new("timer", priority: 50);
    private readonly FakeActivity _test = new("test", priority: 10);
    private readonly FakeActivity _volume = new("volume", priority: 1, TimeSpan.FromSeconds(2));
    private readonly FakeActivity _battery = new("battery", priority: 5, TimeSpan.FromSeconds(3));

    public IslandControllerTests()
    {
        _controller = new IslandController(_clock.Schedule);

        foreach (FakeActivity activity in new[] { _test, _music, _volume, _timer, _battery })
            _controller.Add(activity);
    }

    [Fact]
    public void Sin_actividades_activas_esta_vacia()
    {
        AssertShowing(main: null, secondary: null);
    }

    [Fact]
    public void Una_sola_actividad_va_en_la_pildora_sin_burbuja()
    {
        _test.Set(true);

        AssertShowing(_test, null);
    }

    [Fact]
    public void Una_actividad_ya_activa_se_muestra_al_agregarla()
    {
        var active = new FakeActivity("otra", priority: 1);
        active.Set(true);

        _controller.Add(active);

        AssertShowing(active, null);
    }

    [Fact]
    public void La_de_mayor_prioridad_va_en_la_pildora_y_la_segunda_en_la_burbuja()
    {
        _test.Set(true);
        _music.Set(true);

        AssertShowing(_music, _test);
    }

    [Fact]
    public void Con_tres_activas_la_tercera_no_se_muestra()
    {
        _test.Set(true);
        _music.Set(true);
        _timer.Set(true);

        AssertShowing(_music, _timer);
    }

    [Fact]
    public void Al_terminar_la_principal_sube_la_de_la_burbuja()
    {
        _music.Set(true);
        _timer.Set(true);
        _test.Set(true);

        _music.Set(false);

        AssertShowing(_timer, _test);
    }

    [Fact]
    public void Una_temporal_cubre_la_pildora_y_al_expirar_vuelve_la_anterior()
    {
        _music.Set(true);

        _volume.Set(true);
        AssertShowing(_volume, null);

        _clock.Advance(1.9);
        AssertShowing(_volume, null);

        _clock.Advance(0.2);
        AssertShowing(_music, null);
    }

    [Fact]
    public void Bajo_una_temporal_se_sabe_que_actividad_espera()
    {
        _music.Set(true);

        _volume.Set(true);

        Assert.Equal(_volume, _controller.Main);
        Assert.Equal(_music, _controller.Underlying);
    }

    [Fact]
    public void Una_temporal_no_cambia_la_burbuja()
    {
        _music.Set(true);
        _test.Set(true);

        _volume.Set(true);

        AssertShowing(_volume, _test);
    }

    [Fact]
    public void Una_temporal_sin_nada_debajo_deja_la_pildora_vacia_al_expirar()
    {
        _volume.Set(true);
        _clock.Advance(2);

        AssertShowing(null, null);
    }

    [Fact]
    public void Si_la_temporal_se_repite_reinicia_su_duracion()
    {
        _music.Set(true);
        _volume.Set(true);
        _clock.Advance(1.5);

        _volume.Set(true);
        _clock.Advance(1.5);
        AssertShowing(_volume, null);

        _clock.Advance(0.5);
        AssertShowing(_music, null);
    }

    [Fact]
    public void Si_la_temporal_se_desactiva_antes_se_retira_de_inmediato()
    {
        _music.Set(true);
        _volume.Set(true);

        _volume.Set(false);

        AssertShowing(_music, null);
    }

    [Fact]
    public void Entre_dos_temporales_manda_la_de_mayor_prioridad()
    {
        _battery.Set(true);
        _volume.Set(true);
        AssertShowing(_battery, null);

        _battery.Set(false);
        AssertShowing(_volume, null);
    }

    [Fact]
    public void Avisa_cuando_expira_una_temporal()
    {
        _volume.Set(true);
        int changes = 0;
        _controller.Changed += (_, _) => changes++;

        _clock.Advance(2);

        Assert.Equal(1, changes);
    }

    private void AssertShowing(IIslandActivity? main, IIslandActivity? secondary)
    {
        Assert.Equal(main?.Id, _controller.Main?.Id);
        Assert.Equal(secondary?.Id, _controller.Secondary?.Id);
    }
}
