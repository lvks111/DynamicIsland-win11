using DynamicIsland.Native;

namespace DynamicIsland.Services;

/// <summary>Follows the foreground window and its size or position changes. No polling.</summary>
public sealed class ForegroundWatcher : IDisposable
{
    // Kept in fields: if the collector took the delegates away, Windows would call freed memory.
    private readonly WindowEvents.WinEventProc _onForeground;
    private readonly WindowEvents.WinEventProc _onLocation;
    private IntPtr _foregroundHook;
    private IntPtr _locationHook;

    public ForegroundWatcher()
    {
        // The real window is queried: the event sometimes arrives through an internal window of the app.
        _onForeground = (_, _, _, _, _, _, _) => Follow(WindowEvents.Foreground);
        _onLocation = OnLocationChange;
    }

    /// <summary>Foreground window of another app; IntPtr.Zero if there is none.</summary>
    public IntPtr Current { get; private set; }

    /// <summary>The foreground window changed, or it moved or changed size.</summary>
    public event EventHandler? Changed;

    /// <summary>Only the foreground window changed.</summary>
    public event EventHandler? Switched;

    public void Start()
    {
        _foregroundHook = WindowEvents.Hook(WindowEvents.EVENT_SYSTEM_FOREGROUND, _onForeground);
        Follow(WindowEvents.Foreground);
    }

    private void Follow(IntPtr hwnd)
    {
        if (hwnd == Current)
            return;

        Current = hwnd;

        // Only the movements of the thread of that window: Windows doesn't even report the others.
        WindowEvents.Unhook(_locationHook);
        _locationHook = IntPtr.Zero;

        if (hwnd != IntPtr.Zero)
        {
            uint thread = WindowEvents.GetThread(hwnd, out uint process);
            _locationHook = WindowEvents.Hook(WindowEvents.EVENT_OBJECT_LOCATIONCHANGE, _onLocation, process, thread);
        }

        Switched?.Invoke(this, EventArgs.Empty);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnLocationChange(IntPtr hook, uint eventType, IntPtr hwnd, int objectId, int childId, uint thread, uint time)
    {
        // The same thread also reports the text cursor and internal controls: they are discarded right away.
        if (hwnd != Current || objectId != WindowEvents.OBJID_WINDOW || childId != WindowEvents.CHILDID_SELF)
            return;

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        WindowEvents.Unhook(_foregroundHook);
        WindowEvents.Unhook(_locationHook);
        _foregroundHook = IntPtr.Zero;
        _locationHook = IntPtr.Zero;
    }
}
