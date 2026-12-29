using Tidyshelf.Core.Model;
using Tidyshelf.Core.Snapshots;

namespace Tidyshelf.Core.Tests;

public sealed class SnapshotTests : IDisposable
{
    private sealed class Clock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now = _now.AddSeconds(1);
    }

    private readonly TempFolder _temp = new();
    private readonly SnapshotService _service;
    private readonly AppState _state = AppState.CreateDefault();

    public SnapshotTests() => _service = new SnapshotService(_temp.Path, new Clock());

    public void Dispose() => _temp.Dispose();

    private void Change() => _state.Layout.Pages[0].Boxes.Add(new Box());

    [Fact]
    public void Restore_returns_saved_boxes()
    {
        _state.Layout.Pages[0].Boxes.Add(new Box { Title = "Kept" });
        var snapshot = _service.Create(_state, "one", SnapshotType.Manual);
        _state.Layout.Pages[0].Boxes.Clear();
        Assert.Equal("Kept", Assert.Single(_service.Restore(snapshot.Id).Layout.Boxes).Title);
    }

    [Fact]
    public void List_newest_first()
    {
        _service.Create(_state, "first", SnapshotType.Manual);
        _service.Create(_state, "second", SnapshotType.Manual);
        Assert.Equal(["second", "first"], _service.List().Select(s => s.Name));
    }

    [Fact]
    public void Auto_snapshots_capped_at_30_manual_never_pruned()
    {
        _service.Create(_state, "mine", SnapshotType.Manual);
        for (var i = 0; i < 35; i++)
        {
            Change();
            _service.Create(_state, "auto " + i, SnapshotType.Auto);
        }
        var all = _service.List();
        Assert.Equal(30, all.Count(s => s.Type == SnapshotType.Auto));
        Assert.Contains(all, s => s.Name == "mine");
        Assert.DoesNotContain(all, s => s.Name == "auto 4");
    }

    [Fact]
    public void Identical_auto_snapshot_is_skipped()
    {
        var first = _service.Create(_state, "a", SnapshotType.Auto);
        var second = _service.Create(_state, "b", SnapshotType.Auto);
        Assert.Equal(first.Id, second.Id);
        Assert.Single(_service.List());
    }

    [Fact]
    public void Rename_and_delete()
    {
        var snapshot = _service.Create(_state, "a", SnapshotType.Manual);
        _service.Rename(snapshot.Id, "b");
        Assert.Equal("b", Assert.Single(_service.List()).Name);
        _service.Delete(snapshot.Id);
        Assert.Empty(_service.List());
    }
}
