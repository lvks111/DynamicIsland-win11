using System.Runtime.InteropServices;
using System.Text;

namespace DynamicIsland.Native;

/// <summary>Power plans and the power modes of Windows 11, without starting powercfg.exe.</summary>
internal static class PowerApi
{
    private const uint AccessScheme = 16;
    private const uint ErrorNoMoreItems = 259;

    /// <summary>Overlay mode in use; null if this Windows has none.</summary>
    public static Guid? GetOverlay() => PowerGetEffectiveOverlayScheme(out Guid overlay) == 0 ? overlay : null;

    public static bool SetOverlay(Guid overlay) => PowerSetActiveOverlayScheme(overlay) == 0;

    public static Guid? GetActivePlan()
    {
        if (PowerGetActiveScheme(IntPtr.Zero, out IntPtr pointer) != 0)
            return null;

        try
        {
            return Marshal.PtrToStructure<Guid>(pointer);
        }
        finally
        {
            LocalFree(pointer);
        }
    }

    public static bool SetActivePlan(Guid plan) => PowerSetActiveScheme(IntPtr.Zero, ref plan) == 0;

    public static List<Guid> GetPlans()
    {
        var plans = new List<Guid>();
        var buffer = new byte[16];

        for (uint index = 0; ; index++)
        {
            uint size = (uint)buffer.Length;
            uint result = PowerEnumerate(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, AccessScheme, index, buffer, ref size);

            if (result == ErrorNoMoreItems || result != 0)
                return plans;

            plans.Add(new Guid(buffer));
        }
    }

    /// <summary>In the language of Windows; null if it can't be read.</summary>
    public static string? GetPlanName(Guid plan)
    {
        uint size = 0;

        if (PowerReadFriendlyName(IntPtr.Zero, ref plan, IntPtr.Zero, IntPtr.Zero, null, ref size) != 0 || size == 0)
            return null;

        var buffer = new byte[size];

        if (PowerReadFriendlyName(IntPtr.Zero, ref plan, IntPtr.Zero, IntPtr.Zero, buffer, ref size) != 0)
            return null;

        return Encoding.Unicode.GetString(buffer).TrimEnd('\0');
    }

    [DllImport("powrprof.dll")]
    private static extern uint PowerGetEffectiveOverlayScheme(out Guid overlay);

    [DllImport("powrprof.dll")]
    private static extern uint PowerSetActiveOverlayScheme(Guid overlay);

    [DllImport("powrprof.dll")]
    private static extern uint PowerGetActiveScheme(IntPtr rootKey, out IntPtr scheme);

    [DllImport("powrprof.dll")]
    private static extern uint PowerSetActiveScheme(IntPtr rootKey, ref Guid scheme);

    [DllImport("powrprof.dll")]
    private static extern uint PowerEnumerate(
        IntPtr rootKey, IntPtr scheme, IntPtr subGroup, uint access, uint index, byte[] buffer, ref uint size);

    [DllImport("powrprof.dll")]
    private static extern uint PowerReadFriendlyName(
        IntPtr rootKey, ref Guid scheme, IntPtr subGroup, IntPtr setting, byte[]? buffer, ref uint size);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr memory);
}
