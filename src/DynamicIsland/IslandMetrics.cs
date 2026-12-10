using System.Windows;

namespace DynamicIsland;

/// <summary>Dimensiones de la isla, en DIP.</summary>
public static class IslandMetrics
{
    // Lienzo: tamaño fijo de la ventana, con espacio reservado para la isla expandida.
    public const double CanvasWidth = 420;
    public const double CanvasHeight = 220;

    // Píldora en reposo.
    public const double PillWidth = 180;
    public const double PillHeight = 34;
    public const double PillTopMargin = 6;

    public static readonly CornerRadius PillCornerRadius = new(PillHeight / 2);
    public static readonly Thickness PillMargin = new(0, PillTopMargin, 0, 0);
}
