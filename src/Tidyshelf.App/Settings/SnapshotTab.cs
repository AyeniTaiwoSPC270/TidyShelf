using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Tidyshelf.Core.Snapshots;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement SnapshotTab()
    {
        var rows = new List<UIElement>
        {
            Ui.Text(L.T("A snapshot holds boxes, rules and options. It never contains your files.")),
            Ui.Primary(L.T("Create snapshot"), () =>
            {
                if (Ui.Prompt(L.T("Snapshot name"), DateTime.Now.ToString("g")) is { Length: > 0 } name)
                {
                    _host.TakeSnapshot(name, SnapshotType.Manual);
                    Reload();
                }
            }),
        };

        foreach (var snapshot in _host.Snapshots.List())
        {
            var picture = new Image { Width = 96, Height = 54, Margin = new System.Windows.Thickness(0, 0, 16, 0) };
            var path = _host.Snapshots.PathOf(snapshot.Id, ".png");
            if (File.Exists(path))
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad; // do not keep the file open
                bitmap.UriSource = new Uri(path);
                bitmap.EndInit();
                picture.Source = bitmap;
            }
            var kind = snapshot.Type == SnapshotType.Auto ? L.T("automatic snapshot") : L.T("manual snapshot");
            var words = Ui.Stack(new TextBlock { Text = snapshot.Name, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis },
                Ui.Hint($"{snapshot.Taken.ToLocalTime():g}, {kind}"));
            words.VerticalAlignment = VerticalAlignment.Center;
            var tools = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children =
            {
                Ui.IconButton(Icons.Undo, L.F("Restore {0}", snapshot.Name), () =>
                {
                    if (Ui.Confirm(L.F("Restore \"{0}\"? The current layout is saved first.", snapshot.Name))) { _host.RestoreSnapshot(snapshot.Id); Reload(); }
                }, bare: true),
                Ui.IconButton(Icons.Pen, L.F("Rename {0}", snapshot.Name), () =>
                {
                    if (Ui.Prompt(L.T("Snapshot name"), snapshot.Name) is { Length: > 0 } name) { _host.Snapshots.Rename(snapshot.Id, name); Reload(); }
                }, bare: true),
                Ui.IconButton(Icons.Trash, L.F("Delete {0}", snapshot.Name), () =>
                {
                    if (Ui.Confirm(L.F("Delete the snapshot \"{0}\"?", snapshot.Name))) { _host.Snapshots.Delete(snapshot.Id); Reload(); }
                }, bare: true),
            } };
            var row = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
            DockPanel.SetDock(tools, Dock.Right);
            row.Children.Add(tools);
            row.Children.Add(picture);
            row.Children.Add(words);
            rows.Add(row);
        }
        return Ui.Card([.. rows]);
    }
}
