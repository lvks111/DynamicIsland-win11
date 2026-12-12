using System.Diagnostics;
using System.Windows.Threading;
using DynamicIsland.Native;
using Microsoft.Win32;
using Windows.Management.Deployment;

namespace DynamicIsland.Services;

/// <summary>
/// Watches who is using the microphone and the camera. A background thread sleeps until something changes, using no CPU.
/// The source is the registry. Since recent versions of Windows no longer write the usage there,
/// the microphone is complemented with the audio sessions.
/// </summary>
public sealed class PrivacyService : IDisposable
{
    private const string ConsentStore = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\";
    private const string NonPackaged = "NonPackaged";

    private readonly Dispatcher _dispatcher;

    // One for each start; null if it is stopped.
    private ManualResetEvent? _stop;

    public PrivacyService(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public PrivacyUsage Current { get; private set; } = PrivacyUsage.None;

    /// <summary>Raised on the UI thread.</summary>
    public event EventHandler? Changed;

    /// <summary>Must be called from the UI thread, same as Stop.</summary>
    public void Start()
    {
        var stop = new ManualResetEvent(false);
        _stop = stop;
        new Thread(() => Watch(stop)) { IsBackground = true, Name = "Microphone and camera" }.Start();
    }

    /// <summary>Ends the thread and forgets what was in use. It can be started again.</summary>
    public void Stop()
    {
        _stop?.Set();
        _stop = null;
        SetCurrent(PrivacyUsage.None);
    }

    public void Dispose() => Stop();

    private void Watch(ManualResetEvent stop)
    {
        try
        {
            using RegistryKey? microphone = Registry.CurrentUser.OpenSubKey(ConsentStore + "microphone");
            using RegistryKey? camera = Registry.CurrentUser.OpenSubKey(ConsentStore + "webcam");
            using var microphoneChanged = new AutoResetEvent(false);
            using var cameraChanged = new AutoResetEvent(false);
            using var sessionsChanged = new AutoResetEvent(false);
            using var sessions = new MicrophoneSessions(sessionsChanged);

            RequestNotification(microphone, microphoneChanged);
            RequestNotification(camera, cameraChanged);

            while (true)
            {
                List<ConsentEntry> microphoneEntries = PrivacyDetector.MergeMicrophone(ReadEntries(microphone), sessions.Read());
                Report(stop, PrivacyDetector.Detect(microphoneEntries, ReadEntries(camera), GetAppName));

                // Each registry notification works only once: the next one is requested before reading, so as not to miss changes.
                switch (WaitHandle.WaitAny([stop, microphoneChanged, cameraChanged, sessionsChanged]))
                {
                    case 0: return;
                    case 1: RequestNotification(microphone, microphoneChanged); break;
                    case 2: RequestNotification(camera, cameraChanged); break;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Can't watch the microphone and the camera: {ex.Message}");
        }
    }

    private static void RequestNotification(RegistryKey? key, EventWaitHandle changed)
    {
        if (key is not null)
            Win32.NotifyOnRegistryChange(key.Handle, changed.SafeWaitHandle);
    }

    private void Report(ManualResetEvent stop, PrivacyUsage usage) => _dispatcher.BeginInvoke(() =>
    {
        // It may arrive once it is already stopped.
        if (stop == _stop)
            SetCurrent(usage);
    });

    private void SetCurrent(PrivacyUsage usage)
    {
        if (usage == Current)
            return;

        Current = usage;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static List<ConsentEntry> ReadEntries(RegistryKey? capability)
    {
        var entries = new List<ConsentEntry>();

        if (capability is null)
            return entries;

        AddEntries(capability, isPackaged: true);

        using RegistryKey? nonPackaged = capability.OpenSubKey(NonPackaged);

        if (nonPackaged is not null)
            AddEntries(nonPackaged, isPackaged: false);

        return entries;

        void AddEntries(RegistryKey parent, bool isPackaged)
        {
            foreach (string name in parent.GetSubKeyNames().Where(name => name != NonPackaged))
            {
                using RegistryKey? app = parent.OpenSubKey(name);
                entries.Add(new ConsentEntry(name, isPackaged, app?.GetValue("LastUsedTimeStop") as long?));
            }
        }
    }

    private static string GetAppName(ConsentEntry entry)
    {
        string? name = null;

        try
        {
            name = entry.IsPackaged
                ? new PackageManager().FindPackagesForUser("", entry.KeyName).FirstOrDefault()?.DisplayName
                : FileVersionInfo.GetVersionInfo(PrivacyDetector.GetExecutablePath(entry)).FileDescription;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"No name for {entry.KeyName}: {ex.Message}");
        }

        return string.IsNullOrWhiteSpace(name) ? PrivacyDetector.GetFallbackName(entry) : name.Trim();
    }
}
