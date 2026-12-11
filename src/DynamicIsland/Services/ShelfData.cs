using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using DynamicIsland.Models;
using DynamicIsland.Native;

namespace DynamicIsland.Services;

/// <summary>Traduce entre la bandeja y los formatos que usan las demás apps al arrastrar.</summary>
public static class ShelfData
{
    private const string UrlFormat = "UniformResourceLocatorW";
    private const string AnsiUrlFormat = "UniformResourceLocator";

    // Marca lo que sale de la propia isla, para no volver a guardarlo.
    private const string OwnFormat = "DynamicIsland.Shelf";

    public static bool CanRead(IDataObject data) =>
        !data.GetDataPresent(OwnFormat)
        && (data.GetDataPresent(DataFormats.FileDrop)
            || data.GetDataPresent(UrlFormat)
            || data.GetDataPresent(VirtualFile.DescriptorFormat)
            || data.GetDataPresent(DataFormats.UnicodeText));

    /// <summary>null si no trae nada que se pueda guardar.</summary>
    public static DropContent? Read(IDataObject data)
    {
        try
        {
            // Del más específico al más general: una imagen de un navegador también viene como link y como texto.
            return ReadFiles(data) ?? ReadImage(data) ?? ReadLink(data) ?? ReadText(data);
        }
        catch (Exception ex) when (ex is COMException or IOException or ExternalException or NotImplementedException)
        {
            // La app de origen no entregó lo que prometía.
            Debug.WriteLine($"No se pudo leer lo que se soltó: {ex.Message}");
            return null;
        }
    }

    public static DataObject Create(ShelfItem item)
    {
        var data = new DataObject();
        data.SetData(OwnFormat, new MemoryStream([1]));

        switch (item.Kind)
        {
            case ShelfItemKind.Text:
                data.SetText(File.ReadAllText(item.Value), TextDataFormat.UnicodeText);
                break;

            case ShelfItemKind.Link:
                data.SetText(item.Value, TextDataFormat.UnicodeText);
                data.SetData(UrlFormat, new MemoryStream(Encoding.Unicode.GetBytes(item.Value + '\0')));
                data.SetData(AnsiUrlFormat, new MemoryStream(Encoding.ASCII.GetBytes(item.Value + '\0')));

                // El Explorador solo acepta archivos: crea un acceso directo .url con esto.
                string shortcut = $"[InternetShortcut]\r\nURL={item.Value}\r\n";
                data.SetData(VirtualFile.DescriptorFormat, new MemoryStream(VirtualFile.CreateDescriptor(ShortcutName(item.Name))));
                data.SetData(VirtualFile.ContentsFormat, new MemoryStream(Encoding.ASCII.GetBytes(shortcut)));
                break;

            default:
                data.SetFileDropList(new StringCollection { item.Value });
                break;
        }

        return data;
    }

    public static bool IsWebLink(string? text) =>
        text is not null
        && !text.Any(char.IsWhiteSpace)
        && Uri.TryCreate(text, UriKind.Absolute, out Uri? uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static DropContent? ReadFiles(IDataObject data) =>
        data.GetDataPresent(DataFormats.FileDrop) && data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } paths
            ? new DropContent.Files(paths)
            : null;

    private static DropContent? ReadImage(IDataObject data)
    {
        if (!data.GetDataPresent(VirtualFile.DescriptorFormat)
            || VirtualFile.ReadName(data) is not { } name
            || !Shelf.IsImageName(name))
            return null;

        return VirtualFile.ReadContents(data) is { Length: > 0 } bytes ? new DropContent.Image(name, bytes) : null;
    }

    private static DropContent? ReadLink(IDataObject data)
    {
        string? url = data.GetDataPresent(UrlFormat) && data.GetData(UrlFormat) is MemoryStream stream
            ? Encoding.Unicode.GetString(stream.ToArray()).Split('\0')[0]
            : ReadPlainText(data)?.Trim();

        if (!IsWebLink(url))
            return null;

        // Los navegadores ofrecen el link también como "Título de la página.url".
        string? title = data.GetDataPresent(VirtualFile.DescriptorFormat) ? VirtualFile.ReadName(data) : null;
        return new DropContent.Link(url!, Path.GetFileNameWithoutExtension(title));
    }

    private static DropContent? ReadText(IDataObject data) =>
        ReadPlainText(data) is { } text && !string.IsNullOrWhiteSpace(text) ? new DropContent.Text(text) : null;

    private static string? ReadPlainText(IDataObject data) =>
        data.GetDataPresent(DataFormats.UnicodeText) ? data.GetData(DataFormats.UnicodeText) as string : null;

    private static string ShortcutName(string name)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        return new string(name.Select(c => invalid.Contains(c) ? ' ' : c).ToArray()).Trim(' ', '.') + ".url";
    }
}
