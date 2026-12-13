using System.Diagnostics;
using System.IO;
using System.Text.Json;
using DynamicIsland.Activities;

namespace DynamicIsland.Services;

/// <summary>Stores the settings in %AppData%\DynamicIsland\settings.json and reports when they change.</summary>
public sealed class SettingsService
{
    // A slider changes the value many times in a row: it is saved once it stays still.
    private static readonly TimeSpan SaveDelay = TimeSpan.FromMilliseconds(500);

    private readonly string _path;
    private readonly Scheduler _schedule;
    private readonly Func<bool, bool> _setStartup;
    private readonly Func<bool, bool> _setStartMenu;
    private Action? _cancelSave;

    public SettingsService()
        : this(Path.Combine(AppInfo.DataFolder, "settings.json"), UiScheduler.After, WindowsStartup.TrySetEnabled, StartMenuShortcut.TrySetEnabled)
    {
    }

    /// <param name="path">The file.</param>
    /// <param name="schedule">Delay before saving; null to save right away.</param>
    /// <param name="setStartup">Turns starting with Windows on or off; returns whether it could. null to leave it alone.</param>
    /// <param name="setStartMenu">The same, with the shortcut in the Start menu.</param>
    public SettingsService(
        string path, Scheduler? schedule = null, Func<bool, bool>? setStartup = null, Func<bool, bool>? setStartMenu = null)
    {
        _path = path;
        _schedule = schedule ?? SaveNow;
        _setStartup = setStartup ?? (_ => true);
        _setStartMenu = setStartMenu ?? (_ => true);
        Current = Load(out bool isMigrated);

        if (isMigrated)
            ScheduleSave();

        static Action SaveNow(TimeSpan delay, Action action)
        {
            action();
            return () => { };
        }
    }

    /// <summary>Always the same object. To change it, use Update.</summary>
    public AppSettings Current { get; }

    public event Action? Changed;

    /// <summary>Changes the settings, reports it right away and saves them shortly after.</summary>
    public void Update(Action<AppSettings> change)
    {
        bool startsWithWindows = Current.StartWithWindows;
        bool isInStartMenu = Current.ShowInStartMenu;

        change(Current);
        Current.Normalize();

        // These live outside the file: if Windows didn't allow it, the setting goes back to how it was.
        if (Current.StartWithWindows != startsWithWindows && !_setStartup(Current.StartWithWindows))
            Current.StartWithWindows = startsWithWindows;

        if (Current.ShowInStartMenu != isInStartMenu && !_setStartMenu(Current.ShowInStartMenu))
            Current.ShowInStartMenu = isInStartMenu;

        ScheduleSave();
        Changed?.Invoke();
    }

    /// <summary>Saves whatever was waiting.</summary>
    public void Flush()
    {
        if (_cancelSave is not null)
            Save();
    }

    private void ScheduleSave()
    {
        _cancelSave?.Invoke();
        _cancelSave = _schedule(SaveDelay, Save);
    }

    private void Save()
    {
        _cancelSave?.Invoke();
        _cancelSave = null;

        try
        {
            SafeFile.Write(_path, SettingsFile.Write(Current));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Couldn't save the settings: {ex.Message}");
        }
    }

    /// <summary>Default values if the file doesn't exist or is damaged.</summary>
    private AppSettings Load(out bool isMigrated)
    {
        isMigrated = false;

        try
        {
            if (File.Exists(_path))
                return SettingsFile.Read(File.ReadAllText(_path), out isMigrated);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Couldn't read the settings: {ex.Message}");
        }

        return new AppSettings();
    }
}
