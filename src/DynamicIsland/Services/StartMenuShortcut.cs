using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using DynamicIsland.Native;

namespace DynamicIsland.Services;

/// <summary>The shortcut in the Start menu of the user.</summary>
public static class StartMenuShortcut
{
    // While developing, the Start menu is left alone.
#if DEBUG
    private static readonly bool IsDebugBuild = true;
#else
    private static readonly bool IsDebugBuild = false;
#endif

    public static string DefaultPath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), $"{AppInfo.Name}.lnk");

    /// <summary>Creates the shortcut if it is missing, and fixes it if the app was moved.</summary>
    public static void Repair()
    {
        if (!IsDebugBuild)
            Repair(DefaultPath, Environment.ProcessPath);
    }

    /// <summary>Returns false if Windows didn't allow the change.</summary>
    public static bool TrySetEnabled(bool enabled) =>
        IsDebugBuild || TrySetEnabled(enabled, DefaultPath, Environment.ProcessPath);

    internal static void Repair(string shortcutPath, string? executablePath)
    {
        // The same rule as the automatic start: no path, or another one, and it has to be written.
        if (WindowsStartup.NeedsRepair(ReadTarget(shortcutPath), executablePath))
            TrySetEnabled(true, shortcutPath, executablePath);
    }

    internal static bool TrySetEnabled(bool enabled, string shortcutPath, string? executablePath)
    {
        try
        {
            if (!enabled)
            {
                // File.Delete doesn't mind a missing file, but it does mind a missing folder.
                if (File.Exists(shortcutPath))
                    File.Delete(shortcutPath);

                return true;
            }

            if (string.IsNullOrEmpty(executablePath))
                return false;

            Directory.CreateDirectory(Path.GetDirectoryName(shortcutPath)!);
            ShellLink.Write(shortcutPath, executablePath);
            return true;
        }
        catch (Exception ex) when (ex is COMException or IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Couldn't change the Start menu shortcut: {ex.Message}");
            return false;
        }
    }

    /// <returns>null if there is no shortcut, or it can't be read.</returns>
    internal static string? ReadTarget(string shortcutPath)
    {
        try
        {
            return File.Exists(shortcutPath) ? ShellLink.ReadTarget(shortcutPath) : null;
        }
        catch (Exception ex) when (ex is COMException or IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Couldn't read the Start menu shortcut: {ex.Message}");
            return null;
        }
    }
}
