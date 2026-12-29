using Tidyshelf.Core.Portals;

namespace Tidyshelf.Core.Tests;

public sealed class PortalTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private readonly string _root;

    public PortalTests()
    {
        _root = Path.Combine(_temp.Path, "root");
        _temp.File("root/b.txt");
        _temp.File("root/zdir/inner.txt");
        _temp.File("rootsibling/s.txt");
    }

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void Cannot_go_above_root()
    {
        var portal = new PortalModel(_root);
        portal.Up();
        Assert.Equal(_root, portal.Current);
        Assert.False(portal.Enter(_temp.Path));
        Assert.False(portal.Enter(Path.Combine(_temp.Path, "rootsibling")));
        Assert.False(portal.Enter(Path.Combine(_root, "..")));
        Assert.True(portal.Enter(Path.Combine(_root, "zdir")));
        portal.Up();
        Assert.Equal(_root, portal.Current);
    }

    [Fact]
    public void Folders_sort_first() =>
        Assert.Equal(["zdir", "b.txt"], new PortalModel(_root).Entries.Select(e => Path.GetFileName(e.Path)));

    [Fact]
    public void Removed_root_reports_unavailable()
    {
        var portal = new PortalModel(_root);
        Directory.Delete(_root, true);
        Assert.False(portal.Available);
        Assert.Empty(portal.Entries);
    }

    [Theory]
    [InlineData(false, false, true, DropKind.Move)]
    [InlineData(false, false, false, DropKind.Copy)]
    [InlineData(true, false, true, DropKind.Copy)]
    [InlineData(false, true, false, DropKind.Move)]
    public void Drop_follows_Explorer_rules(bool ctrl, bool shift, bool sameDrive, DropKind expected) =>
        Assert.Equal(expected, PortalModel.DropKindFor(sameDrive, ctrl, shift));

    [Fact]
    public void A_folder_cannot_be_dropped_into_itself()
    {
        var zdir = Path.Combine(_root, "zdir");
        Assert.False(PortalModel.CanDrop(zdir, zdir));
        Assert.False(PortalModel.CanDrop(_root, zdir));
        Assert.False(PortalModel.CanDrop(Path.Combine(_root, "b.txt"), _root));
        Assert.True(PortalModel.CanDrop(Path.Combine(_root, "b.txt"), zdir));
    }
}
