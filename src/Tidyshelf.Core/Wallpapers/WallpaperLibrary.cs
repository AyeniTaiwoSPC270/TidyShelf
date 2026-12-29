using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Wallpapers;

public class WallpaperEntry
{
    public string Path { get; set; } = "";
    public string Category { get; set; } = "";
    public DateTime Added { get; set; }

    /// <summary>For live wallpapers: whether to start again at the end, and which part to show (0 to 1).</summary>
    public bool Loop { get; set; } = true;
    public double FocusX { get; set; } = 0.5;
    public double FocusY { get; set; } = 0.5;

    public string Name => System.IO.Path.GetFileNameWithoutExtension(PathText.FileName(Path));
    public bool IsLive => WallpaperLibrary.Live.Contains(PathText.Extension(Path));
}

public enum WallpaperSort { Name, Newest }

public static class WallpaperLibrary
{
    internal static readonly string[] Live = [".mp4", ".wmv", ".m4v", ".mov", ".avi", ".mkv", ".gif"];
    private static readonly string[] Still = [".jpg", ".jpeg", ".png", ".bmp"];

    public static bool IsSupported(string path) => Still.Contains(PathText.Extension(path)) || Live.Contains(PathText.Extension(path));

    /// <summary>Adds a file, or everything usable in a folder. Files are only referenced, never copied.</summary>
    public static int Add(List<WallpaperEntry> library, string path, string category, DateTime now)
    {
        var known = library.Select(e => e.Path).ToHashSet(ItemRef.PathComparer);
        var files = Directory.Exists(path)
            ? Directory.EnumerateFiles(path, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, MaxRecursionDepth = 4 })
            : [path];
        var added = files.Where(f => IsSupported(f) && known.Add(f))
            .Select(f => new WallpaperEntry { Path = f, Category = category, Added = now }).ToList();
        library.AddRange(added);
        return added.Count;
    }

    public static IEnumerable<WallpaperEntry> Find(IEnumerable<WallpaperEntry> library, string text, string? category, WallpaperSort sort, bool liveOnly = false)
    {
        var found = library.Where(e => e.Name.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase)
                                       && (category == null || e.Category == category) && (!liveOnly || e.IsLive));
        return sort == WallpaperSort.Name
            ? found.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
            : found.OrderByDescending(e => e.Added);
    }
}
