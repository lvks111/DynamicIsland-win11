using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using DynamicIsland.Models;
using DynamicIsland.Native;

namespace DynamicIsland.Services;

/// <summary>Translates between the shelf and the formats other apps use when dragging.</summary>
public static class ShelfData
{
    private const string UrlFormat = "UniformResourceLocatorW";
    private const string AnsiUrlFormat = "UniformResourceLocator";

    // Marks what comes out of the island itself, so that it isn't stored again.
    private const string OwnFormat = "DynamicIsland.Shelf";

    public static bool CanRead(IDataObject data) =>
        !data.GetDataPresent(OwnFormat)
        && (data.GetDataPresent(DataFormats.FileDrop)
            || data.GetDataPresent(UrlFormat)
            || data.GetDataPresent(VirtualFile.DescriptorFormat)
            || data.GetDataPresent(DataFormats.UnicodeText));

    /// <summary>null if it carries nothing that can be stored.</summary>
    public static DropContent? Read(IDataObject data)
    {
        try
        {
            // From most specific to most general: an image from a browser also comes as a link and as text.
            return ReadFiles(data) ?? ReadImage(data) ?? ReadLink(data) ?? ReadText(data);
        }
        catch (Exception ex) when (ex is COMException or IOException or ExternalException or NotImplementedException)
        {
            // The source app didn't deliver what it promised.
            Debug.WriteLine($"Couldn't read what was dropped: {ex.Message}");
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

                // Explorer only accepts files: it creates a .url shortcut with this.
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

        // Browsers also offer the link as "Page title.url".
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
