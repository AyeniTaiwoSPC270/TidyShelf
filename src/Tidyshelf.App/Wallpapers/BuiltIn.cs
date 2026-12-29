using System.Windows.Media.Imaging;
using Tidyshelf.Core.Wallpapers;

namespace Tidyshelf.App.Wallpapers;

/// <summary>The wallpapers that come with Tidyshelf. All are original, drawn by tools/make_wallpapers.py.</summary>
internal static class BuiltIn
{
    private static readonly string[] Scenes = ["Blue Ridge", "Ember Dusk", "Fern Valley", "Night Peaks", "Northern Lights", "Rose Dunes"];
    private static readonly Dictionary<string, BitmapSource?> Thumbnails = [];

    private static string Folder => Path.Combine(AppContext.BaseDirectory, "Wallpapers");

    /// <param name="name">The name of a wallpaper that comes with the app, or the full path of any other picture.</param>
    public static string PathOf(string name) => Path.IsPathRooted(name) ? name : Path.Combine(Folder, name + ".jpg");

    public static IReadOnlyList<WallpaperEntry> Entries() => !Directory.Exists(Folder) ? [] :
        [.. Directory.EnumerateFiles(Folder, "*.jpg").Select(f => new WallpaperEntry
        {
            Path = f, Category = Scenes.Contains(Path.GetFileNameWithoutExtension(f)) ? L.T("Landscapes") : L.T("Glass and colour"),
        })];

    /// <summary>A small copy. It may be loaded on any thread.</summary>
    public static BitmapSource? Small(string path, int width = 480)
    {
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = width;
            bitmap.UriSource = new Uri(path);
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch (Exception e) when (e is IOException or NotSupportedException or UnauthorizedAccessException or InvalidOperationException or UriFormatException or System.Runtime.InteropServices.COMException) { return null; }
    }

    /// <summary>A picture of any wallpaper. For a video it is the one File Explorer shows.</summary>
    public static Task<BitmapSource?> Preview(WallpaperEntry entry)
    {
        if (!entry.IsLive || entry.Path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase)) return Task.Run(() => Small(entry.Path));
        return FromExplorer(entry.Path);
    }

    /// <summary>The large picture File Explorer has for a file or folder.</summary>
    public static Task<BitmapSource?> FromExplorer(string path)
    {
        var done = new TaskCompletionSource<BitmapSource?>();
        var thread = new Thread(() =>
        {
            try { done.SetResult(Interop.ShellImages.Get(path, 256)); }
            catch (Exception e) when (e is System.Runtime.InteropServices.COMException or InvalidCastException or IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException) { done.SetResult(null); }
        }) { IsBackground = true, Name = "Preview" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return done.Task;
    }

    public static BitmapSource? Thumbnail(string name)
    {
        if (!Thumbnails.TryGetValue(name, out var picture)) Thumbnails[name] = picture = Small(PathOf(name));
        return picture;
    }
}
