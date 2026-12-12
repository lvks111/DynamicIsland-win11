using DynamicIsland.Models;

namespace DynamicIsland.Services;

/// <summary>The connected headphones.</summary>
public interface IHeadphonesSource
{
    /// <summary>In order of connection.</summary>
    IReadOnlyList<Headphones> Connected { get; }

    /// <summary>Raised on the UI thread, with Connected already updated.</summary>
    event Action<HeadphonesChange, Headphones>? Changed;
}
