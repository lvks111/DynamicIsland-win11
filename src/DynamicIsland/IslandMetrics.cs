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
    // Lienzo: espacio fijo para la isla expandida y la burbuja a su lado, incluido el mayor rebote.
    // La ventana mide esto por la escala elegida. Ver IslandAppearance.
    public const double CanvasWidth = 500;
    public const double CanvasHeight = 220;

    // Estados.
    public static readonly IslandShape Compact = new(180, 34);
    public static readonly IslandShape CompactHover = new(196, 36);
    public static readonly IslandShape CompactMusic = new(230, 34);
    public static readonly IslandShape Expanded = new(360, 84);
    public static readonly IslandShape ExpandedMusic = new(380, 150, MaxCornerRadius: 36);

    // Volumen.
    public static readonly IslandShape Volume = new(260, 34);
    public static readonly Thickness VolumeMargin = new(14, 0, 16, 0);
    public static readonly TimeSpan VolumeDuration = TimeSpan.FromSeconds(1.5);

    // Lanzador, cronómetro y temporizador.
    public static readonly IslandShape Launcher = new(300, 56);
    public static readonly IslandShape StopwatchExpanded = new(360, 84);
    public static readonly IslandShape TimerExpanded = new(360, 84);
    public static readonly IslandShape TimerAlert = new(320, 104);
    public static readonly TimeSpan TimerAlertDuration = TimeSpan.FromSeconds(60);
    public const double RingThickness = 2.5;
    public const int RingFrameRate = 30;

    /// <summary>Avance mínimo, medido sobre el anillo, para animarlo. Menos que esto no se nota.</summary>
    public const double RingMinAnimatedStep = 1;
    public static readonly TimeSpan RingStepDuration = TimeSpan.FromMilliseconds(250);

    // Pulso de la alerta.
    public const double PulseScale = 1.04;
    public const int PulseCount = 3;

    /// <summary>Lo que tarda en crecer, y otro tanto en volver.</summary>
    public static readonly TimeSpan PulseHalfBeat = TimeSpan.FromMilliseconds(300);

    // Bandeja de archivos.
    public static readonly IslandShape DropZone = new(360, 84);
    public static readonly IslandShape ShelfExpanded = new(360, 98);
    public static readonly IslandShape Notice = new(260, 34);
    public static readonly TimeSpan NoticeDuration = TimeSpan.FromSeconds(2.5);

    /// <summary>Entre que el arrastre sale y se da por terminado: al pasar de un elemento a otro también "sale".</summary>
    public static readonly TimeSpan DragLeaveDelay = TimeSpan.FromMilliseconds(120);

    public const double ShelfThumbnailSize = 48;
    public const double ShelfItemWidth = 64;

    // Audífonos.
    public static readonly IslandShape Headphones = new(320, 40);
    public static readonly TimeSpan HeadphonesDuration = TimeSpan.FromSeconds(4);
    public static readonly TimeSpan HeadphonesDisconnectedDuration = TimeSpan.FromSeconds(2);
    public const double HeadphonesLevelSize = 11;

    // Clima.
    public static readonly IslandShape WeatherExpanded = new(360, 96);
    public const double WeatherHourWidth = 34;
    public static readonly IslandShape RainAlert = new(260, 34);
    public static readonly TimeSpan RainAlertDuration = TimeSpan.FromSeconds(4);

    // Indicador sobre cualquier actividad (micrófono y cámara).
    public const double IndicatorSize = 6;
    public const double IndicatorTextSize = 11;

    /// <summary>Con el mouse encima y sin ninguna actividad: solo el texto del indicador.</summary>
    public static readonly IslandShape IndicatorExpanded = new(300, 40);

    /// <summary>Lo que se ensancha la píldora para que el punto no toque el contenido.</summary>
    public const double IndicatorSpace = 12;
    public static readonly Thickness IndicatorMargin = new(0, 14, 8, 0);

    // Filas extra bajo el contenido expandido.
    public const double ActivityRowHeight = 28;
    public const double IndicatorRowHeight = 20;

    /// <summary>Cuánto suben las filas sobre el margen inferior del contenido.</summary>
    public const double RowOverlap = 8;

    // Burbuja secundaria.
    public const double BubbleSize = 34;
    public const double BubbleGap = 8;
    public const double BubbleHiddenScale = 0.4;

    /// <summary>Al intercambiarse con la píldora: lo que pasa dentro de ella antes de volver a salir.</summary>
    public static readonly TimeSpan BubbleHopDelay = TimeSpan.FromMilliseconds(140);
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

    // Pantalla completa y cambio de monitor.
    public const double ConcealedScale = 0.9;
    public static readonly TimeSpan ConcealDuration = TimeSpan.FromMilliseconds(220);
    public static readonly TimeSpan MonitorFadeDuration = TimeSpan.FromMilliseconds(150);

    // Hover.
    public static readonly TimeSpan ExpandDelay = TimeSpan.FromMilliseconds(60);
    public static readonly TimeSpan CollapseDelay = TimeSpan.FromMilliseconds(350);

    /// <summary>Lo que dura expandida la muestra, desde el último cambio de apariencia.</summary>
    public static readonly TimeSpan PreviewDuration = TimeSpan.FromMilliseconds(900);
}
