using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DynamicIsland.Models;

namespace DynamicIsland.Services;

/// <param name="Added">How many items got in.</param>
/// <param name="IsFull">Whether some were left out for lack of space.</param>
public readonly record struct ShelfAddResult(int Added, bool IsFull);

/// <summary>
/// Items kept on the island. The list lives in shelf.json and survives restarts;
/// the texts and images that didn't exist as a file are stored in the shelf folder.
/// </summary>
public sealed class Shelf
{
    public const int MaxItems = 12;

    private const int MaxNameLength = 40;
    private const int MaxNameWords = 6;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly HashSet<string> ImageExtensions =
        new([".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp", ".svg", ".avif", ".ico", ".tif", ".tiff"], StringComparer.OrdinalIgnoreCase);

    private readonly string _listPath;
    private readonly string _folder;
    private readonly List<ShelfItem> _items = [];

    public Shelf() : this(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppInfo.Name))
    {
    }

    public Shelf(string directory)
    {
        // Normalized, because it is later compared with that of each file.
        directory = Path.GetFullPath(directory);
        _listPath = Path.Combine(directory, "shelf.json");
        _folder = Path.Combine(directory, "shelf");

        // With a damaged list there is no telling which files are left over: all of them are kept.
        if (TryLoad())
            DeleteOrphans();
    }

    public IReadOnlyList<ShelfItem> Items => _items;

    public event EventHandler? Changed;

    public static bool IsImageName(string fileName) => ImageExtensions.Contains(Path.GetExtension(fileName));

    /// <summary>Whether what the item holds is still in place. It may take a while, for example with a network drive.</summary>
    public static bool Exists(ShelfItem item) =>
        item.Kind == ShelfItemKind.Link || File.Exists(item.Value) || Directory.Exists(item.Value);

    public ShelfAddResult Add(DropContent content)
    {
        try
        {
            return content switch
            {
                DropContent.Files files => AddFiles(files.Paths),
                DropContent.Image image => AddOwned(ShelfItemKind.File, image.FileName, image.Bytes),
                DropContent.Text text => AddOwned(ShelfItemKind.Text, NameFor(text.Value) + ".txt", Encoding.UTF8.GetBytes(text.Value)),
                DropContent.Link link => AddItems([new ShelfItem(ShelfItemKind.Link, link.Url, NameFor(link))]),
                _ => default,
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Couldn't store it on the shelf: {ex.Message}");
            return default;
        }
    }

    /// <param name="keepFile">
    /// Leaves our own file for now: the app that received it may be reading it. DeleteOrphans deletes it.
    /// </param>
    public void Remove(ShelfItem item, bool keepFile = false)
    {
        if (!_items.Remove(item))
            return;

        if (!keepFile)
            DeleteOwned(item);

        SaveAndNotify();
    }

    public void Clear()
    {
        if (_items.Count == 0)
            return;

        ShelfItem[] removed = [.. _items];
        _items.Clear();

        foreach (ShelfItem item in removed)
            DeleteOwned(item);

        SaveAndNotify();
    }

    /// <summary>Deletes our own files that are no longer on the list.</summary>
    public void DeleteOrphans()
    {
        if (!Directory.Exists(_folder))
            return;

        var kept = new HashSet<string>(_items.Select(item => item.Value), StringComparer.OrdinalIgnoreCase);

        foreach (string file in Directory.GetFiles(_folder).Where(file => !kept.Contains(file)))
            TryDelete(file);
    }

    private ShelfAddResult AddFiles(IReadOnlyList<string> paths)
    {
        // Firefox hands over images as a temporary file, which it deletes later: it has to be copied.
        if (paths is [var single] && IsImageName(single) && IsTemporary(single) && File.Exists(single))
            return AddOwned(ShelfItemKind.File, Path.GetFileName(single), File.ReadAllBytes(single));

        return AddItems(paths.Select(path => new ShelfItem(ShelfItemKind.File, path, NameOf(path))));
    }

    private ShelfAddResult AddOwned(ShelfItemKind kind, string fileName, byte[] bytes)
    {
        // Before writing: if it is full, no stray file must be left behind.
        if (_items.Count >= MaxItems)
            return new ShelfAddResult(0, IsFull: true);

        Directory.CreateDirectory(_folder);
        string path = UniquePath(SafeFileName(fileName));
        File.WriteAllBytes(path, bytes);

        return AddItems([new ShelfItem(kind, path, Path.GetFileName(path), IsOwned: true)]);
    }

    private ShelfAddResult AddItems(IEnumerable<ShelfItem> items)
    {
        int added = 0;
        bool isFull = false;

        foreach (ShelfItem item in items)
        {
            // Repeated: it is already at hand.
            if (_items.Any(existing => string.Equals(existing.Value, item.Value, StringComparison.OrdinalIgnoreCase)))
                continue;

            if (_items.Count >= MaxItems)
            {
                isFull = true;
                break;
            }

            _items.Add(item);
            added++;
        }

        if (added > 0)
            SaveAndNotify();

        return new ShelfAddResult(added, isFull);
    }

    private bool TryLoad()
    {
        try
        {
            if (File.Exists(_listPath))
            {
                List<ShelfItem?> items = JsonSerializer.Deserialize<List<ShelfItem?>>(File.ReadAllText(_listPath), JsonOptions) ?? [];
                _items.AddRange(items.OfType<ShelfItem>().Where(item => !string.IsNullOrEmpty(item.Value)).Take(MaxItems));
            }

            return true;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Couldn't read the shelf: {ex.Message}");
            return false;
        }
    }

    private void SaveAndNotify()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_listPath)!);
            File.WriteAllText(_listPath, JsonSerializer.Serialize(_items, JsonOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Couldn't save the shelf: {ex.Message}");
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void DeleteOwned(ShelfItem item)
    {
        // The folder is checked separately: shelf.json can be edited by hand, and someone else's file must never be deleted.
        if (item.IsOwned && string.Equals(Path.GetDirectoryName(item.Value), _folder, StringComparison.OrdinalIgnoreCase))
            TryDelete(item.Value);
    }

    private static void TryDelete(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Open in another app: it will be deleted on the next start.
            Debug.WriteLine($"Couldn't delete {file}: {ex.Message}");
        }
    }

    private static bool IsTemporary(string path) =>
        path.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase);

    /// <summary>The name of the file or folder; the whole path if it is a drive.</summary>
    private static string NameOf(string path)
    {
        string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
        return name.Length > 0 ? name : path;
    }

    /// <summary>The first words of the text.</summary>
    private static string NameFor(string text)
    {
        string[] words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        string name = string.Join(' ', words.Take(MaxNameWords));
        return name.Length > 0 ? name : Localizer.Current.Get("TextFileName");
    }

    private static string NameFor(DropContent.Link link)
    {
        if (!string.IsNullOrWhiteSpace(link.Title))
            return link.Title.Trim();

        return Uri.TryCreate(link.Url, UriKind.Absolute, out Uri? uri) && uri.Host.Length > 0 ? uri.Host : link.Url;
    }

    private static string SafeFileName(string fileName)
    {
        string extension = Path.GetExtension(fileName);
        char[] invalid = Path.GetInvalidFileNameChars();
        string name = new(Path.GetFileNameWithoutExtension(fileName).Select(c => invalid.Contains(c) ? ' ' : c).ToArray());

        if (name.Length > MaxNameLength)
            name = name[..MaxNameLength];

        // Windows doesn't allow dots or spaces at the end.
        name = name.Trim(' ', '.');
        return (name.Length > 0 ? name : Localizer.Current.Get("UntitledFileName")) + extension;
    }

    private string UniquePath(string fileName)
    {
        string path = Path.Combine(_folder, fileName);

        for (int i = 2; File.Exists(path); i++)
            path = Path.Combine(_folder, $"{Path.GetFileNameWithoutExtension(fileName)} ({i}){Path.GetExtension(fileName)}");

        return path;
    }
}
