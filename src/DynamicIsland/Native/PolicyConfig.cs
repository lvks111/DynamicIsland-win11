using System.Runtime.InteropServices;

namespace DynamicIsland.Native;

/// <summary>The interface the Sound settings of Windows use to choose the default device. Not documented.</summary>
internal static class PolicyConfig
{
    private static readonly Guid ClientClass = new("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9");

    /// <summary>For console, multimedia and communications. Returns false if Windows didn't allow it.</summary>
    public static bool SetDefaultEndpoint(string deviceId)
    {
        var config = (IPolicyConfig)Activator.CreateInstance(Type.GetTypeFromCLSID(ClientClass, throwOnError: true)!)!;

        try
        {
            bool ok = true;

            for (int role = 0; role < 3; role++)
                ok &= config.SetDefaultEndpoint(deviceId, role) == 0;

            return ok;
        }
        finally
        {
            Marshal.FinalReleaseComObject(config);
        }
    }

    // The order of the methods is the one of Windows: the unused ones have to stay.
    [ComImport]
    [Guid("F8679F50-850A-41CF-9C72-430F290290C8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr format);
        [PreserveSig] int GetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int isDefault, IntPtr format);
        [PreserveSig] int ResetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId);
        [PreserveSig] int SetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr endpointFormat, IntPtr mixFormat);
        [PreserveSig] int GetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int isDefault, IntPtr defaultPeriod, IntPtr minimumPeriod);
        [PreserveSig] int SetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr period);
        [PreserveSig] int GetShareMode([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr mode);
        [PreserveSig] int SetShareMode([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr mode);
        [PreserveSig] int GetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr key, IntPtr value);
        [PreserveSig] int SetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr key, IntPtr value);
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int role);
        [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int isVisible);
    }
}
