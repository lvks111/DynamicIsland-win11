using System.Diagnostics;
using DynamicIsland.Native;

namespace DynamicIsland.Services;

/// <summary>
/// Source app of a media session, deduced from its SourceAppUserModelId. It can be a Store app
/// ("SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify") or a desktop one ("Spotify.exe", "Brave", "Chrome.UserData.Profile1").
/// </summary>
public sealed class SourceApp
{
    // Firefox identifies itself with a fixed code instead of its name.
    private const string FirefoxId = "308046B0AF4A39CB";

    private SourceApp(string? packageFamily, IReadOnlyList<string> processNames)
    {
        PackageFamily = packageFamily;
        ProcessNames = processNames;
    }

    /// <summary>Package family; null if it is a desktop app.</summary>
    public string? PackageFamily { get; }

    /// <summary>Possible process names of a desktop app, without .exe.</summary>
    public IReadOnlyList<string> ProcessNames { get; }

    public static SourceApp Parse(string appId)
    {
        int separator = appId.IndexOf('!');

        if (separator > 0)
            return new SourceApp(appId[..separator], []);

        if (appId.Equals(FirefoxId, StringComparison.OrdinalIgnoreCase))
            return new SourceApp(null, ["firefox"]);

        // It may come with a path, with an extension, or with parts separated by dots.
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
            // The process already ended.
            return false;
        }
    }
}
