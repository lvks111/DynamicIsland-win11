using System.Diagnostics;
using System.IO;
using System.Text.Json;
using DynamicIsland.Activities;

namespace DynamicIsland.Services;

/// <summary>Guarda los ajustes en %AppData%\DynamicIsland\settings.json y avisa cuando cambian.</summary>
public sealed class SettingsService
{
    // Un slider cambia el valor muchas veces seguidas: se guarda cuando se queda quieto.
    private static readonly TimeSpan SaveDelay = TimeSpan.FromMilliseconds(500);

    private readonly string _path;
    private readonly Scheduler _schedule;
    private readonly Func<bool, bool> _setStartup;
    private Action? _cancelSave;

    public SettingsService()
        : this(Path.Combine(AppInfo.DataFolder, "settings.json"), UiScheduler.After, WindowsStartup.TrySetEnabled)
    {
    }

    /// <param name="path">El archivo.</param>
    /// <param name="schedule">Espera antes de guardar; null para guardar al instante.</param>
    /// <param name="setStartup">Activa o desactiva el inicio con Windows; devuelve si se pudo. null para no tocarlo.</param>
    public SettingsService(string path, Scheduler? schedule = null, Func<bool, bool>? setStartup = null)
    {
        _path = path;
        _schedule = schedule ?? SaveNow;
        _setStartup = setStartup ?? (_ => true);
        Current = Load(out bool isMigrated);

        if (isMigrated)
            ScheduleSave();

        static Action SaveNow(TimeSpan delay, Action action)
        {
            action();
            return () => { };
        }
    }

    /// <summary>Siempre es el mismo objeto. Para cambiarlo, usar Update.</summary>
    public AppSettings Current { get; }

    public event Action? Changed;

    /// <summary>Cambia los ajustes, avisa al instante y los guarda poco después.</summary>
    public void Update(Action<AppSettings> change)
    {
        bool startsWithWindows = Current.StartWithWindows;

        change(Current);
        Current.Normalize();

        // Vive en el registro: si Windows no lo permitió, el ajuste vuelve a como estaba.
        if (Current.StartWithWindows != startsWithWindows && !_setStartup(Current.StartWithWindows))
            Current.StartWithWindows = startsWithWindows;

        ScheduleSave();
        Changed?.Invoke();
    }

    /// <summary>Guarda lo que estuviera esperando.</summary>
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
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

            // Se reemplaza de una vez: si la app se corta a la mitad, queda el archivo anterior.
            string temporary = _path + ".tmp";
            File.WriteAllText(temporary, SettingsFile.Write(Current));
            File.Move(temporary, _path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"No se pudieron guardar los ajustes: {ex.Message}");
        }
    }

    /// <summary>Valores por defecto si el archivo no existe o está dañado.</summary>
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
            Debug.WriteLine($"No se pudieron leer los ajustes: {ex.Message}");
        }

        return new AppSettings();
    }
}
