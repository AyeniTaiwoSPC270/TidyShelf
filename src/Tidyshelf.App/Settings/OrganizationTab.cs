using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tidyshelf.Core.Rules;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private string? _sorted;

    private static Border Chip(string text, Action? remove = null)
    {
        var inside = new StackPanel { Orientation = Orientation.Horizontal, Children = { new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center } } };
        if (remove != null)
        {
            var cross = Ui.IconButton(Icons.Close, L.F("Remove {0}", text), remove, 22, 10, bare: true);
            cross.Margin = new Thickness(6, 0, -6, 0);
            inside.Children.Add(cross);
        }
        return new Border
        {
            Child = inside, Padding = new Thickness(12, 4, 12, 5), Margin = new Thickness(0, 3, 6, 3), CornerRadius = new CornerRadius(14),
            Background = new SolidColorBrush(Color.FromArgb(0x26, 255, 255, 255)), VerticalAlignment = VerticalAlignment.Center,
        };
    }

    private UIElement OrganizationTab()
    {
        var state = _host.Boxes.State;
        var boxes = state.Layout.Boxes.Where(b => b.PortalPath == null).ToList();
        string BoxName(Guid id) => state.Layout.Boxes.FirstOrDefault(b => b.Id == id)?.Title ?? "?";
        var types = ItemTypes.BuiltIn.Concat(state.CustomTypes).ToList();

        void Sort(ApplyScope scope) { _sorted = L.F("{0} item(s) sorted.", _host.Boxes.Organize(scope)); Reload(); }
        var rules = new List<UIElement>
        {
            Ui.Hint(L.T("New desktop icons follow these rules. The first rule that fits wins.")),
            Ui.Wrap(Ui.Primary(L.T("Sort unassigned icons"), () => Sort(ApplyScope.Unassigned)), Ui.Button(L.T("Sort all icons again"), () => Sort(ApplyScope.All)),
                Ui.Button(L.T("Undo last sort"), () => { _host.Boxes.UndoSort(); _sorted = null; Reload(); })),
        };
        if (_sorted != null) rules.Add(Ui.Text(_sorted));
        _sorted = null;
        for (var i = 0; i < state.Rules.Count; i++)
        {
            var index = i;
            var rule = state.Rules[i];
            var what = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            foreach (var type in rule.TypeNames)
                what.Children.Add(Chip(L.T(type), rule.TypeNames.Count < 2 ? null : () =>
                {
                    state.Rules[index] = rule with { TypeNames = [.. rule.TypeNames.Where(t => t != type)] };
                    Apply();
                    Reload();
                }));
            if (rule.EverythingElse) what.Children.Add(Chip(L.T("Everything else")));
            if (!string.IsNullOrWhiteSpace(rule.NameContains)) what.Children.Add(Chip(L.F("name contains \"{0}\"", rule.NameContains)));

            var tools = new StackPanel { Orientation = Orientation.Horizontal };
            if (index > 0) tools.Children.Add(Ui.IconButton(Icons.Up, L.T("Move up"), () => { (state.Rules[index - 1], state.Rules[index]) = (rule, state.Rules[index - 1]); Apply(); Reload(); }, bare: true));
            tools.Children.Add(Ui.IconButton(Icons.Trash, L.T("Remove rule"), () => { state.Rules.RemoveAt(index); Apply(); Reload(); }, bare: true));
            var name = new TextBlock { Text = BoxName(rule.BoxId), Width = 130, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3), MinHeight = 38 };
            DockPanel.SetDock(tools, Dock.Right);
            row.Children.Add(tools);
            row.Children.Add(name);
            row.Children.Add(what);
            rules.Add(row);
        }

        var add = new List<UIElement>();
        if (boxes.Count == 0) add.Add(Ui.Text(L.T("Create a box first.")));
        else
        {
            var target = new ComboBox { Width = 240, ItemsSource = boxes.Select(b => b.Title).ToList(), SelectedIndex = 0 };
            var checks = types.Select(t => new CheckBox { Content = L.T(t.Name), Foreground = Brushes.White, Margin = new Thickness(0, 0, 14, 4) }).ToList();
            var wrap = new WrapPanel();
            foreach (var check in checks) wrap.Children.Add(check);
            var rest = new CheckBox { Content = L.T("Everything else"), Foreground = Brushes.White };
            wrap.Children.Add(rest);
            var contains = new TextBox { Width = 240 };
            add.AddRange(
            [
                Ui.Line(L.T("Into box"), target), wrap, Ui.Line(L.T("Name contains (optional)"), contains),
                Ui.Button(L.T("Add rule"), () =>
                {
                    var chosen = types.Where((_, n) => checks[n].IsChecked == true).Select(t => t.Name).ToList();
                    var name = contains.Text.Trim();
                    if (rest.IsChecked != true && chosen.Count == 0 && name.Length == 0) { Ui.Error(L.T("Choose a type or enter part of a name.")); return; }
                    state.Rules.Add(new Rule(boxes[target.SelectedIndex].Id, chosen, name.Length == 0 ? null : name, rest.IsChecked == true));
                    Apply();
                    Reload();
                }),
            ]);
        }

        var typeName = new TextBox { Width = 140 };
        var extensions = new TextBox { Width = 200 };
        System.Windows.Automation.AutomationProperties.SetName(typeName, L.T("Name of the type"));
        System.Windows.Automation.AutomationProperties.SetName(extensions, L.T("File extensions"));
        var chips = new WrapPanel();
        foreach (var type in ItemTypes.BuiltIn) chips.Children.Add(Chip(L.T(type.Name)));
        foreach (var type in state.CustomTypes.ToList())
            chips.Children.Add(Chip($"{type.Name} ({string.Join(" ", type.Extensions)})", () => { state.CustomTypes.Remove(type); Apply(); Reload(); }));

        return Ui.Stack(
            Ui.Section(L.T("Rules"), [.. rules]),
            Ui.Section(L.T("Add a rule"), [.. add]),
            Ui.Section(L.T("Types"), chips, Ui.Hint(L.T("Make a type of your own: a name, then file endings such as .f3z .stl")),
                Ui.Row(typeName, extensions, Ui.Button(L.T("Add type"), () =>
                {
                    var list = extensions.Text.Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries).Select(e => "." + e.TrimStart('.', '*')).ToList();
                    var name = typeName.Text.Trim();
                    if (name.Length == 0 || list.Count == 0 || types.Any(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                    {
                        Ui.Error(L.T("Enter a new name and at least one extension, such as .f3z"));
                        return;
                    }
                    state.CustomTypes.Add(new ItemType(name, list));
                    Apply();
                    Reload();
                }))),
            Ui.Section(L.T("New icons"),
                Ui.Switch(L.T("Notify me when new icons appear"), Options.NotifyNewIcons, v => { Options.NotifyNewIcons = v; Apply(); }),
                Ui.Switch(L.T("Show the count of newly sorted items on titles"), Options.ShowNewCount, v => { Options.ShowNewCount = v; Apply(); }),
                Ui.Switch(L.T("Return a shortcut to its box after an app updates or reinstalls"), Options.ShortcutsReturn, v => { Options.ShortcutsReturn = v; Apply(); })));
    }
}
