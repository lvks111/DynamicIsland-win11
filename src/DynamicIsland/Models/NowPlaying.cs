using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DynamicIsland.Models;

/// <summary>What is playing.</summary>
public sealed record NowPlaying
{
    public required string Title { get; init; }
    public required string Artist { get; init; }
    public required string SourceAppId { get; init; }

    /// <summary>null if the app provides no cover.</summary>
    public BitmapSource? Thumbnail { get; init; }

    /// <summary>Dominant color of the cover; white if there is none.</summary>
    public Color AccentColor { get; init; } = Colors.White;

    public bool IsPlaying { get; init; }
    public bool CanTogglePlayPause { get; init; }
    public bool CanSkipPrevious { get; init; }
    public bool CanSkipNext { get; init; }

    /// <summary>null if the app doesn't report a valid duration.</summary>
    public MediaTimeline? Timeline { get; init; }
}
