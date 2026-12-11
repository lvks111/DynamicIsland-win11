using DynamicIsland.Activities;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class IslandTimersTests
{
    private readonly FakeClock _clock = new();
    private readonly FakeSound _sound = new();
    private readonly FakeActivity _music = new("music", priority: 100);
    private readonly FakeActivity _volume = new("volume", priority: 1000, TimeSpan.FromSeconds(1.5));
    private readonly StopwatchActivity _stopwatch;
    private readonly TimerActivity _timer;
    private readonly TimerAlertActivity _alert;
    private readonly LauncherActivity _launcher;
    private readonly IslandController _controller;

    public IslandTimersTests()
    {
        _stopwatch = new StopwatchActivity(_clock, _clock.Schedule);
        _timer = new TimerActivity(_clock, _clock.Schedule);
        _alert = new TimerAlertActivity(_timer, _sound, _clock.Schedule);
        _launcher = new LauncherActivity(_stopwatch, _timer);

        _controller = new IslandController(_clock.Schedule);

        foreach (IIslandActivity activity in new IIslandActivity[] { _music, _volume, _stopwatch, _timer, _alert, _launcher })
            _controller.Add(activity);
    }

    [Fact]
    public void Sin_musica_el_temporizador_va_en_la_pildora_y_el_cronometro_en_la_burbuja()
    {
        _stopwatch.Start();
        _timer.Start(TimeSpan.FromMinutes(1));

        AssertShowing(_timer, _stopwatch);
    }

    [Fact]
    public void Con_musica_el_cronometro_va_en_la_burbuja()
    {
        _stopwatch.Start();
        _music.Set(true);

        AssertShowing(_music, _stopwatch);
    }

    [Fact]
    public void Con_musica_y_ambos_el_temporizador_gana_la_burbuja()
    {
        _stopwatch.Start();
        _timer.Start(TimeSpan.FromMinutes(1));
        _music.Set(true);

        AssertShowing(_music, _timer);
    }

    [Fact]
    public void Al_terminar_la_alerta_tapa_la_musica_y_suena()
    {
        _music.Set(true);
        Finish();

        Assert.Same(_alert, _controller.Main);
        Assert.True(_sound.IsPlaying);
    }

    [Fact]
    public void Al_terminar_pasa_directo_a_la_alerta()
    {
        _timer.Start(TimeSpan.FromMinutes(1));

        var shown = new List<IIslandActivity?>();
        _controller.Changed += (_, _) => shown.Add(_controller.Main);
        _clock.Advance(60);

        Assert.All(shown, activity => Assert.Same(_alert, activity));
    }

    [Fact]
    public void El_volumen_no_tapa_la_alerta()
    {
        Finish();
        _volume.Set(true);

        Assert.Same(_alert, _controller.Main);
    }

    [Fact]
    public void El_lanzador_no_tapa_la_alerta()
    {
        Finish();
        _launcher.Toggle();

        Assert.Same(_alert, _controller.Main);
    }

    [Fact]
    public void Detener_silencia_y_devuelve_la_musica()
    {
        _music.Set(true);
        Finish();
        _alert.Stop();

        Assert.False(_sound.IsPlaying);
        AssertShowing(_music, null);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void Si_nadie_la_toca_se_detiene_al_minuto()
    {
        Finish();

        _clock.Advance(59.9);
        Assert.True(_sound.IsPlaying);

        _clock.Advance(0.1);
        Assert.False(_sound.IsPlaying);
        AssertShowing(null, null);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void Un_minuto_mas_silencia_y_vuelve_a_contar()
    {
        Finish();
        _alert.AddMinute();

        Assert.False(_sound.IsPlaying);
        AssertShowing(_timer, null);
        Assert.Equal("1:00", _timer.Text);

        _clock.Advance(60);
        Assert.Same(_alert, _controller.Main);
        Assert.True(_sound.IsPlaying);
    }

    [Fact]
    public void Una_segunda_alerta_vuelve_a_durar_un_minuto_completo()
    {
        Finish();
        _clock.Advance(50);
        _alert.AddMinute();
        _clock.Advance(60);
        _clock.Advance(59.9);

        Assert.True(_sound.IsPlaying);
    }

    [Fact]
    public void Iniciar_otro_temporizador_silencia_la_alerta()
    {
        Finish();
        _launcher.StartTimer(5);

        Assert.False(_sound.IsPlaying);
        AssertShowing(_timer, null);
    }

    [Fact]
    public void El_lanzador_tapa_la_musica_y_se_cierra_con_otro_clic()
    {
        _music.Set(true);

        _launcher.Toggle();
        Assert.Same(_launcher, _controller.Main);

        _launcher.Toggle();
        Assert.Same(_music, _controller.Main);
    }

    [Fact]
    public void Elegir_en_el_lanzador_lo_cierra()
    {
        _launcher.Toggle();
        _launcher.StartStopwatch();
        AssertShowing(_stopwatch, null);

        _launcher.Toggle();
        _launcher.StartTimer(25);
        AssertShowing(_timer, _stopwatch);
        Assert.Equal("25:00", _timer.Text);
    }

    private void Finish()
    {
        _timer.Start(TimeSpan.FromMinutes(1));
        _clock.Advance(60);
    }

    private void AssertShowing(IIslandActivity? main, IIslandActivity? secondary)
    {
        Assert.Same(main, _controller.Main);
        Assert.Same(secondary, _controller.Secondary);
    }

    private sealed class FakeSound : IAlarmSound
    {
        public bool IsPlaying { get; private set; }

        public void Play() => IsPlaying = true;
        public void Stop() => IsPlaying = false;
    }
}
