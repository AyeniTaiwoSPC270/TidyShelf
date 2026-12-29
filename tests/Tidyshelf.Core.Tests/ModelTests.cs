using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Tests;

public class ModelTests
{
    private static (Layout, Box, Box) TwoBoxes()
    {
        var layout = Layout.CreateDefault();
        var a = new Box { Title = "A" };
        var b = new Box { Title = "B" };
        layout.Pages[0].Boxes.AddRange([a, b]);
        return (layout, a, b);
    }

    [Fact]
    public void Place_moves_item_so_it_is_in_one_box_only()
    {
        var (layout, a, b) = TwoBoxes();
        var item = new ItemRef(@"C:\d\x.txt", ItemKind.File);
        layout.Place(a.Id, item);
        layout.Place(b.Id, item);
        Assert.Empty(a.Items);
        Assert.Single(b.Items);
    }

    [Fact]
    public void Find_ignores_case()
    {
        var (layout, a, _) = TwoBoxes();
        layout.Place(a.Id, new ItemRef(@"C:\d\X.TXT", ItemKind.File));
        Assert.Same(a, layout.Find(@"c:\D\x.txt"));
    }

    [Fact]
    public void NextPage_wraps_to_first()
    {
        var layout = Layout.CreateDefault();
        layout.Pages.Add(new Page { Name = "Two" });
        layout.NextPage();
        layout.NextPage();
        Assert.Equal(0, layout.CurrentPage);
    }

    [Fact]
    public void Fifty_boxes_allowed()
    {
        var layout = Layout.CreateDefault();
        for (var i = 0; i < 50; i++) layout.Pages[0].Boxes.Add(new Box());
        Assert.Equal(50, layout.Boxes.Count());
    }
}
