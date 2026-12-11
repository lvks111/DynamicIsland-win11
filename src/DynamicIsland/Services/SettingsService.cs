using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DynamicIsland.Services;

public sealed class AppSettings
{
    public bool StartWithWindows { get; set; }
    public FullscreenMode FullscreenMode { get; set; } = FullscreenMode.OnlyAlerts;

    /// <summary>Si un elemento se quita de la bandeja de archivos después de soltarlo en otra app.</summary>
    public bool ShelfRemoveAfterDrag { get; set; } = true;

    public MonitorMode MonitorMode { get; set; } = MonitorMode.Primary;

    /// <summary>Nombre del dispositivo (\\.\DISPLAY2) con MonitorMode.Fixed.</summary>
    public string? MonitorDevice { get; set; }
}

/// <summary>Guarda los ajustes en %AppData%\DynamicIsland\settings.json.</summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,

        // Por nombre y no por número: el archivo se entiende y resiste que se reordenen.
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _path;

    public SettingsService() : this(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DynamicIsland", "settings.json"))
    {
    }

    public SettingsService(string path)
    {
        _path = path;
        Current = Load();
    }

    public AppSettings Current { get; }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(Current, JsonOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"No se pudieron guardar los ajustes: {ex.Message}");
        }
    }

    /// <summary>Valores por defecto si el archivo no existe o está dañado.</summary>
    private AppSettings Load()
    {
        try
        {
            if (File.Exists(_path))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path), JsonOptions) ?? new AppSettings();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"No se pudieron leer los ajustes: {ex.Message}");
        }

        return new AppSettings();
    }
}
