using System.Runtime.InteropServices;

namespace Tidyshelf.App.Wallpapers;

/// <summary>Windows' own per-monitor wallpaper interface.</summary>
internal static class DesktopWallpaper
{
    [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDesktopWallpaper
    {
        void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? monitor, [MarshalAs(UnmanagedType.LPWStr)] string path);
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor);
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetMonitorDevicePathAt(uint index);
        uint GetMonitorDevicePathCount();
        void GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitor, out Area area);
        void SetBackgroundColor(uint colour);
        uint GetBackgroundColor();
        void SetPosition(int position);
        int GetPosition();
    }

    [StructLayout(LayoutKind.Sequential)] private struct Area { public int Left, Top, Right, Bottom; }

    [ComImport, Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD")]
    private class DesktopWallpaperClass;

    private static IDesktopWallpaper Create() => (IDesktopWallpaper)new DesktopWallpaperClass();

    public static IReadOnlyList<string> Monitors()
    {
        var api = Create();
        return Enumerable.Range(0, (int)api.GetMonitorDevicePathCount()).Select(i => api.GetMonitorDevicePathAt((uint)i)).ToList();
    }

    public static Dictionary<string, string> Current()
    {
        var api = Create();
        return Monitors().ToDictionary(m => m, api.GetWallpaper);
    }

    /// <summary>The picture on each connected monitor, where that monitor is, and how the picture is fitted.</summary>
    public static List<(string Path, System.Drawing.Rectangle Area, int Position)> Shown()
    {
        var api = Create();
        var position = api.GetPosition();
        var result = new List<(string, System.Drawing.Rectangle, int)>();
        foreach (var monitor in Monitors())
        {
            // Windows also lists monitors that are no longer plugged in, and refuses to say where they are.
            try
            {
                api.GetMonitorRECT(monitor, out var a);
                if (a.Right > a.Left) result.Add((api.GetWallpaper(monitor), System.Drawing.Rectangle.FromLTRB(a.Left, a.Top, a.Right, a.Bottom), position));
            }
            catch (COMException) { }
        }
        return result;
    }

    public static void Set(string? monitor, string path) => Create().SetWallpaper(monitor, path);
}
