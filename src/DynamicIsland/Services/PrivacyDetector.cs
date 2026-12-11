namespace DynamicIsland.Services;

/// <summary>Registro de una app que alguna vez usó el micrófono o la cámara.</summary>
/// <param name="KeyName">Nombre de la subclave: la familia del paquete, o la ruta del ejecutable con # en vez de \.</param>
/// <param name="IsPackaged">Si es una app de la Tienda.</param>
/// <param name="LastUsedTimeStop">Cuándo dejó de usarlo: 0 si aún lo usa, null si nunca lo usó.</param>
public sealed record ConsentEntry(string KeyName, bool IsPackaged, long? LastUsedTimeStop)
{
    public bool IsInUse => LastUsedTimeStop == 0;
}

/// <summary>Quién está usando el micrófono o la cámara.</summary>
public sealed record PrivacyUsage(bool IsMicrophoneInUse, bool IsCameraInUse, string Apps)
{
    public static readonly PrivacyUsage None = new(false, false, "");

    public bool IsAny => IsMicrophoneInUse || IsCameraInUse;

    public string Description
    {
        get
        {
            string device = (IsMicrophoneInUse, IsCameraInUse) switch
            {
                (true, true) => "Cámara y micrófono en uso",
                (true, false) => "Micrófono en uso",
                (false, true) => "Cámara en uso",
                _ => "",
            };

            return Apps.Length > 0 ? $"{device} · {Apps}" : device;
        }
    }
}

public static class PrivacyDetector
{
    /// <param name="microphone">Registros del micrófono.</param>
    /// <param name="camera">Registros de la cámara.</param>
    /// <param name="getAppName">Nombre amigable de una app.</param>
    public static PrivacyUsage Detect(
        IEnumerable<ConsentEntry> microphone,
        IEnumerable<ConsentEntry> camera,
        Func<ConsentEntry, string> getAppName)
    {
        ConsentEntry[] usingMicrophone = microphone.Where(entry => entry.IsInUse).ToArray();
        ConsentEntry[] usingCamera = camera.Where(entry => entry.IsInUse).ToArray();

        // Una misma app puede usar ambos, o tener varios ejecutables con el mismo nombre.
        IEnumerable<string> apps = usingCamera.Concat(usingMicrophone)
            .Select(getAppName)
            .Where(name => name.Length > 0)
            .Distinct();

        return new PrivacyUsage(usingMicrophone.Length > 0, usingCamera.Length > 0, string.Join(", ", apps));
    }

    /// <summary>
    /// Agrega los procesos que están grabando, salvo que el registro ya sepa quién usa el micrófono:
    /// así una misma app no aparece dos veces con nombres distintos.
    /// </summary>
    public static List<ConsentEntry> MergeMicrophone(List<ConsentEntry> registry, IEnumerable<string> recordingPaths) =>
        registry.Any(entry => entry.IsInUse)
            ? registry
            : [.. registry, .. recordingPaths.Select(FromRecordingProcess)];

    private static ConsentEntry FromRecordingProcess(string executablePath) =>
        new(executablePath.Replace('\\', '#'), IsPackaged: false, LastUsedTimeStop: 0);

    /// <summary>Ruta del ejecutable de una app de escritorio.</summary>
    public static string GetExecutablePath(ConsentEntry entry) => entry.KeyName.Replace('#', '\\');

    /// <summary>Nombre deducido de la subclave, por si Windows no informa uno mejor.</summary>
    public static string GetFallbackName(ConsentEntry entry) => entry.IsPackaged
        ? entry.KeyName.Split('_')[0].Split('.')[^1]
        : System.IO.Path.GetFileNameWithoutExtension(GetExecutablePath(entry));
}
