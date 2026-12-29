using Tidyshelf.Core.Extras;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Rules;

namespace Tidyshelf.Core.Tests;

public class ExtrasTests
{
    private static ItemRef File(string path) => new(path, ItemKind.File);

    [Fact]
    public void Undo_restores_exact_previous_boxes()
    {
        var state = AppState.CreateDefault();
        var a = new Box { Title = "A", Items = [File(@"C:\d\1.pdf"), File(@"C:\d\2.pdf")], NewCount = 3 };
        var b = new Box { Title = "B" };
        state.Layout.Pages[0].Boxes.AddRange([a, b]);

        var undo = SortUndo.Capture(state.Layout);
        RuleEngine.Apply(state.Layout, [File(@"C:\d\1.pdf"), File(@"C:\d\3.pdf")], [new Rule(b.Id, ["Documents"], null, false)], ItemTypes.BuiltIn, ApplyScope.All);
        undo.Restore(state.Layout);

        Assert.Equal([@"C:\d\1.pdf", @"C:\d\2.pdf"], a.Items.Select(i => i.Path));
        Assert.Empty(b.Items);
        Assert.Equal((3, 0), (a.NewCount, b.NewCount));
    }

    [Fact]
    public void Portable_flag_keeps_data_beside_the_app()
    {
        using var temp = new TempFolder();
        Assert.Equal(Path.Combine("appdata", "Tidyshelf"), DataLocation.Choose(temp.Path, "appdata"));
        temp.File(DataLocation.Flag);
        Assert.Equal(Path.Combine(temp.Path, "data"), DataLocation.Choose(temp.Path, "appdata"));
    }

    [Fact]
    public void Export_moves_between_user_names_and_leaves_private_things_out()
    {
        var state = AppState.CreateDefault();
        state.Layout.Pages[0].Boxes.Add(new Box
        {
            Title = "A",
            Items = [File(@"C:\Users\ada\Desktop\x.txt"), File(@"D:\shared\y.txt")],
            PortalPath = @"C:\Users\ada\Pictures",
        });
        state.Notes.Add(new StickyNote { Text = "diary" });
        state.Settings.SearchFolders = [@"C:\Users\ada\Documents"];

        var file = LayoutTransfer.Export(state, @"C:\Users\ada");
        Assert.DoesNotContain("ada", file);
        Assert.DoesNotContain("diary", file);

        var imported = LayoutTransfer.Import(file, @"C:\Users\grace")!;
        var box = Assert.Single(imported.Layout.Boxes);
        Assert.Equal([@"C:\Users\grace\Desktop\x.txt", @"D:\shared\y.txt"], box.Items.Select(i => i.Path));
        Assert.Equal(@"C:\Users\grace\Pictures", box.PortalPath);
        // The original is untouched.
        Assert.Equal(@"C:\Users\ada\Pictures", state.Layout.Boxes.Single().PortalPath);
        Assert.Null(LayoutTransfer.Import("{}", "x"));
    }

    [Fact]
    public void Suggests_boxes_for_types_that_have_at_least_two_unboxed_items()
    {
        var suggestions = BoxSuggester.Suggest(Layout.CreateDefault(),
            [File(@"C:\d\a.pdf"), File(@"C:\d\b.docx"), File(@"C:\d\c.png")], ItemTypes.BuiltIn);
        var only = Assert.Single(suggestions);
        Assert.Equal(("Documents", 2), (only.Title, only.Items.Count));
    }
}
