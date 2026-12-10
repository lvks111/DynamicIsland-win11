using System.Windows;

namespace DynamicIsland;

/// <summary>Tamaño de la isla en un estado. El radio de esquina se deduce del alto.</summary>
public readonly record struct IslandShape(double Width, double Height)
{
    public double CornerRadius => Math.Min(Height / 2, IslandMetrics.MaxCornerRadius);
}

/// <summary>Dimensiones de la isla, en DIP, y tiempos de sus transiciones.</summary>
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
    public static readonly IslandShape CompactMusic = new(230, 34);
    public static readonly IslandShape Expanded = new(360, 84);

    // Contenido compacto.
    public const double CompactArtSize = 22;
    public static readonly Thickness CompactContentMargin = new(10, 0, 12, 0);
    public static readonly CornerRadius CompactArtCorner = new(6);

    // Contenido expandido.
    public const double ExpandedArtSize = 56;
    public const double ExpandedTitleSize = 15;
    public const double ExpandedArtistSize = 13;
    public static readonly Thickness ExpandedPadding = new(14);
    public static readonly CornerRadius ExpandedArtCorner = new(12);

    // Transiciones del contenido.
    public static readonly TimeSpan ContentDelay = TimeSpan.FromMilliseconds(80);
    public static readonly TimeSpan ContentFadeOut = TimeSpan.FromMilliseconds(100);
    public static readonly TimeSpan CrossfadeDuration = TimeSpan.FromMilliseconds(250);

    // Hover.
    public static readonly TimeSpan ExpandDelay = TimeSpan.FromMilliseconds(60);
    public static readonly TimeSpan CollapseDelay = TimeSpan.FromMilliseconds(350);
}
