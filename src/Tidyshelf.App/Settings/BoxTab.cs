using System.Windows;
using System.Windows.Controls;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement BoxTab()
    {
        var boxes = _host.Boxes;
        var list = new List<UIElement>();
        foreach (var box in boxes.Page.Boxes)
        {
            var icon = Icons.Get(box.PortalPath != null ? Icons.Folder : Icons.Box, 20);
            icon.Margin = new Thickness(0, 0, 12, 0);
            var name = new TextBlock { Text = box.Title, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
            var count = new TextBlock { Text = box.PortalPath ?? (box.Items.Count == 1 ? L.T("1 item") : L.F("{0} items", box.Items.Count)), FontSize = 12, Opacity = 0.75, TextTrimming = TextTrimming.CharacterEllipsis };
            var rename = Ui.IconButton(Icons.Pen, L.F("Rename {0}", box.Title), () =>
            {
                if (Ui.Prompt(L.T("Box name"), box.Title) is { Length: > 0 } title) { box.Title = title; Apply(); Reload(); }
            }, bare: true);
            var delete = Ui.IconButton(Icons.Trash, L.F("Delete {0}", box.Title), () =>
            {
                if (Ui.Confirm(L.F("Delete the box \"{0}\"? The files in it are not touched.", box.Title))) { boxes.Delete(box); Reload(); }
            }, bare: true);
            var row = new DockPanel { Margin = new Thickness(0, 5, 0, 5) };
            var tools = new StackPanel { Orientation = Orientation.Horizontal, Children = { rename, delete } };
            DockPanel.SetDock(tools, Dock.Right);
            row.Children.Add(tools);
            row.Children.Add(icon);
            row.Children.Add(Ui.Stack(name, count));
            list.Add(row);
        }
        if (list.Count == 0) list.Add(Ui.Text(L.T("No boxes on this page yet.")));
        list.Add(Ui.Wrap(
            Ui.Primary(L.T("New box"), () => { boxes.CreateAtDefaultPlace(); Reload(); }),
            Ui.Button(L.T("New folder portal"), () => { boxes.CreatePortal(); Reload(); })));

        return Ui.Stack(
            Ui.Card(Ui.Switch(L.T("Enable all boxes"), Options.BoxesEnabled, boxes.SetEnabled, L.T("Off brings back the normal desktop until you turn it on again."))),
            Ui.Section(L.F("Boxes on {0}", boxes.Page.Name), [.. list]),
            Ui.Section(L.T("Using boxes"),
                Ui.Line(L.T("Roll all boxes up to their titles, or out again"), Ui.Row(
                    Ui.Button(L.T("Roll up all"), () => boxes.SetAllRolledUp(true)), Ui.Button(L.T("Roll out all"), () => boxes.SetAllRolledUp(false)))),
                Ui.Choice(L.T("Switch tabs by"), [(L.T("Click"), TabSwitch.Click), (L.T("Pointing at them"), TabSwitch.Hover)], Options.TabSwitch,
                    v => { Options.TabSwitch = v; Apply(); }),
                Ui.Hint(L.T("Drop one box's title onto another to make tabs. Drag a tab out to split it off again."))));
    }
}
