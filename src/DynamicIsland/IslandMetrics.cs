using System.Windows;

namespace DynamicIsland;

/// <summary>Tamaño de la isla en un estado. El radio de esquina es la mitad del alto, hasta MaxCornerRadius.</summary>
public readonly record struct IslandShape(double Width, double Height, double MaxCornerRadius = 30)
{
    public double CornerRadius => Math.Min(Height / 2, MaxCornerRadius);
}

/// <summary>Dimensiones de la isla, en DIP, y tiempos de sus transiciones.</summary>
public static class IslandMetrics
{
    // Lienzo: tamaño fijo de la ventana, con espacio reservado para la isla expandida.
    public const double CanvasWidth = 420;
    public const double CanvasHeight = 220;

    public const double PillTopMargin = 6;

    public static readonly Thickness PillMargin = new(0, PillTopMargin, 0, 0);

    // Estados.
    public static readonly IslandShape Compact = new(180, 34);
    public static readonly IslandShape CompactMusic = new(230, 34);
    public static readonly IslandShape Expanded = new(360, 84);
    public static readonly IslandShape ExpandedMusic = new(380, 150, MaxCornerRadius: 36);

    // Burbuja secundaria.
    public const double BubbleSize = 34;
    public const double BubbleGap = 8;
    public const double BubbleHiddenScale = 0.4;
    public static readonly IslandShape Bubble = new(BubbleSize, BubbleSize);
    public static readonly CornerRadius BubbleCorner = new(BubbleSize / 2);

    // Contenido compacto.
    public const double CompactArtSize = 22;
    public static readonly Thickness CompactContentMargin = new(10, 0, 12, 0);
    public static readonly CornerRadius CompactArtCorner = new(6);

    // Contenido expandido.
    public const double ExpandedArtSize = 52;
    public const double ExpandedTitleSize = 15;
    public const double ExpandedArtistSize = 13;
    public static readonly Thickness ExpandedPadding = new(14);
    public static readonly CornerRadius ExpandedArtCorner = new(12);

    public const double ProgressBarHeight = 4;
    public const double ProgressTimeSize = 11;
    public static readonly CornerRadius ProgressBarCorner = new(ProgressBarHeight / 2);
    public static readonly TimeSpan ProgressInterval = TimeSpan.FromMilliseconds(500);

    public const double ControlRowHeight = 36;
    public const double ControlButtonWidth = 48;
    public const double SkipGlyphSize = 18;
    public const double PlayGlyphSize = 26;

    // Transiciones del contenido.
    public static readonly TimeSpan ContentDelay = TimeSpan.FromMilliseconds(80);
    public static readonly TimeSpan ContentFadeOut = TimeSpan.FromMilliseconds(100);
    public static readonly TimeSpan CrossfadeDuration = TimeSpan.FromMilliseconds(250);
    public static readonly TimeSpan IconFadeDuration = TimeSpan.FromMilliseconds(120);

    /// <summary>Margen antes de ocultar la música, por si vuelve enseguida (anuncios, cambios de canción).</summary>
    public static readonly TimeSpan MusicHideDelay = TimeSpan.FromSeconds(1.5);

    // Hover.
    public static readonly TimeSpan ExpandDelay = TimeSpan.FromMilliseconds(60);
    public static readonly TimeSpan CollapseDelay = TimeSpan.FromMilliseconds(350);
}
