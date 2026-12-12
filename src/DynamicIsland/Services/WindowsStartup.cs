using System.Diagnostics;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace DynamicIsland.Services;

/// <summary>Automatic start with the Windows session.</summary>
public static class WindowsStartup
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "DynamicIsland";

    /// <summary>If the folder of the app was moved, the key points to an .exe that is no longer there: fixes it.</summary>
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
            Debug.WriteLine($"Couldn't check starting with Windows: {ex.Message}");
        }
    }

    /// <summary>Whether the stored command doesn't open this .exe. Windows paths are case-insensitive.</summary>
    public static bool NeedsRepair(string? storedCommand, string? executablePath)
    {
        if (string.IsNullOrEmpty(executablePath))
            return false;

        string stored = storedCommand?.Trim().Trim('"') ?? "";
        return !string.Equals(stored, executablePath, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Returns false if Windows didn't allow the change.</summary>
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
            Debug.WriteLine($"Couldn't change starting with Windows: {ex.Message}");
            return false;
        }
    }
}
