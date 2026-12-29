using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Tests;

public class PageTests
{
    [Fact]
    public void Deleting_the_current_last_page_moves_back()
    {
        var layout = Layout.CreateDefault();
        layout.Pages.Add(new Page());
        layout.CurrentPage = 1;
        Assert.True(layout.DeletePage(layout.Pages[1].Id));
        Assert.Equal(0, layout.CurrentPage);
    }

    [Fact]
    public void The_only_page_cannot_be_deleted()
    {
        var layout = Layout.CreateDefault();
        Assert.False(layout.DeletePage(layout.Pages[0].Id));
        Assert.Single(layout.Pages);
    }

    [Fact]
    public void Deleting_an_earlier_page_keeps_the_same_page_current()
    {
        var layout = Layout.CreateDefault();
        layout.Pages.Add(new Page { Name = "Two" });
        layout.CurrentPage = 1;
        layout.DeletePage(layout.Pages[0].Id);
        Assert.Equal("Two", layout.Pages[layout.CurrentPage].Name);
    }
}
