namespace DynamicIsland.Services;

/// <summary>Record of an app that used the microphone or the camera at some point.</summary>
/// <param name="KeyName">Name of the subkey: the package family, or the path of the executable with # instead of \.</param>
/// <param name="IsPackaged">Whether it is a Store app.</param>
/// <param name="LastUsedTimeStop">When it stopped using it: 0 if it still does, null if it never did.</param>
public sealed record ConsentEntry(string KeyName, bool IsPackaged, long? LastUsedTimeStop)
{
    public bool IsInUse => LastUsedTimeStop == 0;
}

/// <summary>Who is using the microphone or the camera.</summary>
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
                (true, true) => Localizer.Current.Get("CameraAndMicrophoneInUse"),
                (true, false) => Localizer.Current.Get("MicrophoneInUse"),
                (false, true) => Localizer.Current.Get("CameraInUse"),
                _ => "",
            };

            return Apps.Length > 0 ? $"{device} · {Apps}" : device;
        }
    }
}

public static class PrivacyDetector
{
    /// <param name="microphone">Microphone records.</param>
    /// <param name="camera">Camera records.</param>
    /// <param name="getAppName">Friendly name of an app.</param>
    public static PrivacyUsage Detect(
        IEnumerable<ConsentEntry> microphone,
        IEnumerable<ConsentEntry> camera,
        Func<ConsentEntry, string> getAppName)
    {
        ConsentEntry[] usingMicrophone = microphone.Where(entry => entry.IsInUse).ToArray();
        ConsentEntry[] usingCamera = camera.Where(entry => entry.IsInUse).ToArray();

        // The same app can use both, or have several executables with the same name.
        IEnumerable<string> apps = usingCamera.Concat(usingMicrophone)
            .Select(getAppName)
            .Where(name => name.Length > 0)
            .Distinct();

        return new PrivacyUsage(usingMicrophone.Length > 0, usingCamera.Length > 0, string.Join(", ", apps));
    }

    /// <summary>
    /// Adds the processes that are recording, unless the registry already knows who is using the microphone:
    /// that way the same app doesn't appear twice under different names.
    /// </summary>
    public static List<ConsentEntry> MergeMicrophone(List<ConsentEntry> registry, IEnumerable<string> recordingPaths) =>
        registry.Any(entry => entry.IsInUse)
            ? registry
            : [.. registry, .. recordingPaths.Select(FromRecordingProcess)];

    private static ConsentEntry FromRecordingProcess(string executablePath) =>
        new(executablePath.Replace('\\', '#'), IsPackaged: false, LastUsedTimeStop: 0);

    /// <summary>Path of the executable of a desktop app.</summary>
    public static string GetExecutablePath(ConsentEntry entry) => entry.KeyName.Replace('#', '\\');

    /// <summary>Name deduced from the subkey, in case Windows doesn't report a better one.</summary>
    public static string GetFallbackName(ConsentEntry entry) => entry.IsPackaged
        ? entry.KeyName.Split('_')[0].Split('.')[^1]
        : System.IO.Path.GetFileNameWithoutExtension(GetExecutablePath(entry));
}
