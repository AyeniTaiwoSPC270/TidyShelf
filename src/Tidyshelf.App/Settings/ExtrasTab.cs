using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Tidyshelf.Core.Extras;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement ExtrasTab()
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var panel = Ui.Stack(
            Ui.Heading(L.T("Move your layout to another PC")),
            Ui.Row(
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
            Ui.Text(L.T("Your files, notes, reminders, keys and private box are not included.")),
            Ui.Heading(L.T("Sorting")),
            Ui.Button(L.T("Undo last sort"), () => _host.Boxes.UndoSort()),
            Ui.Heading(L.T("Suggest boxes")));

        var suggestions = _host.Boxes.SuggestBoxes();
        if (suggestions.Count == 0) panel.Children.Add(Ui.Text(L.T("Nothing to suggest right now.")));
        else
        {
            var checks = suggestions.Select(s => new CheckBox
            {
                IsChecked = true,
                Content = $"{L.T(s.Title)}: {string.Join(", ", s.Items.Take(4).Select(i => Core.Model.PathText.DisplayName(i.Path)))}{(s.Items.Count > 4 ? "…" : "")} ({s.Items.Count})",
            }).ToList();
            foreach (var check in checks) panel.Children.Add(check);
            panel.Children.Add(Ui.Button(L.T("Create these boxes"), () =>
            {
                _host.Boxes.AddSuggested(suggestions.Where((_, i) => checks[i].IsChecked == true).ToList());
                Reload();
            }));
        }
        panel.Children.Add(Ui.Text(L.T("Portable mode: put an empty file named portable.flag beside the program to keep its data there.")));
        return panel;
    }
}
