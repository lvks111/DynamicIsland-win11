using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace DynamicIsland.Services;

/// <summary>Format of settings.json: converts between the file and AppSettings, and updates those of previous versions.</summary>
public static class SettingsFile
{
    /// <summary>
    /// 1: without a version number, up to 0.2.0.
    /// 2: adds appearance, behavior and activities.
    /// </summary>
    public const int CurrentVersion = 2;

    // Each step takes the file from one version to the next: the first one, from 1 to 2.
    private static readonly Action<JsonObject>[] Migrations =
    [
        // There are only new settings, and their default values are what the island already did.
        _ => { },
    ];

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,

        // By name and not by number: the file is readable and withstands reordering.
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    public static string Write(AppSettings settings) => JsonSerializer.Serialize(settings, Options);

    /// <param name="json">Content of the file.</param>
    /// <param name="isMigrated">Whether it came from a previous version: it should be saved.</param>
    /// <exception cref="JsonException">It isn't a JSON object.</exception>
    public static AppSettings Read(string json, out bool isMigrated)
    {
        if (JsonNode.Parse(json) is not JsonObject file)
            throw new JsonException("Expected an object.");

        int version = ReadVersion(file);
        isMigrated = version < CurrentVersion;

        for (int from = version; from < CurrentVersion; from++)
            Migrations[from - 1](file);

        // A file from a newer version keeps its number: when going back to that version, it knows not to migrate it.
        file[nameof(AppSettings.SchemaVersion)] = Math.Max(version, CurrentVersion);
        RemoveInvalid(file);

        AppSettings settings = file.Deserialize<AppSettings>(Options)!;
        settings.Normalize();
        return settings;
    }

    private static int ReadVersion(JsonObject file) =>
        file[nameof(AppSettings.SchemaVersion)] is JsonValue value && value.TryGetValue(out int version) && version > 0 ? version : 1;

    /// <summary>A value that can't be understood goes back to its default, without dragging the others along.</summary>
    private static void RemoveInvalid(JsonObject file)
    {
        foreach ((string name, JsonNode? value) in file.ToArray())
        {
            try
            {
                new JsonObject { [name] = value?.DeepClone() }.Deserialize<AppSettings>(Options);
            }
            catch (JsonException)
            {
                file.Remove(name);
            }
        }
    }
}
