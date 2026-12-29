using System.Windows;
using System.Windows.Controls;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement QuickActionsTab()
    {
        StackPanel Key(string label, string value, Action<string> set) =>
            Ui.Field(label, value, v => { set(v.Trim()); Apply(); _host.RegisterHotkeys(); });

        var folders = new StackPanel();
        foreach (var folder in Options.SearchFolders.ToList())
            folders.Children.Add(Ui.Row(Ui.Text(folder), Ui.Button(L.T("Remove"), () => { Options.SearchFolders.Remove(folder); Apply(); Reload(); })));

        return Ui.Stack(
            Ui.Heading(L.T("Also search these folders")),
            folders,
            Ui.Button(L.T("Add folder"), () =>
            {
                var dialog = new Microsoft.Win32.OpenFolderDialog();
                if (dialog.ShowDialog() != true) return;
                Options.SearchFolders.Add(dialog.FolderName);
                Apply();
                Reload();
            }),
            Ui.Heading(L.T("Keyboard shortcuts (empty turns one off)")),
            Key(L.T("Hold for quick access"), Options.HoldQuickAccessKey, v => Options.HoldQuickAccessKey = v),
            Key(L.T("Toggle quick access"), Options.ToggleQuickAccessKey, v => Options.ToggleQuickAccessKey = v),
            Key(L.T("Next page"), Options.NextPageKey, v => Options.NextPageKey = v),
            Key(L.T("Search"), Options.SearchKey, v => Options.SearchKey = v),
            Ui.Heading(L.T("Mouse")),
            Ui.Choice(L.T("Open items with"), [(L.T("The Windows setting"), ClickMode.FollowSystem), (L.T("One click"), ClickMode.Single), (L.T("Two clicks"), ClickMode.Double)],
                Options.ClickMode, v => { Options.ClickMode = v; Apply(); }),
            Ui.Check(L.T("Double-click empty desktop to hide or show icons"), Options.DoubleClickToHide, v => { Options.DoubleClickToHide = v; Apply(); }),
            Ui.Check(L.T("Draw on empty desktop to create a box"), Options.DrawToCreate, v => { Options.DrawToCreate = v; Apply(); }),
            Ui.Heading(L.T("Startup")),
            Ui.Check(L.T("Show icons and boxes at startup"), Options.ShowIconsAtStartup, v => { Options.ShowIconsAtStartup = v; Apply(); }),
            Ui.Check(L.T("Start with Windows"), Options.StartWithWindows, v => { Registration.StartWithWindows(v); Options.StartWithWindows = v; Apply(); }),
            Ui.Check(L.T("Add \"New Tidyshelf box\" to the desktop right-click menu"), Registration.HasDesktopMenu, Registration.DesktopMenu),
            Ui.Text(L.T("On Windows 11 that entry is under \"Show more options\".")));
    }
}
