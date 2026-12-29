using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Tidyshelf.Core.Model;
using Rect = Tidyshelf.Core.Model.Rect;

namespace Tidyshelf.App.Interop;

internal static class Shell
{
    public static ImageSource? Icon(ItemRef item, bool shortcutArrow)
    {
        if (item.Path == ItemRef.RecycleBin) return Stock(31);
        const uint icon = 0x100, linkOverlay = 0x8000, useAttributes = 0x10;
        var exists = File.Exists(item.Path) || Directory.Exists(item.Path);
        var flags = icon | (shortcutArrow && item.Kind is ItemKind.Shortcut or ItemKind.Link ? linkOverlay : 0) | (exists ? 0 : useAttributes);
        var info = new NativeShell.ShFileInfo();
        NativeShell.SHGetFileInfo(item.Path, item.Kind == ItemKind.Folder ? 0x10u : 0x80u, ref info, Marshal.SizeOf<NativeShell.ShFileInfo>(), flags);
        return Take(info.Icon);
    }

    private static ImageSource? Stock(uint id)
    {
        var info = new NativeShell.ShStockIconInfo { Size = (uint)Marshal.SizeOf<NativeShell.ShStockIconInfo>() };
        return NativeShell.SHGetStockIconInfo(id, 0x100, ref info) == 0 ? Take(info.Icon) : null;
    }

    private static ImageSource? Take(IntPtr icon)
    {
        if (icon == IntPtr.Zero) return null;
        try
        {
            var image = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            image.Freeze();
            return image;
        }
        finally { NativeShell.DestroyIcon(icon); }
    }

    /// <summary>The Recycle Bin is not a file, so it has a name of its own.</summary>
    public static string NameOf(string path) => path == ItemRef.RecycleBin ? L.T("Recycle Bin") : PathText.DisplayName(path);

    public static bool Exists(string path) => path == ItemRef.RecycleBin || File.Exists(path) || Directory.Exists(path);

    public static void Open(string path) => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });

    public static string? ShortcutTarget(ItemRef item)
    {
        if (item.Kind != ItemKind.Shortcut) return null;
        try
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null) return ShellImages.FileOf(item.Path);
            dynamic shell = Activator.CreateInstance(type)!;
            return (string?)shell.CreateShortcut(item.Path).TargetPath;
        }
        // One shortcut that cannot be read must not stop the rest from being sorted.
        catch (Exception e) when (e is COMException or NotImplementedException or InvalidCastException or IOException or UnauthorizedAccessException
            or ArgumentException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException) { return ShellImages.FileOf(item.Path); }
    }

    /// <summary>Whether Explorer is set to open items with a single click.</summary>
    public static bool SystemUsesSingleClick
    {
        get
        {
            NativeShell.SHGetSettings(out var flags, 0x80 /* SSF_DOUBLECLICKINWEBVIEW */);
            return (flags & (1 << 5)) == 0;
        }
    }

    public static double Scale => NativeShell.GetDpiForSystem() / 96.0;

    /// <summary>Working areas of all monitors in device-independent units.</summary>
    public static IReadOnlyList<Rect> Screens()
    {
        var scale = Scale;
        return System.Windows.Forms.Screen.AllScreens
            .OrderByDescending(s => s.Primary)
            .Select(s => s.WorkingArea)
            .Select(a => new Rect(a.X / scale, a.Y / scale, a.Width / scale, a.Height / scale))
            .ToList();
    }
}
