using DynamicIsland.Animation;

namespace DynamicIsland.Tests;

public class SpringTests
{
    private const double Frame = 1 / 60.0;

    [Theory]
    [InlineData(240)]
    [InlineData(60)]
    [InlineData(10)]
    public void Llega_al_objetivo_y_se_asienta(int framesPerSecond)
    {
        var spring = new Spring(180) { Target = 360 };

        Advance(spring, seconds: 2, framesPerSecond);

        Assert.True(spring.IsSettled);
        Assert.Equal(360, spring.Value, tolerance: 0.05);
    }

    [Fact]
    public void En_reposo_esta_asentado_y_no_se_mueve()
    {
        var spring = new Spring(180);

        Advance(spring, seconds: 1);

        Assert.True(spring.IsSettled);
        Assert.Equal(180, spring.Value);
    }

    [Fact]
    public void Al_cambiar_el_objetivo_deja_de_estar_asentado()
    {
        var spring = new Spring(180) { Target = 360 };

        Assert.False(spring.IsSettled);
    }

    [Fact]
    public void Con_amortiguacion_menor_que_1_rebota_levemente()
    {
        double max = HighestValue(new Spring(0, dampingRatio: 0.78) { Target = 100 });

        Assert.InRange(max, 100.5, 105);
    }

    [Fact]
    public void Con_amortiguacion_1_no_rebota()
    {
        double max = HighestValue(new Spring(0, dampingRatio: 1) { Target = 100 });

        Assert.InRange(max, 99, 100.1);
    }

    [Fact]
    public void Al_cambiar_de_direccion_conserva_la_velocidad_y_no_salta()
    {
        // Pasos muy cortos: así, un corte de velocidad no se confunde con la desaceleración normal.
        const double step = 0.001;
        var spring = new Spring(180) { Target = 360 };

        for (int i = 0; i < 100; i++)
            spring.Advance(step);

        double before = spring.Value;
        spring.Advance(step);
        double lastMove = spring.Value - before;

        spring.Target = 180;
        Assert.Equal(before + lastMove, spring.Value);

        before = spring.Value;
        spring.Advance(step);
        double firstMove = spring.Value - before;

        Assert.True(lastMove > 0.5);
        Assert.InRange(firstMove, lastMove * 0.8, lastMove);

        Advance(spring, seconds: 2);
        Assert.Equal(180, spring.Value, tolerance: 0.05);
    }

    [Fact]
    public void SnapToTarget_lo_deja_exacto_y_quieto()
    {
        var spring = new Spring(180) { Target = 360 };
        spring.Advance(0.1);

        spring.SnapToTarget();
        spring.Advance(0.1);

        Assert.Equal(360, spring.Value);
        Assert.True(spring.IsSettled);
    }

    private static void Advance(Spring spring, double seconds, int framesPerSecond = 60)
    {
        for (int i = 0; i < seconds * framesPerSecond; i++)
            spring.Advance(1.0 / framesPerSecond);
    }

    private static double HighestValue(Spring spring)
    {
        double max = double.MinValue;

        for (int i = 0; i < 120; i++)
        {
            spring.Advance(Frame);
            max = Math.Max(max, spring.Value);
        }

        return max;
    }
}
