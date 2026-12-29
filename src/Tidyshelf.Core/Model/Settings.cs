namespace Tidyshelf.Core.Model;

public enum ClickMode { FollowSystem, Single, Double }
public enum MenuStyle { FollowSystem, Classic }
public enum TitleMode { Always, Hover, Never }
public enum TabSwitch { Click, Hover }
public enum TaskbarStyle { Unchanged, Transparent, Blur, Colour }
public enum StartStyle { List, Grid, Compact }
public enum IconStyle { Original, Tile, Squircle, Circle, Square }

public class BoxStyle
{
    public string Color { get; set; } = "#10143A";
    public double Opacity { get; set; } = 0.62;
    public bool FadeWhenAway { get; set; }
    public double AwayOpacity { get; set; } = 0.4;
    public string TitleFont { get; set; } = "Segoe UI";
    public double TitleSize { get; set; } = 15;
    public TitleMode Titles { get; set; } = TitleMode.Always;
    public TitleMode TabTitles { get; set; } = TitleMode.Always;
    public bool Border { get; set; } = true;
    public bool RoundedCorners { get; set; } = true;
    /// <summary>
    /// Off unless asked for: on some PCs Windows paints black instead of a blur. It was called
    /// Glass, and on by default, up to 0.3.0; the new name leaves those saved values behind.
    /// </summary>
    public bool Blur { get; set; }
    public bool ShortcutArrows { get; set; } = true;
    public bool LabelShadows { get; set; } = true;
    public string Accent { get; set; } = "#FFFFFF";
    public IconStyle Icons { get; set; }

    public BoxStyle Clone() => (BoxStyle)MemberwiseClone();
}

public class Settings
{
    public bool BoxesEnabled { get; set; } = true;
    public BoxStyle Style { get; set; } = new();
    public MenuStyle MenuStyle { get; set; }
    public ClickMode ClickMode { get; set; }
    public TabSwitch TabSwitch { get; set; }

    public bool NotifyNewIcons { get; set; } = true;
    public bool ShowNewCount { get; set; } = true;
    public bool ShortcutsReturn { get; set; } = true;

    public bool HideDesktopIcons { get; set; }
    public bool DoubleClickToHide { get; set; } = true;
    public bool ShowIconsAtStartup { get; set; } = true;
    public bool DrawToCreate { get; set; } = true;
    public bool StartWithWindows { get; set; }

    public string HoldQuickAccessKey { get; set; } = "Alt+`";
    public string ToggleQuickAccessKey { get; set; } = "Alt+T";
    public string NextPageKey { get; set; } = "Ctrl+Alt+Right";
    public string SearchKey { get; set; } = "Ctrl+Alt+Space";

    public TaskbarStyle Taskbar { get; set; }
    public string TaskbarColor { get; set; } = "#1E2430";
    public StartStyle StartStyle { get; set; }
    public string StartMenuKey { get; set; } = "";
    public List<string> Pinned { get; set; } = [];

    public string AiBaseUrl { get; set; } = "https://api.openai.com/v1";
    public string AiModel { get; set; } = "";
    public string TranslateTo { get; set; } = "English";

    public bool PetEnabled { get; set; }
    public string PetPersonality { get; set; } = "cheerful and helpful";
    public string? PetPicture { get; set; }
    public string ImageBaseUrl { get; set; } = "";
    public string ImageModel { get; set; } = "";

    public bool AvoidIcons { get; set; }
    public List<string> SearchFolders { get; set; } = [];
    public bool SnapWhenMoving { get; set; } = true;
    public bool SizeToCells { get; set; }
    public bool ShiftOverrides { get; set; } = true;
}
