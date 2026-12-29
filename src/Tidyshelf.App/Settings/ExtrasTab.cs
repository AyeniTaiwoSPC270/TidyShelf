using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Tidyshelf.Core.Extras;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement GeneralTab()
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var folders = new List<UIElement> { Ui.Hint(L.T("Search looks at your desktop and Start menu. Add more folders here.")) };
        foreach (var folder in Options.SearchFolders.ToList())
            folders.Add(Ui.Line(folder, Ui.IconButton(Icons.Trash, L.F("Remove {0}", folder), () => { Options.SearchFolders.Remove(folder); Apply(); Reload(); }, bare: true)));
        folders.Add(Ui.Button(L.T("Add folder"), () =>
        {
            var dialog = new OpenFolderDialog();
            if (dialog.ShowDialog(this) != true) return;
            Options.SearchFolders.Add(dialog.FolderName);
            Apply();
            Reload();
        }));

        return Ui.Stack(
            Ui.Card(Ui.Switch(L.T("Start with Windows"), Options.StartWithWindows, SetStartup, L.T("Keeps your desktop tidy after a restart."))),
            Ui.Section(L.T("Search"), [.. folders]),
            Suggestions(),
            Ui.Section(L.T("Move your layout to another PC"),
                Ui.Wrap(
                    Ui.Button(L.T("Export layout"), () =>
                    {
                        var dialog = new SaveFileDialog { FileName = "tidyshelf-layout.json", Filter = "JSON|*.json" };
                        if (dialog.ShowDialog(this) == true) File.WriteAllText(dialog.FileName, LayoutTransfer.Export(_host.Boxes.State, profile));
                    }),
                    Ui.Button(L.T("Import layout"), () =>
                    {
                        var dialog = new OpenFileDialog { Filter = "JSON|*.json" };
                        if (dialog.ShowDialog(this) != true) return;
                        if (LayoutTransfer.Import(File.ReadAllText(dialog.FileName), profile) is not { } imported)
                        {
                            Ui.Error(L.T("This is not a Tidyshelf layout file."));
                            return;
                        }
                        if (!Ui.Confirm(L.T("Replace your boxes, rules and box style? A snapshot is taken first."))) return;
                        _host.ImportLayout(imported);
                    })),
                Ui.Hint(L.T("Your files, notes, reminders, keys and private box are not included."))),
            Ui.Section(L.T("About"),
                Ui.Text(L.F("Tidyshelf {0}, free and open source. Created by Ayeni Taiwo.", typeof(App).Assembly.GetName().Version?.ToString(3) ?? "")),
                Ui.Hint(L.T("Portable mode: put an empty file named portable.flag beside the program to keep its data there."))));
    }

    private StackPanel Suggestions()
    {
        var suggestions = _host.Boxes.SuggestBoxes();
        if (suggestions.Count == 0) return new StackPanel();
        var checks = suggestions.Select(s => Ui.Check(
            $"{L.T(s.Title)}: {string.Join(", ", s.Items.Take(4).Select(i => Core.Model.PathText.DisplayName(i.Path)))}{(s.Items.Count > 4 ? "…" : "")} ({s.Items.Count})", true, _ => { })).ToList();
        return Ui.Section(L.T("Suggested boxes"),
        [
            .. checks,
            Ui.Button(L.T("Create these boxes"), () =>
            {
                _host.Boxes.AddSuggested(suggestions.Where((_, i) => checks[i].IsChecked == true).ToList());
                Reload();
            }),
        ]);
    }
}
