using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DynamicIsland.Native;

/// <summary>Explorer thumbnails: the picture of the file, or its icon if it has none.</summary>
internal static class ShellThumbnail
{
    private const int SIIGBF_RESIZETOFIT = 0;

    /// <summary>null if Windows can't generate it. It may take a while: call it from a background thread.</summary>
    public static BitmapSource? Load(string path, int pixelSize)
    {
        Guid id = typeof(IShellItemImageFactory).GUID;

        if (SHCreateItemFromParsingName(path, IntPtr.Zero, ref id, out IShellItemImageFactory? factory) != 0 || factory is null)
            return null;

        try
        {
            if (factory.GetImage(new SIZE { Width = pixelSize, Height = pixelSize }, SIIGBF_RESIZETOFIT, out IntPtr bitmap) != 0)
                return null;

            try
            {
                return Convert(bitmap);
            }
            finally
            {
                DeleteObject(bitmap);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(factory);
        }
    }

    /// <summary>Copies the pixels by hand: the WPF conversion loses the transparency of the icons.</summary>
    private static BitmapSource? Convert(IntPtr bitmap)
    {
        if (GetObject(bitmap, Marshal.SizeOf<BITMAP>(), out BITMAP info) == 0)
            return null;

        var header = new BITMAPINFOHEADER
        {
            Size = Marshal.SizeOf<BITMAPINFOHEADER>(),
            Width = info.Width,

            // Negative: top to bottom, the way WPF expects them.
            Height = -info.Height,
            Planes = 1,
            BitCount = 32,
        };

        int stride = info.Width * 4;
        byte[] pixels = new byte[stride * info.Height];
        IntPtr screen = GetDC(IntPtr.Zero);

        try
        {
            if (GetDIBits(screen, bitmap, 0, (uint)info.Height, pixels, ref header, 0) == 0)
                return null;
        }
        finally
        {
            ReleaseDC(IntPtr.Zero, screen);
        }

        // With no alpha channel, it comes entirely as zero.
        bool hasAlpha = false;

        for (int i = 3; i < pixels.Length && !hasAlpha; i += 4)
            hasAlpha = pixels[i] != 0;

        PixelFormat format = hasAlpha ? PixelFormats.Pbgra32 : PixelFormats.Bgr32;
        BitmapSource image = BitmapSource.Create(info.Width, info.Height, 96, 96, format, null, pixels, stride);
        image.Freeze();
        return image;
    }

    [ComImport]
    [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig]
        int GetImage(SIZE size, int flags, out IntPtr bitmap);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE
    {
        public int Width;
        public int Height;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAP
    {
        public int Type;
        public int Width;
        public int Height;
        public int WidthBytes;
        public ushort Planes;
        public ushort BitsPixel;
        public IntPtr Bits;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAPINFOHEADER
    {
        public int Size;
        public int Width;
        public int Height;
        public short Planes;
        public short BitCount;
        public int Compression;
        public int SizeImage;
        public int XPelsPerMeter;
        public int YPelsPerMeter;
        public int ColorsUsed;
        public int ColorsImportant;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(string path, IntPtr context, ref Guid id, out IShellItemImageFactory? item);

    [DllImport("gdi32.dll", EntryPoint = "GetObjectW")]
    private static extern int GetObject(IntPtr handle, int size, out BITMAP bitmap);

    [DllImport("gdi32.dll")]
    private static extern int GetDIBits(
        IntPtr hdc, IntPtr bitmap, uint start, uint lines, byte[] bits, ref BITMAPINFOHEADER info, uint usage);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr handle);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);
}
