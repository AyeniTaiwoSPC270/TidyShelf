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
        const uint icon = 0x100, linkOverlay = 0x8000, useAttributes = 0x10;
        var exists = File.Exists(item.Path) || Directory.Exists(item.Path);
        var flags = icon | (shortcutArrow && item.Kind is ItemKind.Shortcut or ItemKind.Link ? linkOverlay : 0) | (exists ? 0 : useAttributes);
        var info = new NativeShell.ShFileInfo();
        NativeShell.SHGetFileInfo(item.Path, item.Kind == ItemKind.Folder ? 0x10u : 0x80u, ref info, Marshal.SizeOf<NativeShell.ShFileInfo>(), flags);
        if (info.Icon == IntPtr.Zero) return null;
        try
        {
            var image = Imaging.CreateBitmapSourceFromHIcon(info.Icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            image.Freeze();
            return image;
        }
        finally { NativeShell.DestroyIcon(info.Icon); }
    }

    public static void Open(string path) => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });

    public static string? ShortcutTarget(ItemRef item)
    {
        if (item.Kind != ItemKind.Shortcut) return null;
        try
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null) return null;
            dynamic shell = Activator.CreateInstance(type)!;
            return (string?)shell.CreateShortcut(item.Path).TargetPath;
        }
        catch (COMException) { return null; }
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
