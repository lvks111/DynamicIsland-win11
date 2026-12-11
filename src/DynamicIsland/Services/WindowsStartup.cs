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

    /// <summary>Si la carpeta de la app se movió, la clave apunta a un .exe que ya no está: la corrige.</summary>
    public static void RepairPath()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKey);

            if (NeedsRepair(key?.GetValue(ValueName) as string, Environment.ProcessPath))
                TrySetEnabled(true);
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
        {
            Debug.WriteLine($"No se pudo revisar el inicio con Windows: {ex.Message}");
        }
    }

    /// <summary>Si el comando guardado no abre este .exe. Windows no distingue mayúsculas en las rutas.</summary>
    public static bool NeedsRepair(string? storedCommand, string? executablePath)
    {
        if (string.IsNullOrEmpty(executablePath))
            return false;

        string stored = storedCommand?.Trim().Trim('"') ?? "";
        return !string.Equals(stored, executablePath, StringComparison.OrdinalIgnoreCase);
    }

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
