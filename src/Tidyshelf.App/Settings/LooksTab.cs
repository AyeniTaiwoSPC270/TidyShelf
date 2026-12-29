using System.Windows;
using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement LooksTab()
    {
        var themes = Theme.BuiltIn.Select(t => (UIElement)Ui.Button(t.Name, () => { _host.ApplyTheme(t); Reload(); })).ToArray();
        return Ui.Stack(
            Ui.Heading(L.T("Themes (box colours and wallpaper)")),
            Ui.Row(themes),
            Ui.Button(L.T("Undo theme"), () => { _host.UndoTheme(); Reload(); }),
            Ui.Heading(L.T("Icons in boxes")),
            Ui.Choice(L.T("Icon style"),
                [(L.T("Original"), IconStyle.Original), (L.T("Phone tile"), IconStyle.Tile), (L.T("Phone colour"), IconStyle.Squircle), (L.T("Circle"), IconStyle.Circle), (L.T("Square"), IconStyle.Square)],
                Options.Style.Icons, v => { Options.Style.Icons = v; Apply(); }),
            Ui.Text(L.T("This changes icons inside boxes only. Your real desktop icons are not rewritten.")),
            Ui.Heading(L.T("Mouse cursors")),
            Ui.Row(
                Ui.Button("Midnight", () => _host.ApplyCursors("Midnight")),
                Ui.Button("Sunflower", () => _host.ApplyCursors("Sunflower")),
                Ui.Button(L.T("Restore my cursors"), _host.RestoreCursors)),
            Ui.Text(L.T("Your current cursors are saved first. Restore them before uninstalling.")));
    }
}
