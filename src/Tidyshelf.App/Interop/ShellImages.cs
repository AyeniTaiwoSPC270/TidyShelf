using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Tidyshelf.Core.Desktop;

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

    [DllImport("shell32.dll")]
    private static extern int SHCreateItemFromIDList(IntPtr list, in Guid id, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory? item);

    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLink
    {
        void GetPath(IntPtr path, int length, IntPtr data, uint flags);
        [PreserveSig] int GetIDList(out IntPtr list);
        void SetIDList(IntPtr list);
        void GetDescription(IntPtr text, int length);
        void SetDescription(string text);
        void GetWorkingDirectory(IntPtr path, int length);
        void SetWorkingDirectory(string path);
        void GetArguments(IntPtr text, int length);
        void SetArguments(string text);
        void GetHotkey(out short key);
        void SetHotkey(short key);
        void GetShowCmd(out int show);
        void SetShowCmd(int show);
        [PreserveSig] int GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder path, int length, out int index);
    }

    /// <summary>
    /// An icon for showing at this many pixels, or null when Windows has nothing better than the
    /// ordinary one. It is fetched at twice the size, because scaling down looks smoother than
    /// many programs' own small icons. Call on an STA thread.
    /// </summary>
    public static BitmapSource? Get(string path, int pixels)
    {
        var factory = path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? TargetOf(path) : null;
        if (factory == null && (SHCreateItemFromParsingName(path, IntPtr.Zero, typeof(IShellItemImageFactory).GUID, out factory) != 0 || factory == null)) return null;
        try { return Fetch(factory, pixels * 2, mustFill: true) ?? Fetch(factory, pixels, mustFill: false); }
        finally { Marshal.ReleaseComObject(factory); }
    }

    /// <summary>The file a shortcut opens, read from the shortcut itself. Null when it opens something else, such as a store app.</summary>
    public static string? FileOf(string shortcut)
    {
        var link = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046"))!)!;
        var text = Marshal.AllocHGlobal(2048);
        try
        {
            Marshal.WriteInt16(text, 0);
            ((System.Runtime.InteropServices.ComTypes.IPersistFile)link).Load(shortcut, 0);
            ((IShellLink)link).GetPath(text, 1024, IntPtr.Zero, 0);
            return Marshal.PtrToStringUni(text) is { Length: > 0 } file ? file : null;
        }
        catch (Exception e) when (e is COMException or InvalidCastException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return null; }
        finally
        {
            Marshal.FreeHGlobal(text);
            Marshal.ReleaseComObject(link);
        }
    }

    /// <summary>
    /// What a shortcut opens, when the shortcut has no usable icon of its own. Store apps are like
    /// that: asking the shortcut itself gives a blank page.
    /// </summary>
    private static IShellItemImageFactory? TargetOf(string path)
    {
        var link = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046"))!)!;
        try
        {
            ((System.Runtime.InteropServices.ComTypes.IPersistFile)link).Load(path, 0);
            var icon = new System.Text.StringBuilder(1024);
            if (((IShellLink)link).GetIconLocation(icon, icon.Capacity, out _) == 0 && icon.Length > 0)
            {
                var file = Environment.ExpandEnvironmentVariables(icon.ToString());
                if (!Path.IsPathRooted(file) || File.Exists(file)) return null;
            }
            if (((IShellLink)link).GetIDList(out var list) != 0 || list == IntPtr.Zero) return null;
            try { return SHCreateItemFromIDList(list, typeof(IShellItemImageFactory).GUID, out var target) == 0 ? target : null; }
            finally { Marshal.FreeCoTaskMem(list); }
        }
        // A shortcut that cannot be read still has the picture Windows gives it.
        catch (Exception e) when (e is COMException or InvalidCastException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return null; }
        finally { Marshal.ReleaseComObject(link); }
    }

    private static BitmapSource? Fetch(IShellItemImageFactory factory, int pixels, bool mustFill)
    {
        if (factory.GetImage(new Size { W = pixels, H = pixels }, 0, out var handle) != 0 || handle == IntPtr.Zero) return null;
        try { return Copy(handle, mustFill); }
        finally { DeleteObject(handle); }
    }

    /// <summary>WPF's own conversion throws the transparency away, so the pixels are copied here.</summary>
    private static BitmapSource? Copy(IntPtr handle, bool mustFill)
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
        if (transparent && mustFill && !IconPixels.Fills(bits, width, height)) return null;
        var format = !transparent ? PixelFormats.Bgr32 : IconPixels.IsStraightAlpha(bits) ? PixelFormats.Bgra32 : PixelFormats.Pbgra32;
        var image = BitmapSource.Create(width, height, 96, 96, format, null, bits, width * 4);
        image.Freeze();
        return image;
    }
}
