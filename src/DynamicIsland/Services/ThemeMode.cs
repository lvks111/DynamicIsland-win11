using System.Diagnostics;
using System.Security;
using System.Windows.Threading;
using DynamicIsland.Native;
using Microsoft.Win32;

namespace DynamicIsland.Services;

public interface IThemeMode
{
    bool IsDark { get; }

    /// <summary>From here or from the settings of Windows.</summary>
    event EventHandler? Changed;

    void SetDark(bool isDark);
}

/// <summary>Dark or light mode of Windows and of the apps.</summary>
public sealed class ThemeMode : IThemeMode, IDisposable
{
    private const string Personalize = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string AppsValue = "AppsUseLightTheme";
    private const string SystemValue = "SystemUsesLightTheme";

    private readonly Dispatcher _dispatcher;
    private bool _isRunning;

    public ThemeMode(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public bool IsDark { get; private set; }

    public event EventHandler? Changed;

    public void Start()
    {
        if (_isRunning)
            return;

        _isRunning = true;
        IsDark = ReadIsDark();
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    public void Stop()
    {
        if (!_isRunning)
            return;

        _isRunning = false;
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
    }

    public void Dispose() => Stop();

    public void SetDark(bool isDark)
    {
        try
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(Personalize);
            int light = isDark ? 0 : 1;
            key.SetValue(AppsValue, light, RegistryValueKind.DWord);
            key.SetValue(SystemValue, light, RegistryValueKind.DWord);
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or System.IO.IOException)
        {
            Debug.WriteLine($"Couldn't change the theme: {ex.Message}");
            return;
        }

        Refresh();

        // A window that doesn't answer would hold the island.
        Task.Run(SystemState.BroadcastThemeChange);
    }

    /// <summary>Dark if the apps are: it is what the settings of Windows call the mode.</summary>
    public static bool ReadIsDark()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(Personalize);
            return key?.GetValue(AppsValue) is int light && light == 0;
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or System.IO.IOException)
        {
            return false;
        }
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e) =>
        _dispatcher.BeginInvoke(() =>
        {
            if (_isRunning)
                Refresh();
        });

    private void Refresh()
    {
        bool isDark = ReadIsDark();

        if (isDark == IsDark)
            return;

        IsDark = isDark;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
