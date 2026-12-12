using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace DynamicIsland;

public static class AppInfo
{
    public const string Name = "DynamicIsland";
    public const string RepositoryUrl = "https://github.com/lvks111/DynamicIsland-win11";

    private const string WeatherSiteUrl = "https://open-meteo.com/";

    /// <summary>The one in the .csproj, or the one of the tag when publishing. Without the commit suffix the SDK adds.</summary>
    public static string Version { get; } =
        (Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0")
            .Split('+')[0];

    /// <summary>Where the settings, the file shelf, the last weather and the logs are stored.</summary>
    public static string DataFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Name);

    public static string LogsFolder { get; } = Path.Combine(DataFolder, "logs");

    public static string NameAndVersion => $"{Name} {Version}";

    /// <summary>Opens the repository in the default browser.</summary>
    public static void OpenRepository() => Open(RepositoryUrl);

    /// <summary>Opens the website of the weather service.</summary>
    public static void OpenWeatherSite() => Open(WeatherSiteUrl);

    /// <summary>Opens the log folder. If there was never an error it doesn't exist yet: it is created empty.</summary>
    public static void OpenLogs()
    {
        Directory.CreateDirectory(LogsFolder);
        Open(LogsFolder);
    }

    private static void Open(string target)
    {
        using (Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }))
        {
        }
    }
}
