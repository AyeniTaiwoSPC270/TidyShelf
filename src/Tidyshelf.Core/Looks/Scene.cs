using Tidyshelf.Core.Model;
using Tidyshelf.Core.Wallpapers;

namespace Tidyshelf.Core.Looks;

/// <summary>One whole look: wallpaper, box colours, the glass of the dock, Start and widgets, and the mouse pointer.</summary>
public class Scene
{
    public string Name { get; set; } = "";

    /// <summary>Only for the scenes that come with the app: "picture:" and its name, or "builtin:" and two colours to draw.</summary>
    public string? Wallpaper { get; set; }

    /// <summary>The picture on each screen.</summary>
    public Dictionary<string, string> Wallpapers { get; set; } = [];
    public WallpaperEntry? Live { get; set; }
    public BoxStyle Boxes { get; set; } = new();
    public string Glass { get; set; } = Settings.UsualGlass;
    public double GlassAmount { get; set; } = Settings.UsualGlassAmount;

    /// <summary>One of Tidyshelf's pointer sets, or empty for your own pointers.</summary>
    public string Cursors { get; set; } = "";

    public static IReadOnlyList<Scene> BuiltIn { get; } =
    [
        With("Harbour", "picture:Deep Lagoon", "#89C2D9", "#0E2233", 0.22, 0.16),
        With("Fern", "picture:Fern Valley", "#B7E4A8", "#14281C", 0.22, 0.16),
        With("Ember", "picture:Ember Dusk", "#FFB38A", "#2A1512", 0.22, 0.16),
        With("Lilac", "picture:Night Peaks", "#D9CCFF", "#241B3D", 0.22, 0.16, "Midnight"),
        With("Graphite", "builtin:#101214:#3A4048", "#C9D1D9", "#16181B", 0.40, 0.34, "Midnight"),
        With("Dawn", "picture:Rose Dunes", "#FFF1D6", "#5B3A4A", 0.22, 0.16, "Sunflower"),
    ];

    public string? Picture => Wallpaper?.StartsWith("picture:", StringComparison.Ordinal) == true ? Wallpaper["picture:".Length..] : null;

    private static Scene With(string name, string wallpaper, string accent, string colour, double boxes, double glass, string cursors = "") => new()
    {
        Name = name, Wallpaper = wallpaper, Glass = colour, GlassAmount = glass, Cursors = cursors,
        Boxes = new BoxStyle { Color = colour, Opacity = boxes, Accent = accent },
    };

    /// <summary>The look as it is now, so that it can be put back later.</summary>
    public static Scene Capture(AppState state, Dictionary<string, string> wallpapers) => new()
    {
        Name = state.SceneName, Wallpapers = wallpapers, Live = state.LiveWallpaper, Boxes = state.Settings.Style.Clone(),
        Glass = state.Settings.Glass, GlassAmount = state.Settings.GlassAmount, Cursors = state.CursorSet,
    };

    /// <summary>Sets the colours. The wallpaper and the pointer are Windows' own, so the app sets those.</summary>
    public void PutOn(AppState state)
    {
        var settings = state.Settings;
        // A scene that comes with the app only brings colours, and leaves things like icon shapes as you chose them.
        if (Wallpaper != null) (settings.Style.Color, settings.Style.Opacity, settings.Style.Accent) = (Boxes.Color, Boxes.Opacity, Boxes.Accent);
        else settings.Style = Boxes.Clone();
        (settings.Glass, settings.GlassAmount, state.SceneName) = (Glass, GlassAmount, Name);
    }

    public bool IsOn(AppState state) => state.SceneName == Name && state.Settings.Style.Color == Boxes.Color
        && Math.Abs(state.Settings.Style.Opacity - Boxes.Opacity) < 0.001 && state.Settings.Glass == Glass;

    /// <summary>Which picture goes on which of these screens. A screen that is new gets one of the others.</summary>
    public Dictionary<string, string> PicturesFor(IEnumerable<string> monitors) => Wallpapers.Count == 0 ? [] :
        monitors.ToDictionary(m => m, m => Wallpapers.GetValueOrDefault(m) ?? Wallpapers.First().Value);
}

public interface IWallpaperSetter
{
    Dictionary<string, string> Current();
    void Set(string monitor, string path);
}
