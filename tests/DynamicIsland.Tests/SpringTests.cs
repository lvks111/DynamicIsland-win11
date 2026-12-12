using DynamicIsland.Animation;

namespace DynamicIsland.Tests;

public class SpringTests
{
    private const double Frame = 1 / 60.0;

    [Theory]
    [InlineData(240)]
    [InlineData(60)]
    [InlineData(10)]
    public void Reaches_the_target_and_settles(int framesPerSecond)
    {
        var spring = new Spring(180) { Target = 360 };

        Advance(spring, seconds: 2, framesPerSecond);

        Assert.True(spring.IsSettled);
        Assert.Equal(360, spring.Value, tolerance: 0.05);
    }

    [Fact]
    public void At_rest_it_is_settled_and_does_not_move()
    {
        var spring = new Spring(180);

        Advance(spring, seconds: 1);

        Assert.True(spring.IsSettled);
        Assert.Equal(180, spring.Value);
    }

    [Fact]
    public void Changing_the_target_stops_it_from_being_settled()
    {
        var spring = new Spring(180) { Target = 360 };

        Assert.False(spring.IsSettled);
    }

    [Fact]
    public void With_damping_below_1_it_bounces_slightly()
    {
        double max = HighestValue(new Spring(0, dampingRatio: 0.78) { Target = 100 });

        Assert.InRange(max, 100.5, 105);
    }

    [Fact]
    public void With_damping_1_it_does_not_bounce()
    {
        double max = HighestValue(new Spring(0, dampingRatio: 1) { Target = 100 });

        Assert.InRange(max, 99, 100.1);
    }

    [Fact]
    public void Changing_direction_keeps_the_velocity_and_does_not_jump()
    {
        // Very short steps: that way a cut in velocity isn't mistaken for normal deceleration.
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
    public void SnapToTarget_leaves_it_exact_and_still()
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
