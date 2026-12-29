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
        // A snapshot brings back boxes and looks. It does not switch the taskbar, and an old one has no pins to bring back.
        var (now, then) = (Boxes.Settings, saved.Settings);
        then.Makeover = now.Makeover;
        if (!then.PinsFilled) (then.DockPins, then.Pinned, then.PinsFilled) = (now.DockPins, now.Pinned, now.PinsFilled);
        Boxes.Replace(saved);
        LiquidPane.Use(Boxes.Settings);
        ModeChanged?.Invoke();
        RegisterHotkeys();
        ShowWidgets();
        _dock?.Refresh();
    });

    public void ImportLayout(Core.Model.AppState imported) => Ui.Safe(() =>
    {
        TakeSnapshot(L.T("Before import"), SnapshotType.Manual);
        // Only the layout, rules, types and box style come from the file.
        var state = Boxes.State;
        state.Layout = imported.Layout;
        state.Rules = imported.Rules;
        state.CustomTypes = imported.CustomTypes;
        state.Settings.Style = imported.Settings.Style;
        state.DesktopBox = null;
        Boxes.SaveNow();
        Boxes.ItemsChanged();
        Boxes.ShowPage();
    });
}
