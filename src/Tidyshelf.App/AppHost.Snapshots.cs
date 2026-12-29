using System.Windows.Threading;
using Tidyshelf.App.Snapshots;
using Tidyshelf.Core.Snapshots;

namespace Tidyshelf.App;

internal partial class AppHost
{
    private readonly DispatcherTimer _autoSnapshot = new() { Interval = TimeSpan.FromSeconds(30) };

    public SnapshotService Snapshots { get; } = new(Path.Combine(App.DataFolder, "snapshots"));

    private void StartSnapshots()
    {
        _autoSnapshot.Tick += (_, _) =>
        {
            _autoSnapshot.Stop();
            TakeSnapshot(L.T("Automatic"), SnapshotType.Auto);
        };
        Boxes.Saved += () => { _autoSnapshot.Stop(); _autoSnapshot.Start(); };
    }

    public void TakeSnapshot(string name, SnapshotType type) => Ui.Safe(() =>
    {
        var snapshot = Snapshots.Create(Boxes.State, name, type);
        var picture = Snapshots.PathOf(snapshot.Id, ".png");
        if (!File.Exists(picture)) Thumbnail.Save(Boxes.State, Boxes.BoundsFor, picture);
    });

    public void RestoreSnapshot(Guid id) => Ui.Safe(() =>
    {
        var saved = Snapshots.Restore(id);
        // Keep the way back before anything is replaced.
        TakeSnapshot(L.T("Before restore"), SnapshotType.Auto);
        Boxes.Replace(saved);
        RegisterHotkeys();
        ShowWidgets();
        ApplyTaskbar();
    });
}
