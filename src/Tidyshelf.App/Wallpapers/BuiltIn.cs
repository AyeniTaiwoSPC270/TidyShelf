using System.Windows.Media.Imaging;
using Tidyshelf.Core.Wallpapers;

namespace Tidyshelf.App.Wallpapers;

/// <summary>The wallpapers that come with Tidyshelf. All are original, drawn by tools/make_wallpapers.py.</summary>
internal static class BuiltIn
{
    private static readonly string[] Scenes = ["Blue Ridge", "Ember Dusk", "Fern Valley", "Night Peaks", "Northern Lights", "Rose Dunes"];
    private static readonly Dictionary<string, BitmapSource?> Thumbnails = [];

    private static string Folder => Path.Combine(AppContext.BaseDirectory, "Wallpapers");

    public static string PathOf(string name) => Path.Combine(Folder, name + ".jpg");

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

    public static BitmapSource? Thumbnail(string name)
    {
        if (!Thumbnails.TryGetValue(name, out var picture)) Thumbnails[name] = picture = Small(PathOf(name));
        return picture;
    }
}
