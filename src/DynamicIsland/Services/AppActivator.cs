using System.Diagnostics;
using DynamicIsland.Native;

namespace DynamicIsland.Services;

/// <summary>Trae al frente la app que está sonando.</summary>
public static class AppActivator
{
    /// <summary>No espera ni avisa si falla: solo lo anota en el log de depuración.</summary>
    public static void Activate(string appId) => Task.Run(() =>
    {
        try
        {
            SourceApp app = SourceApp.Parse(appId);

            if (app.PackageFamily is not null)
                ActivatePackaged(appId);
            else if (!ActivateDesktop(app))
                Debug.WriteLine($"No se encontró la ventana de {appId}.");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"No se pudo abrir {appId}: {ex.Message}");
        }
    });

    private static void ActivatePackaged(string appId)
    {
        // Cede a la app el derecho a ponerse al frente, que esta tiene por haber recibido el clic.
        Win32.AllowSetForegroundWindow(Win32.ASFW_ANY);

        int result = ApplicationActivation.CreateManager().ActivateApplication(appId, null, 0, out _);

        if (result < 0)
            Debug.WriteLine($"Windows no activó {appId}: 0x{result:X8}");
    }

    private static bool ActivateDesktop(SourceApp app)
    {
        foreach (string name in app.ProcessNames)
        {
            Process[] processes = Process.GetProcessesByName(name);

            try
            {
                // MainWindowHandle solo considera ventanas visibles.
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
