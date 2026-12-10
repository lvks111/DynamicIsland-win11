using System.Windows.Media.Imaging;

namespace DynamicIsland.Models;

/// <summary>Lo que está sonando. Thumbnail es null si la app no entrega portada.</summary>
public sealed record NowPlaying(
    string Title,
    string Artist,
    BitmapSource? Thumbnail,
    bool IsPlaying,
    string SourceAppId);
