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
    }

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

    public static void Set(string? monitor, string path) => Create().SetWallpaper(monitor, path);
}
