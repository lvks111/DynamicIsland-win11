using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Windows;
using ComDataObject = System.Runtime.InteropServices.ComTypes.IDataObject;

namespace DynamicIsland.Native;

/// <summary>Archivos que se arrastran sin existir en el disco, como las imágenes de un navegador.</summary>
internal static class VirtualFile
{
    public const string DescriptorFormat = "FileGroupDescriptorW";
    public const string ContentsFormat = "FileContents";

    // FILEGROUPDESCRIPTORW: una cantidad y luego un FILEDESCRIPTORW por archivo, que termina con el nombre.
    private const int CountSize = 4;
    private const int NameOffset = 72;
    private const int NameSize = 520;
    private const int DescriptorSize = CountSize + NameOffset + NameSize;

    /// <summary>Nombre del primer archivo; null si no hay ninguno.</summary>
    public static string? ReadName(System.Windows.IDataObject data)
    {
        if (data.GetData(DescriptorFormat) is not MemoryStream stream || stream.Length < DescriptorSize)
            return null;

        string name = Encoding.Unicode.GetString(stream.ToArray(), CountSize + NameOffset, NameSize);
        int end = name.IndexOf('\0');
        return end >= 0 ? name[..end] : name;
    }

    public static byte[] CreateDescriptor(string fileName)
    {
        byte[] descriptor = new byte[DescriptorSize];
        descriptor[0] = 1;

        // Siempre queda al menos un carácter nulo al final.
        int length = Math.Min(fileName.Length, NameSize / 2 - 1);
        Encoding.Unicode.GetBytes(fileName, 0, length, descriptor, CountSize + NameOffset);
        return descriptor;
    }

    /// <summary>Contenido del primer archivo; null si no se pudo leer.</summary>
    public static byte[]? ReadContents(System.Windows.IDataObject data)
    {
        // WPF no deja elegir cuál archivo leer, y los navegadores exigen indicar el primero.
        if (data is not ComDataObject source)
            return null;

        var format = new FORMATETC
        {
            cfFormat = (short)DataFormats.GetDataFormat(ContentsFormat).Id,
            dwAspect = DVASPECT.DVASPECT_CONTENT,
            lindex = 0,
            tymed = TYMED.TYMED_ISTREAM | TYMED.TYMED_HGLOBAL,
        };

        source.GetData(ref format, out STGMEDIUM medium);

        try
        {
            return medium.tymed switch
            {
                TYMED.TYMED_ISTREAM => ReadStream(medium.unionmember),
                TYMED.TYMED_HGLOBAL => ReadGlobal(medium.unionmember),
                _ => null,
            };
        }
        finally
        {
            ReleaseStgMedium(ref medium);
        }
    }

    private static byte[] ReadStream(IntPtr pointer)
    {
        var stream = (IStream)Marshal.GetObjectForIUnknown(pointer);
        IntPtr readCount = Marshal.AllocCoTaskMem(sizeof(int));

        try
        {
            using var result = new MemoryStream();
            byte[] buffer = new byte[81920];

            // El navegador puede entregar el flujo ya leído hasta el final.
            stream.Seek(0, 0, IntPtr.Zero);

            while (true)
            {
                stream.Read(buffer, buffer.Length, readCount);
                int count = Marshal.ReadInt32(readCount);

                if (count == 0)
                    return result.ToArray();

                result.Write(buffer, 0, count);
            }
        }
        finally
        {
            Marshal.FreeCoTaskMem(readCount);
            Marshal.ReleaseComObject(stream);
        }
    }

    private static byte[]? ReadGlobal(IntPtr handle)
    {
        IntPtr pointer = GlobalLock(handle);

        if (pointer == IntPtr.Zero)
            return null;

        try
        {
            byte[] bytes = new byte[(int)GlobalSize(handle)];
            Marshal.Copy(pointer, bytes, 0, bytes.Length);
            return bytes;
        }
        finally
        {
            GlobalUnlock(handle);
        }
    }

    [DllImport("ole32.dll")]
    private static extern void ReleaseStgMedium(ref STGMEDIUM medium);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GlobalLock(IntPtr handle);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalUnlock(IntPtr handle);

    [DllImport("kernel32.dll")]
    private static extern nuint GlobalSize(IntPtr handle);
}
