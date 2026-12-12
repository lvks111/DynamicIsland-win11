using System.Windows;
using DynamicIsland.Animation;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>Lo que se puede personalizar de la isla, ya convertido a los valores que usa la ventana.</summary>
/// <param name="Scale">Multiplica todas las medidas de IslandMetrics; 1 es el tamaño normal.</param>
/// <param name="TopMargin">Separación del borde superior, en DIP. No se escala.</param>
/// <param name="Response">Duración de los resortes, en segundos.</param>
/// <param name="DampingRatio">Amortiguación de los resortes.</param>
public sealed record IslandAppearance(double Scale, double TopMargin, double Response, double DampingRatio)
{
    public static IslandAppearance Default { get; } = From(new AppSettings());

    /// <summary>Tamaño de la ventana, en DIP: el lienzo escalado, más la separación.</summary>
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
