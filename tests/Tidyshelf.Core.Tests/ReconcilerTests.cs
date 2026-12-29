using Tidyshelf.Core.Desktop;
using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Tests;

public class ReconcilerTests
{
    private readonly Layout _layout = Layout.CreateDefault();
    private readonly Box _box = new();

    public ReconcilerTests() => _layout.Pages[0].Boxes.Add(_box);

    private static ItemRef Shortcut(string path) => new(path, ItemKind.Shortcut);

    [Fact]
    public void Missing_item_stays_in_box_and_is_reported()
    {
        _layout.Place(_box.Id, Shortcut(@"C:\d\App.lnk"));
        var result = Reconciler.Reconcile(_layout, []);
        Assert.Single(_box.Items);
        Assert.Contains(@"C:\d\App.lnk", result.Missing);
    }

    [Fact]
    public void Item_outside_the_desktop_that_still_exists_is_not_missing()
    {
        _layout.Place(_box.Id, new ItemRef(@"D:\a.txt", ItemKind.File));
        Assert.Empty(Reconciler.Reconcile(_layout, [], _ => true).Missing);
    }

    [Fact]
    public void Reappearing_shortcut_with_same_name_is_not_new()
    {
        _layout.Place(_box.Id, Shortcut(@"C:\Users\me\Desktop\App.lnk"));
        var result = Reconciler.Reconcile(_layout, [Shortcut(@"C:\Users\Public\Desktop\App.lnk")]);
        Assert.Empty(result.New);
        Assert.Empty(result.Missing);
        Assert.Equal(@"C:\Users\Public\Desktop\App.lnk", Assert.Single(_box.Items).Path);
    }

    [Fact]
    public void Shortcut_return_can_be_turned_off()
    {
        _layout.Place(_box.Id, Shortcut(@"C:\a\App.lnk"));
        var result = Reconciler.Reconcile(_layout, [Shortcut(@"C:\b\App.lnk")], returnShortcuts: false);
        Assert.Single(result.New);
    }

    [Fact]
    public void Unboxed_item_is_reported_new()
    {
        var result = Reconciler.Reconcile(_layout, [Shortcut(@"C:\d\New.lnk")]);
        Assert.Equal(@"C:\d\New.lnk", Assert.Single(result.New).Path);
    }

    [Fact]
    public void Scan_skips_hidden_files_and_desktop_ini()
    {
        using var temp = new TempFolder();
        temp.File("a.lnk");
        temp.File("b.url");
        temp.File("c.txt");
        temp.File("desktop.ini");
        var hidden = temp.File(".hidden");
        System.IO.File.SetAttributes(hidden, FileAttributes.Hidden);
        Directory.CreateDirectory(Path.Combine(temp.Path, "folder"));

        var found = DesktopScanner.Scan(temp.Path, Path.Combine(temp.Path, "nope"))
            .OrderBy(i => i.Path).Select(i => (Path.GetFileName(i.Path), i.Kind)).ToList();

        Assert.Equal(
            [("a.lnk", ItemKind.Shortcut), ("b.url", ItemKind.Link), ("c.txt", ItemKind.File), ("folder", ItemKind.Folder)],
            found);
    }
}
