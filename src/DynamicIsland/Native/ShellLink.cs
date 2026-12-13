using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace DynamicIsland.Native;

/// <summary>Reads and writes Windows shortcuts (.lnk).</summary>
internal static class ShellLink
{
    private const int MaxPath = 1024;
    private const uint RawPath = 4;

    private static readonly Guid LinkClass = new("00021401-0000-0000-C000-000000000046");

    /// <summary>Creates the shortcut, or replaces the one already there. It takes the icon of the .exe.</summary>
    public static void Write(string shortcutPath, string executablePath)
    {
        IShellLinkW link = Create();

        try
        {
            link.SetPath(executablePath);
            link.SetWorkingDirectory(Path.GetDirectoryName(executablePath) ?? "");
            link.SetIconLocation(executablePath, 0);
            ((IPersistFile)link).Save(shortcutPath, fRemember: true);
        }
        finally
        {
            Marshal.FinalReleaseComObject(link);
        }
    }

    /// <summary>What the shortcut opens, as it was stored: Windows doesn't look for a file that was moved.</summary>
    public static string ReadTarget(string shortcutPath)
    {
        IShellLinkW link = Create();

        try
        {
            ((IPersistFile)link).Load(shortcutPath, 0);
            var target = new StringBuilder(MaxPath);
            link.GetPath(target, target.Capacity, IntPtr.Zero, RawPath);
            return target.ToString();
        }
        finally
        {
            Marshal.FinalReleaseComObject(link);
        }
    }

    private static IShellLinkW Create() =>
        (IShellLinkW)Activator.CreateInstance(Type.GetTypeFromCLSID(LinkClass, throwOnError: true)!)!;

    // The order of the methods is the one of Windows: the unused ones have to stay.
    [ComImport]
    [Guid("000214F9-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int size, IntPtr findData, uint flags);
        void GetIDList(out IntPtr idList);
        void SetIDList(IntPtr idList);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder name, int size);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder directory, int size);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string directory);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder arguments, int size);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string arguments);
        void GetHotkey(out short hotkey);
        void SetHotkey(short hotkey);
        void GetShowCmd(out int showCommand);
        void SetShowCmd(int showCommand);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder iconPath, int size, out int index);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string iconPath, int index);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, int reserved);
        void Resolve(IntPtr window, uint flags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
    }
}
