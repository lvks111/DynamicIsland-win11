using DynamicIsland.Native;

namespace DynamicIsland.Services;

/// <summary>Sigue la ventana en primer plano y sus cambios de tamaño o posición. Sin polling.</summary>
public sealed class ForegroundWatcher : IDisposable
{
    // Se guardan en campos: si el recolector se llevara los delegados, Windows llamaría a memoria liberada.
    private readonly WindowEvents.WinEventProc _onForeground;
    private readonly WindowEvents.WinEventProc _onLocation;
    private IntPtr _foregroundHook;
    private IntPtr _locationHook;

    public ForegroundWatcher()
    {
        // Se consulta la ventana real: el aviso a veces llega por una ventana interna de la app.
        _onForeground = (_, _, _, _, _, _, _) => Follow(WindowEvents.Foreground);
        _onLocation = OnLocationChange;
    }

    /// <summary>Ventana en primer plano de otra app; IntPtr.Zero si no hay.</summary>
    public IntPtr Current { get; private set; }

    /// <summary>Cambió la ventana en primer plano, o se movió o cambió de tamaño.</summary>
    public event EventHandler? Changed;

    /// <summary>Solo cambió la ventana en primer plano.</summary>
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

        // Solo los movimientos del hilo de esa ventana: Windows ni siquiera avisa de los demás.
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
        // El mismo hilo también avisa del cursor de texto y de controles internos: se descartan enseguida.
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
