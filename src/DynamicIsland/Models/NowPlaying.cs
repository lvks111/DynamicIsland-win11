using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DynamicIsland.Models;

/// <summary>Lo que está sonando.</summary>
public sealed record NowPlaying
{
    public required string Title { get; init; }
    public required string Artist { get; init; }
    public required string SourceAppId { get; init; }

    /// <summary>null si la app no entrega portada.</summary>
    public BitmapSource? Thumbnail { get; init; }

    /// <summary>Color dominante de la portada; blanco si no hay.</summary>
    public Color AccentColor { get; init; } = Colors.White;

    public bool IsPlaying { get; init; }
    public bool CanTogglePlayPause { get; init; }
    public bool CanSkipPrevious { get; init; }
    public bool CanSkipNext { get; init; }

    /// <summary>null si la app no informa una duración válida.</summary>
    public MediaTimeline? Timeline { get; init; }
}
