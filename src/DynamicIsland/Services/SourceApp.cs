using System.Diagnostics;
using DynamicIsland.Native;

namespace DynamicIsland.Services;

/// <summary>
/// App de origen de una sesión multimedia, deducida de su SourceAppUserModelId. Puede ser de la Tienda
/// ("SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify") o de escritorio ("Spotify.exe", "Brave", "Chrome.UserData.Profile1").
/// </summary>
public sealed class SourceApp
{
    // Firefox se identifica con un código fijo, en vez de su nombre.
    private const string FirefoxId = "308046B0AF4A39CB";

    private SourceApp(string? packageFamily, IReadOnlyList<string> processNames)
    {
        PackageFamily = packageFamily;
        ProcessNames = processNames;
    }

    /// <summary>Familia del paquete; null si es una app de escritorio.</summary>
    public string? PackageFamily { get; }

    /// <summary>Posibles nombres de proceso de una app de escritorio, sin .exe.</summary>
    public IReadOnlyList<string> ProcessNames { get; }

    public static SourceApp Parse(string appId)
    {
        int separator = appId.IndexOf('!');

        if (separator > 0)
            return new SourceApp(appId[..separator], []);

        if (appId.Equals(FirefoxId, StringComparison.OrdinalIgnoreCase))
            return new SourceApp(null, ["firefox"]);

        // Puede venir con ruta, con extensión, o con partes separadas por puntos.
        string name = appId.Split('\\', '/')[^1];

        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            name = name[..^4];

        string[] parts = name.Split('.');
        string[] candidates = new[] { name, parts[0], parts[^1] }
            .Where(candidate => candidate.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new SourceApp(null, candidates);
    }

    public bool Owns(int processId)
    {
        if (PackageFamily is not null)
            return PackageFamily.Equals(Win32.GetPackageFamily(processId), StringComparison.OrdinalIgnoreCase);

        try
        {
            using Process process = Process.GetProcessById(processId);
            return ProcessNames.Contains(process.ProcessName, StringComparer.OrdinalIgnoreCase);
        }
        catch (ArgumentException)
        {
            // El proceso ya terminó.
            return false;
        }
    }
}
