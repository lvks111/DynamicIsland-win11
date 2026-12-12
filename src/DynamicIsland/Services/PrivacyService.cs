using System.Diagnostics;
using System.Windows.Threading;
using DynamicIsland.Native;
using Microsoft.Win32;
using Windows.Management.Deployment;

namespace DynamicIsland.Services;

/// <summary>
/// Vigila quién usa el micrófono y la cámara. Un hilo de fondo duerme hasta que algo cambia, sin consumir CPU.
/// La fuente es el registro. Como las versiones recientes de Windows ya no anotan ahí el uso,
/// el micrófono se complementa con las sesiones de audio.
/// </summary>
public sealed class PrivacyService : IDisposable
{
    private const string ConsentStore = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\";
    private const string NonPackaged = "NonPackaged";

    private readonly Dispatcher _dispatcher;

    // Uno por cada inicio; null si está detenido.
    private ManualResetEvent? _stop;

    public PrivacyService(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public PrivacyUsage Current { get; private set; } = PrivacyUsage.None;

    /// <summary>Se lanza en el hilo de la interfaz.</summary>
    public event EventHandler? Changed;

    /// <summary>Debe llamarse desde el hilo de la interfaz, igual que Stop.</summary>
    public void Start()
    {
        var stop = new ManualResetEvent(false);
        _stop = stop;
        new Thread(() => Watch(stop)) { IsBackground = true, Name = "Micrófono y cámara" }.Start();
    }

    /// <summary>Termina el hilo y olvida lo que se estaba usando. Se puede volver a iniciar.</summary>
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

                // Cada aviso del registro sirve una sola vez: se pide el siguiente antes de leer, para no perder cambios.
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
            Debug.WriteLine($"No se puede vigilar el micrófono y la cámara: {ex.Message}");
        }
    }

    private static void RequestNotification(RegistryKey? key, EventWaitHandle changed)
    {
        if (key is not null)
            Win32.NotifyOnRegistryChange(key.Handle, changed.SafeWaitHandle);
    }

    private void Report(ManualResetEvent stop, PrivacyUsage usage) => _dispatcher.BeginInvoke(() =>
    {
        // Puede llegar cuando ya se detuvo.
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
            Debug.WriteLine($"Sin nombre para {entry.KeyName}: {ex.Message}");
        }

        return string.IsNullOrWhiteSpace(name) ? PrivacyDetector.GetFallbackName(entry) : name.Trim();
    }
}
