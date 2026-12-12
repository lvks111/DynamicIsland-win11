using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace DynamicIsland.Services;

/// <summary>Formato de settings.json: convierte entre el archivo y AppSettings, y actualiza los de versiones anteriores.</summary>
public static class SettingsFile
{
    /// <summary>
    /// 1: sin número de versión, hasta la 0.2.0.
    /// 2: agrega apariencia, comportamiento y actividades.
    /// </summary>
    public const int CurrentVersion = 2;

    // Cada paso lleva el archivo de una versión a la siguiente: el primero, de la 1 a la 2.
    private static readonly Action<JsonObject>[] Migrations =
    [
        // Solo hay ajustes nuevos, y sus valores por defecto son lo que la isla ya hacía.
        _ => { },
    ];

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,

        // Por nombre y no por número: el archivo se entiende y resiste que se reordenen.
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    public static string Write(AppSettings settings) => JsonSerializer.Serialize(settings, Options);

    /// <param name="json">Contenido del archivo.</param>
    /// <param name="isMigrated">Si venía de una versión anterior: conviene guardarlo.</param>
    /// <exception cref="JsonException">No es un objeto JSON.</exception>
    public static AppSettings Read(string json, out bool isMigrated)
    {
        if (JsonNode.Parse(json) is not JsonObject file)
            throw new JsonException("Se esperaba un objeto.");

        int version = ReadVersion(file);
        isMigrated = version < CurrentVersion;

        for (int from = version; from < CurrentVersion; from++)
            Migrations[from - 1](file);

        // El de una versión más nueva conserva su número: así, al volver a ella, sabe que no debe migrarlo.
        file[nameof(AppSettings.SchemaVersion)] = Math.Max(version, CurrentVersion);
        RemoveInvalid(file);

        AppSettings settings = file.Deserialize<AppSettings>(Options)!;
        settings.Normalize();
        return settings;
    }

    private static int ReadVersion(JsonObject file) =>
        file[nameof(AppSettings.SchemaVersion)] is JsonValue value && value.TryGetValue(out int version) && version > 0 ? version : 1;

    /// <summary>Un valor que no se entiende vuelve al valor por defecto, sin arrastrar a los demás.</summary>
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
