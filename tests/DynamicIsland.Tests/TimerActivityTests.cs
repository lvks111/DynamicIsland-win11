using DynamicIsland.Activities;

namespace DynamicIsland.Tests;

public class TimerActivityTests
{
    private readonly FakeClock _clock = new();
    private readonly TimerActivity _timer;
    private int _finished;

    public TimerActivityTests()
    {
        _timer = new TimerActivity(_clock, _clock.Schedule);
        _timer.Finished += (_, _) => _finished++;
    }

    [Fact]
    public void Descuenta_el_tiempo()
    {
        Start(minutes: 5);
        Assert.Equal("5:00", _timer.Text);

        _clock.Advance(1);
        Assert.Equal("4:59", _timer.Text);
    }

    [Fact]
    public void El_progreso_va_de_uno_a_cero()
    {
        Start(minutes: 1);
        Assert.Equal(1, _timer.Progress, 3);

        _clock.Advance(15);
        Assert.Equal(0.75, _timer.Progress, 3);
    }

    [Fact]
    public void Avisa_cuatro_veces_por_segundo()
    {
        int ticks = 0;
        _timer.Ticked += (_, _) => ticks++;

        Start(minutes: 1);
        _clock.Advance(10);

        Assert.Equal(40, ticks);
    }

    [Fact]
    public void Termina_justo_al_cumplirse_el_tiempo()
    {
        Start(minutes: 1);

        _clock.Advance(59.9);
        Assert.Equal(0, _finished);
        Assert.Equal("0:01", _timer.Text);

        _clock.Advance(0.1);
        Assert.Equal(1, _finished);
        Assert.False(_timer.IsActive);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void Si_la_app_se_congela_termina_apenas_vuelve()
    {
        Start(minutes: 1);
        _clock.Freeze(300);
        Assert.Equal("0:00", _timer.Text);

        _clock.Advance(0);
        Assert.Equal(1, _finished);
    }

    [Fact]
    public void En_pausa_no_avanza_ni_usa_timers()
    {
        Start(minutes: 1);
        _clock.Advance(10.1);
        _timer.TogglePause();
        _clock.Advance(600);

        Assert.Equal("0:50", _timer.Text);
        Assert.Equal(0, _clock.PendingCount);
        Assert.Equal(0, _finished);
    }

    [Fact]
    public void Tras_una_pausa_termina_a_su_tiempo()
    {
        Start(minutes: 1);
        _clock.Advance(10.1);
        _timer.TogglePause();
        _clock.Advance(600);
        _timer.TogglePause();

        _clock.Advance(49.8);
        Assert.Equal(0, _finished);

        _clock.Advance(0.1);
        Assert.Equal(1, _finished);
    }

    [Fact]
    public void Se_puede_agregar_un_minuto()
    {
        Start(minutes: 1);
        _clock.Advance(30);
        _timer.AddMinute();
        Assert.Equal("1:30", _timer.Text);

        _clock.Advance(89);
        Assert.Equal(0, _finished);

        _clock.Advance(1);
        Assert.Equal(1, _finished);
    }

    [Fact]
    public void Cancelar_lo_cierra_sin_terminar()
    {
        Start(minutes: 1);
        _timer.Cancel();
        _clock.Advance(120);

        Assert.False(_timer.IsActive);
        Assert.Equal(0, _finished);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void Iniciar_otro_reemplaza_al_anterior()
    {
        Start(minutes: 1);
        _clock.Advance(30);
        Start(minutes: 5);
        _clock.Advance(60);

        Assert.Equal(0, _finished);
        Assert.Equal("4:00", _timer.Text);
    }

    private void Start(int minutes) => _timer.Start(TimeSpan.FromMinutes(minutes));
}
