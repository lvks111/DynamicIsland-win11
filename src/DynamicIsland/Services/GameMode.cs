using System.Diagnostics;
using System.IO;
using System.Text.Json;
using DynamicIsland.Activities;

namespace DynamicIsland.Services;

/// <summary>Decides whether the full-screen app is a game. With no Windows involved, so that it can be tested.</summary>
public static class GameRules
{
    /// <summary>Browsers, video players, presentations and calls: full screen, but not games.</summary>
    public static readonly IReadOnlyList<string> DefaultExclusions =
    [
        "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "arc", "iexplore",
        "vlc", "mpc-hc", "mpc-hc64", "mpc-be64", "mpv", "potplayermini", "potplayermini64", "wmplayer", "Microsoft.Media.Player",
        "Video.UI", "ApplicationFrameHost", "kodi", "Plex", "Spotify",
        "POWERPNT", "Teams", "ms-teams", "Zoom", "explorer",
    ];

    /// <param name="isFullscreen">The foreground window covers its monitor.</param>
    /// <param name="notificationState">SHQueryUserNotificationState.</param>
    /// <param name="processName">Of the foreground window, with or without .exe; null if unknown.</param>
    public static bool IsGame(bool isFullscreen, int notificationState, string? processName, IEnumerable<string> exclusions)
    {
        if (processName is null || IsExcluded(processName, exclusions) || notificationState == ScreenRules.QunsPresentationMode)
            return false;

        return notificationState == ScreenRules.QunsRunningD3DFullScreen || isFullscreen;
    }

    public static string Normalize(string processName)
    {
        string name = processName.Trim();
        return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
    }

    private static bool IsExcluded(string processName, IEnumerable<string> exclusions) =>
        exclusions.Any(excluded => string.Equals(Normalize(excluded), Normalize(processName), StringComparison.OrdinalIgnoreCase));
}

/// <summary>The power mode to put back, saved on disk: if the app crashes while playing, the next start restores it.</summary>
public sealed class GameModeStore(string path)
{
    private sealed record Saved(PowerModeKind Kind, Guid Id);

    public void Save(PowerMode mode)
    {
        try
        {
            SafeFile.Write(path, JsonSerializer.Serialize(new Saved(mode.Kind, mode.Id)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Couldn't save the power mode: {ex.Message}");
        }
    }

    /// <returns>null if there is nothing to put back.</returns>
    public PowerMode? Load()
    {
        try
        {
            return File.Exists(path) && JsonSerializer.Deserialize<Saved>(File.ReadAllText(path)) is { } saved
                ? new PowerMode(saved.Kind, saved.Id, "")
                : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Debug.WriteLine($"Couldn't read the power mode: {ex.Message}");
            return null;
        }
    }

    public void Clear()
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Couldn't delete the power mode: {ex.Message}");
        }
    }
}

/// <summary>
/// Game mode: by hand, or by itself while a game is full screen. While on, it can switch to the fastest power mode;
/// when it ends, it puts back the one there was.
/// </summary>
public sealed class GameModeController : IDisposable
{
    /// <summary>An Alt+Tab out of the game doesn't end it.</summary>
    public static readonly TimeSpan ExitDelay = TimeSpan.FromSeconds(10);

    private readonly IPowerModes _power;
    private readonly GameModeStore _store;
    private readonly Scheduler _schedule;
    private bool _isManual;
    private bool _isAutomaticOn;
    private bool _isGameDetected;

    // Turned off by hand during a game: it doesn't come back until that game ends.
    private bool _isDismissed;
    private bool _isAutomatic = true;
    private bool _boostsPower = true;
    private Action? _cancelExit;

    // What there was before switching to the fastest mode; null if it wasn't switched.
    private PowerMode? _previousPower;

    public GameModeController(IPowerModes power, GameModeStore store, Scheduler schedule)
    {
        _power = power;
        _store = store;
        _schedule = schedule;
    }

    public bool IsActive { get; private set; }

    public event EventHandler? Changed;

    /// <summary>Whether a game turns it on.</summary>
    public bool IsAutomatic
    {
        get => _isAutomatic;
        set
        {
            _isAutomatic = value;

            if (!value)
            {
                CancelExit();
                _isAutomaticOn = false;
            }
            else if (_isGameDetected && !_isDismissed)
            {
                _isAutomaticOn = true;
            }

            Apply();
        }
    }

    /// <summary>Whether it switches to the fastest power mode while on.</summary>
    public bool BoostsPower
    {
        get => _boostsPower;
        set
        {
            if (value == _boostsPower)
                return;

            _boostsPower = value;

            if (IsActive)
            {
                if (value)
                    Boost();
                else
                    RestorePower();
            }
        }
    }

    /// <summary>Puts back the power mode that a previous run couldn't, because it ended while playing.</summary>
    public static void RecoverAfterCrash(IPowerModes power, GameModeStore store)
    {
        if (store.Load() is not { } saved)
            return;

        power.Set(saved);
        store.Clear();
    }

    public void SetGameDetected(bool isGame)
    {
        if (isGame == _isGameDetected)
            return;

        _isGameDetected = isGame;

        if (isGame)
        {
            CancelExit();

            if (_isAutomatic && !_isDismissed)
                _isAutomaticOn = true;

            Apply();
            return;
        }

        _isDismissed = false;

        if (_isAutomaticOn)
        {
            CancelExit();
            _cancelExit = _schedule(ExitDelay, () =>
            {
                _cancelExit = null;
                _isAutomaticOn = false;
                Apply();
            });
        }
    }

    public void Toggle()
    {
        if (IsActive)
        {
            CancelExit();
            _isManual = false;
            _isAutomaticOn = false;
            _isDismissed = _isGameDetected;
        }
        else
        {
            _isManual = true;
        }

        Apply();
    }

    /// <summary>Ends it and puts everything back, for example when the app closes.</summary>
    public void Dispose()
    {
        CancelExit();
        _isManual = false;
        _isAutomaticOn = false;
        Apply();
    }

    private void Apply()
    {
        bool isActive = _isManual || _isAutomaticOn;

        if (isActive == IsActive)
            return;

        IsActive = isActive;

        if (isActive && _boostsPower)
            Boost();
        else if (!isActive)
            RestorePower();

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Boost()
    {
        if (_previousPower is not null || _power.Performance is not { } fastest || _power.Current is not { } current || current == fastest)
            return;

        // Saved first: if it crashes right after switching, the next start still knows what to put back.
        _store.Save(current);

        if (_power.Set(fastest))
            _previousPower = current;
        else
            _store.Clear();
    }

    private void RestorePower()
    {
        if (_previousPower is not { } previous)
            return;

        _power.Set(previous);
        _previousPower = null;
        _store.Clear();
    }

    private void CancelExit()
    {
        _cancelExit?.Invoke();
        _cancelExit = null;
    }
}
