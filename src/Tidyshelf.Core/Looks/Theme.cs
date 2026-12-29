using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Looks;

/// <summary>A wallpaper is "picture:" and the name of one that comes with the app, or "builtin:" and two colours to draw.</summary>
public record Theme(string Name, string Wallpaper, bool Dark, string Accent, BoxStyle Boxes)
{
    public static IReadOnlyList<Theme> BuiltIn { get; } =
    [
        With("Harbour", "Deep Lagoon", true, "#89C2D9", "#0E2233", 0.22),
        With("Fern", "Fern Valley", true, "#B7E4A8", "#14281C", 0.22),
        With("Ember", "Ember Dusk", true, "#FFB38A", "#2A1512", 0.22),
        With("Lilac", "Night Peaks", true, "#D9CCFF", "#241B3D", 0.22),
        Make("Graphite", "#101214", "#3A4048", true, "#C9D1D9", "#16181B", 0.40),
        With("Dawn", "Rose Dunes", false, "#FFF1D6", "#5B3A4A", 0.22),
    ];

    public string? Picture => Wallpaper.StartsWith("picture:", StringComparison.Ordinal) ? Wallpaper["picture:".Length..] : null;

    private static Theme With(string name, string picture, bool dark, string accent, string box, double opacity) =>
        new(name, "picture:" + picture, dark, accent, new BoxStyle { Color = box, Opacity = opacity, Accent = accent });

    private static Theme Make(string name, string from, string to, bool dark, string accent, string box, double opacity) =>
        new(name, $"builtin:{from}:{to}", dark, accent, new BoxStyle { Color = box, Opacity = opacity, Accent = accent });
}

public interface IWallpaperSetter
{
    Dictionary<string, string> Current();
    void Set(string monitor, string path);
}

public class ThemeUndo
{
    public BoxStyle Style { get; set; } = new();
    public Dictionary<string, string> Wallpapers { get; set; } = [];
}

public static class ThemeService
{
    public static void Apply(AppState state, Theme theme, string wallpaperFile, IWallpaperSetter wallpaper)
    {
        var before = wallpaper.Current();
        state.ThemeUndo = new ThemeUndo { Style = state.Settings.Style.Clone(), Wallpapers = before };
        state.Settings.Style = theme.Boxes.Clone();
        foreach (var monitor in before.Keys) wallpaper.Set(monitor, wallpaperFile);
    }

    public static bool Undo(AppState state, IWallpaperSetter wallpaper)
    {
        if (state.ThemeUndo is not { } undo) return false;
        state.Settings.Style = undo.Style;
        foreach (var (monitor, path) in undo.Wallpapers) wallpaper.Set(monitor, path);
        state.ThemeUndo = null;
        return true;
    }
}
