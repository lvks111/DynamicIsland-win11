using System.Diagnostics;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace DynamicIsland.Services;

/// <summary>Inicio automático con la sesión de Windows.</summary>
public static class WindowsStartup
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "DynamicIsland";

    /// <summary>Devuelve false si Windows no permitió el cambio.</summary>
    public static bool TrySetEnabled(bool enabled)
    {
        try
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey);

            if (enabled)
                key.SetValue(ValueName, $"\"{Environment.ProcessPath}\"");
            else
                key.DeleteValue(ValueName, throwOnMissingValue: false);

            return true;
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
        {
            Debug.WriteLine($"No se pudo cambiar el inicio con Windows: {ex.Message}");
            return false;
        }
    }
}
