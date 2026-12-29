using Tidyshelf.Core.Desktop;
using Tidyshelf.Core.Geometry;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Rules;

namespace Tidyshelf.Core.Tests;

public class DesktopTidyTests
{
    private static readonly Rect Screen = new(0, 0, 1366, 720);
    private static readonly DesktopTidy.Titles Names = new("Programs", "Folders", "Files");
    private static readonly ItemRef[] Desktop =
    [
        new(@"C:\d\Chrome.lnk", ItemKind.Shortcut), new(@"C:\d\setup.exe", ItemKind.File), new(@"C:\d\Site.url", ItemKind.Link),
        new(@"C:\d\Projects", ItemKind.Folder), new(@"C:\d\a.pdf", ItemKind.File), new(@"C:\d\part.f3z", ItemKind.File),
    ];

    private readonly AppState _state = AppState.CreateDefault();

    private int Tidy(params ItemRef[] desktop) =>
        DesktopTidy.Apply(_state, desktop, ItemTypes.BuiltIn, null, Names, Screen, "key");

    private Box Box(string title) => _state.Layout.Boxes.Single(b => b.Title == title);

    [Fact]
    public void Everything_goes_into_programs_folders_or_files()
    {
        Assert.Equal(6, Tidy(Desktop));

        Assert.Equal([@"C:\d\Chrome.lnk", @"C:\d\setup.exe", @"C:\d\Site.url", ItemRef.RecycleBin], Box("Programs").Items.Select(i => i.Path));
        Assert.Equal([@"C:\d\Projects"], Box("Folders").Items.Select(i => i.Path));
        Assert.Equal([@"C:\d\a.pdf", @"C:\d\part.f3z"], Box("Files").Items.Select(i => i.Path));
        Assert.True(_state.Settings.HideDesktopIcons);
        Assert.All(_state.Layout.Boxes, b => Assert.Equal(0, b.NewCount));
    }

    [Fact]
    public void Things_already_in_a_box_stay_there()
    {
        var mine = new Box { Title = "Mine", Items = [Desktop[4]] };
        _state.Layout.Pages[0].Boxes.Add(mine);

        Tidy(Desktop);

        Assert.Equal([@"C:\d\a.pdf"], mine.Items.Select(i => i.Path));
        Assert.DoesNotContain(Box("Files").Items, i => i.Path == @"C:\d\a.pdf");
    }

    [Fact]
    public void Tidying_again_fills_the_same_boxes()
    {
        Tidy(Desktop[0]);
        Tidy(Desktop);

        Assert.Equal(3, _state.Layout.Boxes.Count());
        Assert.Equal(3, _state.Rules.Count);
        Assert.Single(_state.Layout.Boxes.SelectMany(b => b.Items), i => i.Path == ItemRef.RecycleBin);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Undo_puts_everything_back(bool iconsWereHidden)
    {
        var mine = new Box { Title = "Mine" };
        _state.Layout.Pages[0].Boxes.Add(mine);
        _state.Rules.Add(new Rule(mine.Id, ["Music"], null, false));
        _state.Settings.HideDesktopIcons = iconsWereHidden;
        Tidy(Desktop);

        Assert.True(DesktopTidy.Undo(_state));

        Assert.Equal(["Mine"], _state.Layout.Boxes.Select(b => b.Title));
        Assert.Single(_state.Rules);
        Assert.Equal(iconsWereHidden, _state.Settings.HideDesktopIcons);
        Assert.False(DesktopTidy.Undo(_state));
    }

    [Fact]
    public void Undo_brings_the_icons_back_even_if_the_first_boxes_were_deleted()
    {
        Tidy(Desktop);
        _state.Layout.Pages[0].Boxes.Clear();
        Tidy(Desktop);

        DesktopTidy.Undo(_state);

        Assert.False(_state.Settings.HideDesktopIcons);
        Assert.Empty(_state.Rules);
    }

    [Fact]
    public void Undo_still_works_after_a_restart()
    {
        using var temp = new TempFolder();
        Tidy(Desktop);
        new Storage.Store(temp.Path).Save(_state);

        var loaded = new Storage.Store(temp.Path).Load().State;

        Assert.True(DesktopTidy.Undo(loaded));
        Assert.Empty(loaded.Layout.Boxes);
    }

    [Theory]
    [InlineData(1366, 720)]
    [InlineData(1920, 1040)]
    [InlineData(1024, 700)]
    public void The_boxes_fit_the_screen_and_do_not_overlap(double w, double h)
    {
        var many = Enumerable.Range(0, 60).Select(n => new ItemRef($@"C:\d\{n}.lnk", ItemKind.Shortcut))
            .Concat(Enumerable.Range(0, 30).Select(n => new ItemRef($@"C:\d\{n}.pdf", ItemKind.File))).ToArray();
        DesktopTidy.Apply(_state, many, ItemTypes.BuiltIn, null, Names, new Rect(0, 0, w, h), "key");

        var places = _state.Layout.Boxes.Select(b => b.BoundsByResolution["key"]).ToList();
        Assert.All(places, p => Assert.True(p.X >= 0 && p.Y >= 0 && p.X + p.W <= w && p.Y + p.H <= h));
        for (var i = 0; i < places.Count; i++)
            for (var j = i + 1; j < places.Count; j++)
                Assert.False(Placement.Overlaps(places[i], places[j]));
    }
}
