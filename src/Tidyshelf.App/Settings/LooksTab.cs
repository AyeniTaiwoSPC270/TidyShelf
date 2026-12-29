using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement ThemesTab()
    {
        var current = Theme.BuiltIn.FirstOrDefault(t => t.Boxes.Color == Options.Style.Color && Math.Abs(t.Boxes.Opacity - Options.Style.Opacity) < 0.001);
        var themes = Theme.BuiltIn.Select(t =>
        {
            var box = BoxPreview.Box(t.Boxes, null, 86, 70, 4, 22);
            (box.HorizontalAlignment, box.VerticalAlignment, box.Margin) = (HorizontalAlignment.Right, VerticalAlignment.Bottom, new Thickness(0, 0, 10, 10));
            var scene = BoxPreview.Scene(box, 240, 140, t.Picture);
            if (t.Picture == null) scene.Background = Gradient(t);
            return (t.Name, (Theme?)t, (UIElement)scene);
        });
        return Ui.Stack(
            Ui.Section(L.T("Box colours with a wallpaper to match"),
                Ui.Pictures(themes, current, t => { if (t != null) _host.ApplyTheme(t); }),
                Ui.Button(L.T("Undo theme"), () => { _host.UndoTheme(); Reload(); })));
    }

    private static LinearGradientBrush Gradient(Theme theme)
    {
        var colours = theme.Wallpaper.Split(':');
        return new LinearGradientBrush(BoxPreview.Parse(colours[1], "#101214"), BoxPreview.Parse(colours[2], "#3A4048"), 45);
    }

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
