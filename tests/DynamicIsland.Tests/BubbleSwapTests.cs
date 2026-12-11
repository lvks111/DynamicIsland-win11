using DynamicIsland.Activities;

namespace DynamicIsland.Tests;

public class BubbleSwapTests
{
    private readonly FakeClock _clock = new();
    private readonly IslandController _controller;
    private readonly FakeActivity _music = new("music", priority: 100);
    private readonly FakeActivity _timer = new("timer", priority: 50);
    private readonly FakeActivity _stopwatch = new("stopwatch", priority: 40);
    private readonly FakeActivity _volume = new("volume", priority: 1000, TimeSpan.FromSeconds(2));
    private readonly FakeActivity _launcher = new("launcher", priority: 1500, isAlwaysExpanded: true);

    public BubbleSwapTests()
    {
        _controller = new IslandController(_clock.Schedule);

        foreach (FakeActivity activity in new[] { _music, _timer, _stopwatch, _volume, _launcher })
            _controller.Add(activity);

        _music.Set(true);
        _timer.Set(true);
    }

    [Fact]
    public void Al_mirar_la_burbuja_se_intercambia_y_al_salir_vuelve()
    {
        _controller.Peek();
        AssertShowing(_timer, _music);

        _controller.EndPeek();
        AssertShowing(_music, _timer);
    }

    [Fact]
    public void Mirar_sin_burbuja_no_hace_nada()
    {
        _timer.Set(false);

        _controller.Peek();
        _controller.Swap();

        AssertShowing(_music, null);

        _timer.Set(true);
        AssertShowing(_music, _timer);
    }

    [Fact]
    public void Un_clic_la_deja_fija_aunque_el_mouse_salga()
    {
        _controller.Peek();
        _controller.PinPeeked();
        _controller.EndPeek();

        AssertShowing(_timer, _music);
    }

    [Fact]
    public void Un_segundo_clic_la_devuelve()
    {
        _controller.Swap();
        AssertShowing(_timer, _music);

        _controller.Swap();
        AssertShowing(_music, _timer);
    }

    [Fact]
    public void Con_una_fija_se_puede_mirar_la_otra()
    {
        _controller.Swap();

        _controller.Peek();
        AssertShowing(_music, _timer);

        _controller.EndPeek();
        AssertShowing(_timer, _music);
    }

    [Fact]
    public void Un_clic_al_mirar_la_otra_deshace_la_fija()
    {
        _controller.Swap();
        _controller.Peek();
        _controller.PinPeeked();
        _controller.EndPeek();

        AssertShowing(_music, _timer);
    }

    [Fact]
    public void Un_clic_en_la_nueva_burbuja_mientras_mira_la_devuelve()
    {
        _controller.Peek();
        _controller.PinPeeked();
        _controller.Swap();

        AssertShowing(_music, _timer);
    }

    [Fact]
    public void Otra_cancion_recupera_la_pildora()
    {
        _controller.Swap();
        _music.Reclaim();

        AssertShowing(_music, _timer);
    }

    [Fact]
    public void Otra_cancion_no_interrumpe_mientras_se_mira()
    {
        _controller.Peek();
        _music.Reclaim();
        AssertShowing(_timer, _music);

        _controller.EndPeek();
        AssertShowing(_music, _timer);
    }

    [Fact]
    public void Un_cambio_cualquiera_no_recupera_la_pildora()
    {
        _controller.Swap();
        _music.Set(true);

        AssertShowing(_timer, _music);
    }

    [Fact]
    public void Si_la_fija_termina_la_otra_vuelve()
    {
        _controller.Swap();
        _timer.Set(false);
        AssertShowing(_music, null);

        // Y no queda recordada para la próxima vez.
        _timer.Set(true);
        AssertShowing(_music, _timer);
    }

    [Fact]
    public void Si_la_otra_termina_y_vuelve_recupera_la_pildora()
    {
        _controller.Swap();
        _music.Set(false);
        AssertShowing(_timer, null);

        _music.Set(true);
        AssertShowing(_music, _timer);
    }

    [Fact]
    public void Si_termina_mientras_se_mira_la_otra_vuelve()
    {
        _controller.Peek();
        _timer.Set(false);

        AssertShowing(_music, null);
    }

    [Fact]
    public void Una_temporal_cubre_la_pildora_intercambiada()
    {
        _controller.Swap();
        _volume.Set(true);

        AssertShowing(_volume, _music);
        Assert.Same(_timer, _controller.Underlying);

        _clock.Advance(2);
        AssertShowing(_timer, _music);
    }

    [Fact]
    public void El_lanzador_no_se_va_a_la_burbuja()
    {
        _controller.Swap();
        _launcher.Set(true);
        Assert.Same(_launcher, _controller.Main);

        _music.Set(false);
        Assert.Same(_launcher, _controller.Main);

        _launcher.Set(false);
        AssertShowing(_timer, null);
    }

    [Fact]
    public void Cerrar_el_lanzador_conserva_la_fija()
    {
        _controller.Swap();
        _launcher.Set(true);
        _launcher.Set(false);

        AssertShowing(_timer, _music);
    }

    [Fact]
    public void Se_puede_traer_una_que_no_estaba_ni_en_la_burbuja()
    {
        _stopwatch.Set(true);

        _controller.Peek(_stopwatch);
        AssertShowing(_stopwatch, _music);

        _controller.EndPeek();
        AssertShowing(_music, _timer);
    }

    [Fact]
    public void Lo_que_ocupa_la_isla_entera_espera_para_mostrar_la_pedida()
    {
        _launcher.Set(true);

        _controller.Peek(_timer);
        Assert.Same(_launcher, _controller.Main);

        _launcher.Set(false);
        AssertShowing(_timer, _music);
    }

    private void AssertShowing(IIslandActivity? main, IIslandActivity? secondary)
    {
        Assert.Same(main, _controller.Main);
        Assert.Same(secondary, _controller.Secondary);
    }
}
