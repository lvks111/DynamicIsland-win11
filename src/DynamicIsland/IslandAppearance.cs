using System.Windows;
using DynamicIsland.Animation;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>What can be customized about the island, already converted to the values the window uses.</summary>
/// <param name="Scale">Multiplies every measure in IslandMetrics; 1 is the normal size.</param>
/// <param name="TopMargin">Distance from the top edge, in DIP. It isn't scaled.</param>
/// <param name="Response">Duration of the springs, in seconds.</param>
/// <param name="DampingRatio">Damping of the springs.</param>
public sealed record IslandAppearance(double Scale, double TopMargin, double Response, double DampingRatio)
{
    public static IslandAppearance Default { get; } = From(new AppSettings());

    /// <summary>Size of the window, in DIP: the scaled canvas, plus the margin.</summary>
    public Size WindowSize => new(IslandMetrics.CanvasWidth * Scale, IslandMetrics.CanvasHeight * Scale + TopMargin);

    public static IslandAppearance From(AppSettings settings) => new(
        settings.IslandSize / 100.0,
        settings.TopMargin,
        GetResponse(settings.Speed),
        GetDampingRatio(settings.Bounce));

    public static double GetDampingRatio(IslandBounce bounce) => bounce switch
    {
        IslandBounce.Soft => 0.9,
        IslandBounce.Strong => 0.65,
        _ => Spring.DefaultDampingRatio,
    };

    public static double GetResponse(IslandSpeed speed) => speed switch
    {
        IslandSpeed.Slow => 0.5,
        IslandSpeed.Fast => 0.28,
        _ => Spring.DefaultResponse,
    };
}
