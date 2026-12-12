using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace DynamicIsland;

public static class AppInfo
{
    public const string Name = "DynamicIsland";
    public const string RepositoryUrl = "https://github.com/lvks111/DynamicIsland-win11";

    private const string WeatherSiteUrl = "https://open-meteo.com/";

    /// <summary>La del .csproj, o la del tag al publicar. Sin el sufijo con el commit que agrega el SDK.</summary>
    public static string Version { get; } =
        (Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0")
            .Split('+')[0];

    /// <summary>Donde se guardan los ajustes, la bandeja de archivos, el último clima y los logs.</summary>
    public static string DataFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Name);

    public static string LogsFolder { get; } = Path.Combine(DataFolder, "logs");

    public static string NameAndVersion => $"{Name} {Version}";

    /// <summary>Abre el repositorio en el navegador predeterminado.</summary>
    public static void OpenRepository() => Open(RepositoryUrl);

    /// <summary>Abre el sitio del servicio del clima.</summary>
    public static void OpenWeatherSite() => Open(WeatherSiteUrl);

    /// <summary>Abre la carpeta de logs. Si nunca hubo un error, todavía no existe: la crea vacía.</summary>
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
