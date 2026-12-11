using DynamicIsland.Activities;

namespace DynamicIsland.Tests;

public class StopwatchActivityTests
{
    private readonly FakeClock _clock = new();
    private readonly StopwatchActivity _stopwatch;

    public StopwatchActivityTests()
    {
        _stopwatch = new StopwatchActivity(_clock, _clock.Schedule);
    }

    [Fact]
    public void Sin_iniciar_no_esta_activo_ni_usa_timers()
    {
        Assert.False(_stopwatch.IsActive);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void Cuenta_el_tiempo()
    {
        _stopwatch.Start();
        _clock.Advance(72.4);

        Assert.Equal("1:12", _stopwatch.Text);
    }

    [Fact]
    public void Avisa_una_vez_por_segundo()
    {
        int ticks = 0;
        _stopwatch.Ticked += (_, _) => ticks++;

        _stopwatch.Start();
        _clock.Advance(10);

        Assert.Equal(10, ticks);
    }

    [Fact]
    public void Tras_una_pausa_avisa_en_el_cambio_de_segundo()
    {
        _stopwatch.Start();
        _clock.Advance(1.7);
        _stopwatch.TogglePause();
        _clock.Advance(5);
        _stopwatch.TogglePause();

        TimeSpan? elapsedAtTick = null;
        _stopwatch.Ticked += (_, _) => elapsedAtTick = _stopwatch.Elapsed;
        _clock.Advance(0.5);

        Assert.Equal(TimeSpan.FromSeconds(2), elapsedAtTick);
    }

    [Fact]
    public void En_pausa_no_avanza_ni_usa_timers()
    {
        _stopwatch.Start();
        _clock.Advance(3);
        _stopwatch.TogglePause();
        _clock.Advance(60);

        Assert.True(_stopwatch.IsActive);
        Assert.Equal("0:03", _stopwatch.Text);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void Al_reanudar_sigue_desde_donde_estaba()
    {
        _stopwatch.Start();
        _clock.Advance(3);
        _stopwatch.TogglePause();
        _clock.Advance(60);
        _stopwatch.TogglePause();
        _clock.Advance(4);

        Assert.Equal("0:07", _stopwatch.Text);
    }

    [Fact]
    public void Si_la_app_se_congela_no_se_desfasa()
    {
        _stopwatch.Start();
        _clock.Freeze(30);

        Assert.Equal("0:30", _stopwatch.Text);
    }

    [Fact]
    public void Reiniciar_lo_cierra_y_vuelve_a_cero()
    {
        _stopwatch.Start();
        _clock.Advance(9);
        _stopwatch.Reset();

        Assert.False(_stopwatch.IsActive);
        Assert.Equal(TimeSpan.Zero, _stopwatch.Elapsed);
        Assert.Equal(0, _clock.PendingCount);
    }
}
