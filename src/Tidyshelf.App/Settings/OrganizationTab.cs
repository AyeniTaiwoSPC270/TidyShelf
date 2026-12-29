using System.Windows;
using System.Windows.Controls;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Rules;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement OrganizationTab()
    {
        var state = _host.Boxes.State;
        var boxes = state.Layout.Boxes.ToList();
        string BoxName(Guid id) => boxes.FirstOrDefault(b => b.Id == id)?.Title ?? "?";
        var types = ItemTypes.BuiltIn.Concat(state.CustomTypes).ToList();

        var panel = Ui.Stack(Ui.Heading(L.T("Rules (the first match wins)")));
        for (var i = 0; i < state.Rules.Count; i++)
        {
            var index = i;
            var rule = state.Rules[i];
            var what = rule.EverythingElse ? L.T("Everything else") : string.Join(", ", rule.TypeNames.Select(L.T));
            if (!string.IsNullOrWhiteSpace(rule.NameContains)) what += " " + L.F("(name contains \"{0}\")", rule.NameContains);
            panel.Children.Add(Ui.Row(
                new TextBlock { Text = $"{what} → {BoxName(rule.BoxId)}", Width = 390, TextTrimming = TextTrimming.CharacterEllipsis },
                Ui.Button("▲", () => { if (index > 0) { (state.Rules[index - 1], state.Rules[index]) = (rule, state.Rules[index - 1]); Apply(); Reload(); } }),
                Ui.Button(L.T("Remove"), () => { state.Rules.RemoveAt(index); Apply(); Reload(); })));
        }

        panel.Children.Add(Ui.Heading(L.T("Add a rule")));
        if (boxes.Count == 0) panel.Children.Add(Ui.Text(L.T("Create a box first.")));
        else
        {
            var target = new ComboBox { Width = 220, ItemsSource = boxes.Select(b => b.Title).ToList(), SelectedIndex = 0 };
            var checks = types.Select(t => new CheckBox { Content = L.T(t.Name), Margin = new Thickness(0, 0, 12, 4) }).ToList();
            var wrap = new WrapPanel();
            foreach (var check in checks) wrap.Children.Add(check);
            var contains = new TextBox { Width = 220 };
            var rest = new CheckBox { Content = L.T("Everything else") };
            panel.Children.Add(Ui.Row(new TextBlock { Text = L.T("Into box"), Width = 190 }, target));
            panel.Children.Add(wrap);
            panel.Children.Add(Ui.Row(new TextBlock { Text = L.T("Name contains (optional)"), Width = 190 }, contains));
            panel.Children.Add(rest);
            panel.Children.Add(Ui.Button(L.T("Add rule"), () =>
            {
                var chosen = types.Where((_, n) => checks[n].IsChecked == true).Select(t => t.Name).ToList();
                var name = contains.Text.Trim();
                if (rest.IsChecked != true && chosen.Count == 0 && name.Length == 0) { Ui.Error(L.T("Choose a type or enter part of a name.")); return; }
                state.Rules.Add(new Rule(boxes[target.SelectedIndex].Id, chosen, name.Length == 0 ? null : name, rest.IsChecked == true));
                Apply();
                Reload();
            }));
        }

        panel.Children.Add(Ui.Row(
            Ui.Button(L.T("Sort unassigned icons"), () => MessageBox.Show(L.F("{0} item(s) sorted.", _host.Boxes.Organize(ApplyScope.Unassigned)), "Tidyshelf")),
            Ui.Button(L.T("Sort all icons again"), () => MessageBox.Show(L.F("{0} item(s) sorted.", _host.Boxes.Organize(ApplyScope.All)), "Tidyshelf"))));

        panel.Children.Add(Ui.Heading(L.T("Custom types")));
        foreach (var type in state.CustomTypes.ToList())
            panel.Children.Add(Ui.Row(
                new TextBlock { Text = $"{type.Name}: {string.Join(" ", type.Extensions)}", Width = 390 },
                Ui.Button(L.T("Remove"), () => { state.CustomTypes.Remove(type); Apply(); Reload(); })));
        var typeName = new TextBox { Width = 140 };
        var extensions = new TextBox { Width = 220 };
        panel.Children.Add(Ui.Row(typeName, extensions, Ui.Button(L.T("Add type"), () =>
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
        })));

        panel.Children.Add(Ui.Heading(L.T("New icons")));
        panel.Children.Add(Ui.Check(L.T("Notify me when new icons appear"), Options.NotifyNewIcons, v => { Options.NotifyNewIcons = v; Apply(); }));
        panel.Children.Add(Ui.Check(L.T("Show the count of newly sorted items on titles"), Options.ShowNewCount, v => { Options.ShowNewCount = v; Apply(); }));
        panel.Children.Add(Ui.Check(L.T("Return a shortcut to its box after an app updates or reinstalls"), Options.ShortcutsReturn, v => { Options.ShortcutsReturn = v; Apply(); }));
        return panel;
    }
}
