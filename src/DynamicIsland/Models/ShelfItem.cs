namespace DynamicIsland.Models;

public enum ShelfItemKind
{
    /// <summary>File or folder: only its path is stored.</summary>
    File,

    /// <summary>Text, stored in a .txt of our own.</summary>
    Text,
    Link,
}

/// <summary>An item of the file shelf.</summary>
/// <param name="Value">The path, or the address if it is a link.</param>
/// <param name="Name">What is shown below the thumbnail.</param>
/// <param name="IsOwned">The file was created by the island: it is deleted when the item is removed.</param>
public sealed record ShelfItem(ShelfItemKind Kind, string Value, string Name, bool IsOwned = false);

/// <summary>What was dropped on the island, already read.</summary>
public abstract record DropContent
{
    public sealed record Files(IReadOnlyList<string> Paths) : DropContent;

    /// <summary>Image the browser hands over without it existing as a file.</summary>
    public sealed record Image(string FileName, byte[] Bytes) : DropContent;

    public sealed record Link(string Url, string? Title) : DropContent;

    public sealed record Text(string Value) : DropContent;
}
