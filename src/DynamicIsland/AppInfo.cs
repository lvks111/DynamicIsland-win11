using System.Diagnostics;
using System.Reflection;

namespace DynamicIsland;

public static class AppInfo
{
    public const string Name = "DynamicIsland";
    public const string RepositoryUrl = "https://github.com/lvks111/DynamicIsland-win11";

    /// <summary>La del .csproj, o la del tag al publicar. Sin el sufijo con el commit que agrega el SDK.</summary>
    public static string Version { get; } =
        (Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0")
            .Split('+')[0];

    public static string NameAndVersion => $"{Name} {Version}";

    /// <summary>Abre el repositorio en el navegador predeterminado.</summary>
    public static void OpenRepository() =>
        Process.Start(new ProcessStartInfo(RepositoryUrl) { UseShellExecute = true });
}
