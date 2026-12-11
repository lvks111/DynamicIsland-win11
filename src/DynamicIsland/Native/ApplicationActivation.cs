using System.Runtime.InteropServices;

namespace DynamicIsland.Native;

/// <summary>Interfaz COM de Windows para abrir apps de la Tienda.</summary>
internal static class ApplicationActivation
{
    private static readonly Guid ManagerClass = new("45BA127D-10A8-46EA-8AB7-56EA9078943C");

    public static IApplicationActivationManager CreateManager() =>
        (IApplicationActivationManager)Activator.CreateInstance(Type.GetTypeFromCLSID(ManagerClass, throwOnError: true)!)!;

    [ComImport]
    [Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IApplicationActivationManager
    {
        [PreserveSig]
        int ActivateApplication(
            [MarshalAs(UnmanagedType.LPWStr)] string appUserModelId,
            [MarshalAs(UnmanagedType.LPWStr)] string? arguments,
            int options,
            out uint processId);
    }
}
