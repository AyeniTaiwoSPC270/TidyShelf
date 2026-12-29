using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Tidyshelf.Core.Snapshots;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement SnapshotTab()
    {
        var panel = Ui.Stack(
            Ui.Text(L.T("A snapshot holds boxes, rules and options. It never contains your files.")),
            Ui.Button(L.T("Create snapshot"), () =>
            {
                if (Ui.Prompt(L.T("Snapshot name"), DateTime.Now.ToString("g")) is { Length: > 0 } name)
                {
                    _host.TakeSnapshot(name, SnapshotType.Manual);
                    Reload();
                }
            }));

        foreach (var snapshot in _host.Snapshots.List())
        {
            var picture = new Image { Width = 160, Height = 90 };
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
            var details = Ui.Stack(
                Ui.Text($"{snapshot.Name}\n{snapshot.Taken.ToLocalTime():g}, {kind}"),
                Ui.Row(
                    Ui.Button(L.T("Restore"), () =>
                    {
                        if (Ui.Confirm(L.F("Restore \"{0}\"? The current layout is saved first.", snapshot.Name))) { _host.RestoreSnapshot(snapshot.Id); Reload(); }
                    }),
                    Ui.Button(L.T("Rename"), () =>
                    {
                        if (Ui.Prompt(L.T("Snapshot name"), snapshot.Name) is { Length: > 0 } name) { _host.Snapshots.Rename(snapshot.Id, name); Reload(); }
                    }),
                    Ui.Button(L.T("Delete"), () =>
                    {
                        if (Ui.Confirm(L.F("Delete the snapshot \"{0}\"?", snapshot.Name))) { _host.Snapshots.Delete(snapshot.Id); Reload(); }
                    })));
            panel.Children.Add(Ui.Row(picture, details));
        }
        return panel;
    }
}
