using DynamicIsland.Animation;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class IslandAppearanceTests
{
    [Theory]
    [InlineData(IslandBounce.Soft, 0.9)]
    [InlineData(IslandBounce.Normal, 0.78)]
    [InlineData(IslandBounce.Strong, 0.65)]
    public void Each_bounce_has_its_damping(IslandBounce bounce, double dampingRatio) =>
        Assert.Equal(dampingRatio, IslandAppearance.From(new AppSettings { Bounce = bounce }).DampingRatio);

    [Theory]
    [InlineData(IslandSpeed.Slow, 0.5)]
    [InlineData(IslandSpeed.Normal, 0.38)]
    [InlineData(IslandSpeed.Fast, 0.28)]
    public void Each_speed_has_its_duration(IslandSpeed speed, double response) =>
        Assert.Equal(response, IslandAppearance.From(new AppSettings { Speed = speed }).Response);

    [Fact]
    public void More_bounce_overshoots_more_and_more_speed_arrives_sooner()
    {
        Assert.True(Overshoot(IslandBounce.Soft) < Overshoot(IslandBounce.Normal));
        Assert.True(Overshoot(IslandBounce.Normal) < Overshoot(IslandBounce.Strong));

        Assert.True(TimeToArrive(IslandSpeed.Fast) < TimeToArrive(IslandSpeed.Normal));
        Assert.True(TimeToArrive(IslandSpeed.Normal) < TimeToArrive(IslandSpeed.Slow));
    }

    [Theory]
    [InlineData(80, 0, 400, 176)]
    [InlineData(100, 6, 500, 226)]
    [InlineData(130, 16, 650, 302)]
    public void The_window_grows_with_the_size_and_the_margin_is_not_scaled(int size, int margin, double width, double height)
    {
        var window = IslandAppearance.From(new AppSettings { IslandSize = size, TopMargin = margin }).WindowSize;

        Assert.Equal(width, window.Width, tolerance: 0.001);
        Assert.Equal(height, window.Height, tolerance: 0.001);
    }

    [Fact]
    public void The_canvas_fits_the_largest_island_with_the_largest_bounce()
    {
        // The expanded music, with the bubble on one side and the two extra rows below.
        IslandShape largest = IslandMetrics.ExpandedMusic;
        double height = largest.Height + IslandMetrics.IndicatorRowHeight + IslandMetrics.ActivityRowHeight;
        double bounce = 1 + Overshoot(IslandBounce.Strong);

        double pill = IslandMetrics.Compact.Width + (largest.Width - IslandMetrics.Compact.Width) * bounce;
        double bubble = (IslandMetrics.BubbleGap + IslandMetrics.BubbleSize) * bounce;

        Assert.True(pill / 2 + bubble <= IslandMetrics.CanvasWidth / 2);
        Assert.True(IslandMetrics.Compact.Height + (height - IslandMetrics.Compact.Height) * bounce <= IslandMetrics.CanvasHeight);
    }

    /// <summary>How far it goes past the target, as a fraction of the distance.</summary>
    private static double Overshoot(IslandBounce bounce)
    {
        var spring = CreateSpring(new AppSettings { Bounce = bounce });
        double max = 0;

        for (int i = 0; i < 500; i++)
        {
            spring.Advance(0.004);
            max = Math.Max(max, spring.Value);
        }

        return max / 100 - 1;
    }

    private static double TimeToArrive(IslandSpeed speed)
    {
        var spring = CreateSpring(new AppSettings { Speed = speed });
        double time = 0;

        for (; spring.Value < 95; time += 0.004)
            spring.Advance(0.004);

        return time;
    }

    private static Spring CreateSpring(AppSettings settings)
    {
        IslandAppearance appearance = IslandAppearance.From(settings);
        var spring = new Spring(0) { Target = 100 };
        spring.Configure(appearance.Response, appearance.DampingRatio);
        return spring;
    }
}
