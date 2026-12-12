using System.Diagnostics;
using System.Windows.Threading;
using Microsoft.Win32;
using Windows.Networking.Connectivity;

namespace DynamicIsland.Services;

/// <summary>Avisa cuando el equipo vuelve de la suspensión o recupera internet. Solo con eventos de Windows.</summary>
public sealed class ConnectionWatcher(Dispatcher dispatcher) : IDisposable
{
    private bool _isRunning;

    /// <summary>Se lanza en el hilo de la interfaz. Puede repetirse varias veces seguidas.</summary>
    public event Action? Restored;

    public void Start()
    {
        _isRunning = true;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;

        try
        {
            NetworkInformation.NetworkStatusChanged += OnNetworkStatusChanged;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"No se puede vigilar la conexión: {ex.Message}");
        }
    }

    public void Stop()
    {
        if (!_isRunning)
            return;

        _isRunning = false;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;

        try
        {
            NetworkInformation.NetworkStatusChanged -= OnNetworkStatusChanged;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"No se pudo dejar de vigilar la conexión: {ex.Message}");
        }
    }

    public void Dispose() => Stop();

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume)
            Notify();
    }

    private void OnNetworkStatusChanged(object sender)
    {
        try
        {
            if (NetworkInformation.GetInternetConnectionProfile()?.GetNetworkConnectivityLevel() == NetworkConnectivityLevel.InternetAccess)
                Notify();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"No se pudo leer el estado de la conexión: {ex.Message}");
        }
    }

    private void Notify() => dispatcher.BeginInvoke(() =>
    {
        if (_isRunning)
            Restored?.Invoke();
    });
}
