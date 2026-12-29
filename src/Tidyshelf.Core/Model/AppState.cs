using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Rules;
using Tidyshelf.Core.Wallpapers;
using Tidyshelf.Core.Widgets;

namespace Tidyshelf.Core.Model;

public class AppState
{
    public Layout Layout { get; set; } = new();
    public List<Rule> Rules { get; set; } = [];
    public List<ItemType> CustomTypes { get; set; } = [];
    public Settings Settings { get; set; } = new();
    public int Version { get; set; } = 1;

    /// <summary>Position and options of the automatic "Desktop" box. Its items are not saved meaningfully.</summary>
    public Box? DesktopBox { get; set; }

    /// <summary>What "Tidy my desktop" added, so it can be undone, even after a restart.</summary>
    public Desktop.TidyUndo? Tidied { get; set; }

    public Dictionary<string, WidgetState> Widgets { get; set; } = [];
    public List<StickyNote> Notes { get; set; } = [];

    /// <summary>Extra time zones shown by the clock, as system time zone ids.</summary>
    public List<string> ClockZones { get; set; } = [];
    public City? WeatherCity { get; set; }

    public List<WallpaperEntry> Wallpapers { get; set; } = [];

    /// <summary>The wallpaper on each monitor before Tidyshelf first changed it.</summary>
    public Dictionary<string, string> PreviousWallpapers { get; set; } = [];

    public WallpaperEntry? LiveWallpaper { get; set; }

    public ThemeUndo? ThemeUndo { get; set; }
    public CursorBackup CursorBackup { get; set; } = new();

    public List<Event> Events { get; set; } = [];
    public List<Todo> Todos { get; set; } = [];
    public DateTime? RemindersCheckedAt { get; set; }

    /// <summary>Desktop items seen before, so only genuinely new ones are announced.</summary>
    public List<string> KnownDesktopItems { get; set; } = [];

    public static AppState CreateDefault() => new() { Layout = Layout.CreateDefault() };
}
