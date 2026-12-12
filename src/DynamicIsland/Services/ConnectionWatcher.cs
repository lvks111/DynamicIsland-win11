using System.Diagnostics;
using System.Windows.Threading;
using Microsoft.Win32;
using Windows.Networking.Connectivity;

namespace DynamicIsland.Services;

/// <summary>Reports when the computer wakes up or gets internet back. Only with Windows events.</summary>
public sealed class ConnectionWatcher(Dispatcher dispatcher) : IDisposable
{
    private bool _isRunning;

    /// <summary>Raised on the UI thread. It can be repeated several times in a row.</summary>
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
            Debug.WriteLine($"Can't watch the connection: {ex.Message}");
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
            Debug.WriteLine($"Couldn't stop watching the connection: {ex.Message}");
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
            Debug.WriteLine($"Couldn't read the state of the connection: {ex.Message}");
        }
    }

    private void Notify() => dispatcher.BeginInvoke(() =>
    {
        if (_isRunning)
            Restored?.Invoke();
    });
}
