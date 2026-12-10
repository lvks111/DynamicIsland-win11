using System.Windows;

namespace DynamicIsland;

/// <summary>Tamaño de la isla en un estado. El radio de esquina se deduce del alto.</summary>
public readonly record struct IslandShape(double Width, double Height)
{
    public double CornerRadius => Math.Min(Height / 2, IslandMetrics.MaxCornerRadius);
}

/// <summary>Dimensiones de la isla, en DIP, y tiempos del hover.</summary>
public static class IslandMetrics
{
    // Lienzo: tamaño fijo de la ventana, con espacio reservado para la isla expandida.
    public const double CanvasWidth = 420;
    public const double CanvasHeight = 220;

    public const double PillTopMargin = 6;
    public const double MaxCornerRadius = 30;

    public static readonly Thickness PillMargin = new(0, PillTopMargin, 0, 0);

    // Estados.
    public static readonly IslandShape Compact = new(180, 34);
    public static readonly IslandShape Expanded = new(360, 84);

    // Hover.
    public static readonly TimeSpan ExpandDelay = TimeSpan.FromMilliseconds(60);
    public static readonly TimeSpan CollapseDelay = TimeSpan.FromMilliseconds(350);
}
