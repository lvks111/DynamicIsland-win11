using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DynamicIsland.Models;

namespace DynamicIsland.Services;

/// <param name="Added">Cuántos elementos entraron.</param>
/// <param name="IsFull">Si alguno quedó afuera por falta de espacio.</param>
public readonly record struct ShelfAddResult(int Added, bool IsFull);

/// <summary>
/// Elementos guardados en la isla. La lista vive en shelf.json y sobrevive a los reinicios;
/// los textos e imágenes que no existían como archivo se guardan en la carpeta shelf.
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
        // Normalizada, porque después se compara con la de cada archivo.
        directory = Path.GetFullPath(directory);
        _listPath = Path.Combine(directory, "shelf.json");
        _folder = Path.Combine(directory, "shelf");

        // Con la lista dañada no se sabe qué archivos sobran: se dejan todos.
        if (TryLoad())
            DeleteOrphans();
    }

    public IReadOnlyList<ShelfItem> Items => _items;

    public event EventHandler? Changed;

    public static bool IsImageName(string fileName) => ImageExtensions.Contains(Path.GetExtension(fileName));

    /// <summary>Si lo que guarda el elemento sigue en su lugar. Puede tardar, por ejemplo con un disco de red.</summary>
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
            Debug.WriteLine($"No se pudo guardar en la bandeja: {ex.Message}");
            return default;
        }
    }

    /// <param name="keepFile">
    /// Deja el archivo propio por ahora: la app que lo recibió puede estar leyéndolo. Lo borra DeleteOrphans.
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

    /// <summary>Borra los archivos propios que ya no están en la lista.</summary>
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
        // Firefox entrega las imágenes como un archivo temporal, que borra después: hay que copiarlo.
        if (paths is [var single] && IsImageName(single) && IsTemporary(single) && File.Exists(single))
            return AddOwned(ShelfItemKind.File, Path.GetFileName(single), File.ReadAllBytes(single));

        return AddItems(paths.Select(path => new ShelfItem(ShelfItemKind.File, path, NameOf(path))));
    }

    private ShelfAddResult AddOwned(ShelfItemKind kind, string fileName, byte[] bytes)
    {
        // Antes de escribir: lleno, no debe quedar un archivo suelto.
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
            // Repetido: ya está a mano.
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
            Debug.WriteLine($"No se pudo leer la bandeja: {ex.Message}");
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
            Debug.WriteLine($"No se pudo guardar la bandeja: {ex.Message}");
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void DeleteOwned(ShelfItem item)
    {
        // La carpeta se comprueba aparte: shelf.json se puede editar a mano, y nunca se debe borrar un archivo ajeno.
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
            // Abierto en otra app: se borrará al iniciar de nuevo.
            Debug.WriteLine($"No se pudo borrar {file}: {ex.Message}");
        }
    }

    private static bool IsTemporary(string path) =>
        path.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase);

    /// <summary>El nombre del archivo o carpeta; la ruta completa si es un disco.</summary>
    private static string NameOf(string path)
    {
        string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
        return name.Length > 0 ? name : path;
    }

    /// <summary>Las primeras palabras del texto.</summary>
    private static string NameFor(string text)
    {
        string[] words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        string name = string.Join(' ', words.Take(MaxNameWords));
        return name.Length > 0 ? name : "Texto";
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

        // Windows no admite puntos ni espacios al final.
        name = name.Trim(' ', '.');
        return (name.Length > 0 ? name : "Sin nombre") + extension;
    }

    private string UniquePath(string fileName)
    {
        string path = Path.Combine(_folder, fileName);

        for (int i = 2; File.Exists(path); i++)
            path = Path.Combine(_folder, $"{Path.GetFileNameWithoutExtension(fileName)} ({i}){Path.GetExtension(fileName)}");

        return path;
    }
}
