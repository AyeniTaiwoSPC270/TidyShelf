using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Looks;

/// <summary>Wallpaper names starting "builtin:" are drawn by the app from two colours.</summary>
public record Theme(string Name, string Wallpaper, bool Dark, string Accent, BoxStyle Boxes)
{
    public static IReadOnlyList<Theme> BuiltIn { get; } =
    [
        Make("Harbour", "#0B2A45", "#2C7DA0", true, "#89C2D9", "#0E2233", 0.82),
        Make("Fern", "#10261B", "#4F7942", true, "#B7E4A8", "#14281C", 0.82),
        Make("Ember", "#2B0F0E", "#C0552F", true, "#FFB38A", "#2A1512", 0.84),
        Make("Lilac", "#2E2250", "#8E7DBE", true, "#D9CCFF", "#241B3D", 0.8),
        Make("Graphite", "#101214", "#3A4048", true, "#C9D1D9", "#16181B", 0.9),
        Make("Dawn", "#F4A78B", "#F9E0BB", false, "#FFF1D6", "#5B3A4A", 0.62),
    ];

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
