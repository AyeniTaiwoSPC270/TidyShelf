namespace Tidyshelf.Core.Model;

public enum ClickMode { FollowSystem, Single, Double }
public enum MenuStyle { FollowSystem, Classic }
public enum TitleMode { Always, Hover, Never }
public enum TabSwitch { Click, Hover }
public enum IconStyle { Original, Tile, Squircle, Circle, Square }

public class BoxStyle
{
    public string Color { get; set; } = "#FFFFFF";
    /// <summary>How much of the colour is in the glass.</summary>
    public double Opacity { get; set; } = 0.06;
    public bool FadeWhenAway { get; set; }
    public double AwayOpacity { get; set; } = 0.4;
    public string TitleFont { get; set; } = "Segoe UI";
    public double TitleSize { get; set; } = 15;
    public TitleMode Titles { get; set; } = TitleMode.Always;
    public TitleMode TabTitles { get; set; } = TitleMode.Always;
    public bool Border { get; set; } = true;
    public bool RoundedCorners { get; set; } = true;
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

    public const string UsualGlass = "#10143A";
    public const double UsualGlassAmount = 0.08;
    /// <summary>The colour in the glass of the dock, Start and widgets, and how much of it.</summary>
    public string Glass { get; set; } = UsualGlass;
    public double GlassAmount { get; set; } = UsualGlassAmount;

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
    public string NextModeKey { get; set; } = "Ctrl+Alt+M";

    /// <summary>Tidyshelf's dock and Start menu in place of the Windows taskbar and Start menu.</summary>
    public bool Makeover { get; set; }
    public List<string> DockPins { get; set; } = [];
    /// <summary>Apps pinned in the Start menu.</summary>
    public List<string> Pinned { get; set; } = [];
    public bool PinsFilled { get; set; }

    /// <summary>Pauses a live wallpaper while the battery saver of Windows is on.</summary>
    public bool PauseToSaveBattery { get; set; }

    public bool AvoidIcons { get; set; }
    public List<string> SearchFolders { get; set; } = [];
    public bool SnapWhenMoving { get; set; } = true;
    public bool SizeToCells { get; set; }
    public bool ShiftOverrides { get; set; } = true;
}
