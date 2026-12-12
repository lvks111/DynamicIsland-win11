using System.Diagnostics;
using DynamicIsland.Native;

namespace DynamicIsland.Services;

/// <summary>Brings the app that is playing to the front.</summary>
public static class AppActivator
{
    /// <summary>It doesn't wait or report a failure: it only writes it to the debug log.</summary>
    public static void Activate(string appId) => Task.Run(() =>
    {
        try
        {
            SourceApp app = SourceApp.Parse(appId);

            if (app.PackageFamily is not null)
                ActivatePackaged(appId);
            else if (!ActivateDesktop(app))
                Debug.WriteLine($"The window of {appId} was not found.");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Couldn't open {appId}: {ex.Message}");
        }
    });

    private static void ActivatePackaged(string appId)
    {
        // Gives the app the right to come to the front, which this one has for receiving the click.
        Win32.AllowSetForegroundWindow(Win32.ASFW_ANY);

        int result = ApplicationActivation.CreateManager().ActivateApplication(appId, null, 0, out _);

        if (result < 0)
            Debug.WriteLine($"Windows didn't activate {appId}: 0x{result:X8}");
    }

    private static bool ActivateDesktop(SourceApp app)
    {
        foreach (string name in app.ProcessNames)
        {
            Process[] processes = Process.GetProcessesByName(name);

            try
            {
                // MainWindowHandle only considers visible windows.
                IntPtr window = processes
                    .Select(process => process.MainWindowHandle)
                    .FirstOrDefault(handle => handle != IntPtr.Zero);

                if (window != IntPtr.Zero)
                {
                    Win32.BringToFront(window);
                    return true;
                }
            }
            finally
            {
                foreach (Process process in processes)
                    process.Dispose();
            }
        }

        return false;
    }
}
