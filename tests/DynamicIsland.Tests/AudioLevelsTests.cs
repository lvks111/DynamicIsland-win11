using DynamicIsland.Animation;

namespace DynamicIsland.Tests;

public class AudioLevelsTests
{
    private const double Frame = 1 / 30.0;

    [Fact]
    public void El_nivel_sube_mas_rapido_de_lo_que_baja()
    {
        var follower = new LevelFollower();

        follower.Advance(1, 0.04);
        double rise = follower.Value;

        follower.Reset(1);
        follower.Advance(0, 0.04);
        double fall = 1 - follower.Value;

        Assert.Equal(0.63, rise, tolerance: 0.01);
        Assert.Equal(0.20, fall, tolerance: 0.01);
    }

    [Fact]
    public void El_nivel_no_depende_de_los_fps()
    {
        var slow = new LevelFollower();
        var fast = new LevelFollower();

        slow.Advance(1, 0.1);

        for (int i = 0; i < 10; i++)
            fast.Advance(1, 0.01);

        Assert.Equal(slow.Value, fast.Value, tolerance: 1e-9);
    }

    [Fact]
    public void En_silencio_las_barras_bajan_a_cero()
    {
        var levels = new AudioLevels();
        Feed(levels, peak: 0.8, frames: 30);

        Feed(levels, peak: 0, frames: 60);

        for (int i = 0; i < levels.Count; i++)
            Assert.Equal(0, levels[i], tolerance: 0.01);
    }

    [Fact]
    public void Las_barras_no_suben_todas_iguales()
    {
        var levels = new AudioLevels();
        Feed(levels, peak: 0.8, frames: 30);
        Feed(levels, peak: 0.5, frames: 2);

        Assert.Equal(levels.Count, Enumerable.Range(0, levels.Count).Select(i => Math.Round(levels[i], 2)).Distinct().Count());
    }

    [Fact]
    public void Una_app_a_bajo_volumen_mueve_las_barras_igual_que_una_fuerte()
    {
        var quiet = new AudioLevels();
        var loud = new AudioLevels();
        Feed(quiet, peak: 0.08, frames: 30);
        Feed(loud, peak: 0.8, frames: 30);

        Assert.Equal(loud[1], quiet[1], tolerance: 0.01);
    }

    [Fact]
    public void Las_barras_nunca_se_salen_de_rango()
    {
        var levels = new AudioLevels();
        var random = new Random(1);

        for (int i = 0; i < 500; i++)
        {
            levels.Advance(random.NextDouble(), Frame);

            for (int bar = 0; bar < levels.Count; bar++)
                Assert.InRange(levels[bar], 0, 1);
        }
    }

    private static void Feed(AudioLevels levels, double peak, int frames)
    {
        for (int i = 0; i < frames; i++)
            levels.Advance(peak, Frame);
    }
}
