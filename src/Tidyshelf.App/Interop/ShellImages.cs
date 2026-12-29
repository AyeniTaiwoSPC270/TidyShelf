using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Tidyshelf.App.Interop;

/// <summary>Large icons and picture previews, the same ones File Explorer shows.</summary>
internal static class ShellImages
{
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(Size size, uint flags, out IntPtr bitmap);
    }

    [StructLayout(LayoutKind.Sequential)] private struct Size { public int W, H; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Bitmap { public int Type, Width, Height, Stride; public ushort Planes, BitsPixel; public IntPtr Bits; }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapHeader { public int Size, Width, Height; public short Planes, BitCount; public int Compression, SizeImage, X, Y, Used, Important; }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(string path, IntPtr context, in Guid id, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory? item);

    [DllImport("gdi32.dll")] private static extern int GetObject(IntPtr handle, int size, out Bitmap bitmap);
    [DllImport("gdi32.dll")] private static extern int GetDIBits(IntPtr dc, IntPtr bitmap, uint start, uint lines, byte[] bits, ref BitmapHeader header, uint usage);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr handle);
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr window, IntPtr dc);

    /// <summary>Null when Windows has nothing better than the ordinary icon. Call on an STA thread.</summary>
    public static BitmapSource? Get(string path, int pixels)
    {
        if (SHCreateItemFromParsingName(path, IntPtr.Zero, typeof(IShellItemImageFactory).GUID, out var factory) != 0 || factory == null) return null;
        try
        {
            if (factory.GetImage(new Size { W = pixels, H = pixels }, 0, out var handle) != 0 || handle == IntPtr.Zero) return null;
            try { return Copy(handle); }
            finally { DeleteObject(handle); }
        }
        finally { Marshal.ReleaseComObject(factory); }
    }

    /// <summary>WPF's own conversion throws the transparency away, so the pixels are copied here.</summary>
    private static BitmapSource? Copy(IntPtr handle)
    {
        if (GetObject(handle, Marshal.SizeOf<Bitmap>(), out var info) == 0 || info.Width <= 0 || info.Height == 0) return null;
        var (width, height) = (info.Width, Math.Abs(info.Height));
        var header = new BitmapHeader { Size = Marshal.SizeOf<BitmapHeader>(), Width = width, Height = -height, Planes = 1, BitCount = 32 };
        var bits = new byte[width * height * 4];
        var dc = GetDC(IntPtr.Zero);
        var read = GetDIBits(dc, handle, 0, (uint)height, bits, ref header, 0);
        ReleaseDC(IntPtr.Zero, dc);
        if (read == 0) return null;
        // Some shell extensions answer with an empty picture. The ordinary icon is better than a black square.
        if (Array.TrueForAll(bits, b => b == 0)) return null;
        var transparent = false;
        for (var i = 3; i < bits.Length && !transparent; i += 4) transparent = bits[i] != 0;
        var image = BitmapSource.Create(width, height, 96, 96, transparent ? PixelFormats.Pbgra32 : PixelFormats.Bgr32, null, bits, width * 4);
        image.Freeze();
        return image;
    }
}
