using System.Windows;
using Tidyshelf.App.Interop;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement QuickActionsTab()
    {
        FrameworkElement Key(string label, string value, Action<string> set) =>
            Ui.Field(label, value, v => { set(v.Trim()); Apply(); _host.RegisterHotkeys(); });

        return Ui.Stack(
            Ui.Section(L.T("Hide and show"),
                Ui.Switch(L.T("Double-click empty desktop to hide or show icons"), Options.DoubleClickToHide, v => { Options.DoubleClickToHide = v; Apply(); }),
                Ui.Switch(L.T("Show icons and boxes at startup"), Options.ShowIconsAtStartup, v => { Options.ShowIconsAtStartup = v; Apply(); }),
                Ui.Hint(L.T("To keep one box in view, open its menu and choose \"Exclude from quick hide\"."))),
            Ui.Section(L.T("Keyboard"),
                Key(L.T("Bring boxes to the front while held"), Options.HoldQuickAccessKey, v => Options.HoldQuickAccessKey = v),
                Key(L.T("Bring boxes to the front, or send them back"), Options.ToggleQuickAccessKey, v => Options.ToggleQuickAccessKey = v),
                Key(L.T("Next page"), Options.NextPageKey, v => Options.NextPageKey = v),
                Key(L.T("Next mode"), Options.NextModeKey, v => Options.NextModeKey = v),
                Key(L.T("Search"), Options.SearchKey, v => Options.SearchKey = v),
                Ui.Hint(L.T("In a box: click an item, then press Space for a quick preview, Enter to open it, or an arrow key for the next.")),
                Ui.Hint(L.T("Type a shortcut such as Ctrl+Alt+B. Leave it empty to turn it off."))),
            Ui.Section(L.T("Mouse"),
                Ui.Switch(L.T("Draw on empty desktop to create a box"), Options.DrawToCreate, v => { Options.DrawToCreate = v; Apply(); }),
                Ui.Choice(L.T("Open items with"), [(L.T("The Windows setting"), ClickMode.FollowSystem), (L.T("One click"), ClickMode.Single), (L.T("Two clicks"), ClickMode.Double)],
                    Options.ClickMode, v => { Options.ClickMode = v; Apply(); }),
                Ui.Switch(L.T("Add \"New Tidyshelf box\" to the desktop right-click menu"), Registration.HasDesktopMenu, Registration.DesktopMenu,
                    L.T("On Windows 11 that entry is under \"Show more options\"."))));
    }
}
