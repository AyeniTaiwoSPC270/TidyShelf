using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement IconsTab()
    {
        (string, IconStyle, UIElement) Option(string name, IconStyle style, string wallpaper)
        {
            var icons = new WrapPanel { Width = 176, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            foreach (var (back, icon) in new[] { ("#3D7BFF", Icons.Folder), ("#22A873", Icons.Chat), ("#F08A4B", Icons.Picture), ("#9B5CF0", Icons.File), ("#18A6C4", Icons.Spark), ("#E0567A", Icons.Note) })
                icons.Children.Add(BoxPreview.Icon(style, back, icon, 44));
            return (name, style, BoxPreview.Scene(icons, 240, 140, wallpaper));
        }
        return Ui.Section(L.T("Icons in boxes"),
            Ui.Pictures(
            [
                Option(L.T("Original"), IconStyle.Original, "Campus Blue"), Option(L.T("Phone tile"), IconStyle.Tile, "Midnight Bloom"),
                Option(L.T("Phone colour"), IconStyle.Squircle, "Soft Peach"), Option(L.T("Circle"), IconStyle.Circle, "Deep Lagoon"), Option(L.T("Square"), IconStyle.Square, "Glass Ribbons"),
            ], Options.Style.Icons, v => { Options.Style.Icons = v; Apply(); }),
            Ui.Hint(L.T("This changes icons inside boxes only. Your real desktop icons are not rewritten.")));
    }

    private UIElement CursorsTab() => Ui.Section(L.T("Mouse cursors"),
        Ui.Wrap(
            Ui.Button("Midnight", () => _host.ApplyCursors("Midnight")),
            Ui.Button("Sunflower", () => _host.ApplyCursors("Sunflower")),
            Ui.Button(L.T("Restore my cursors"), _host.RestoreCursors)),
        Ui.Hint(L.T("Your current cursors are saved first. Restore them before uninstalling.")));
}
