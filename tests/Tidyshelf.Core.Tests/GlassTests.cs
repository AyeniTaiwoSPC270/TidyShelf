using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Tests;

public class GlassTests
{
    [Fact]
    public void New_boxes_are_night_glass()
    {
        var style = new BoxStyle();

        Assert.False(style.Blur);
        Assert.Equal(GlassFinish.Night, Glass.FinishOf(style));
    }

    [Theory]
    [InlineData(GlassFinish.Clear, false)]
    [InlineData(GlassFinish.Frost, true)]
    [InlineData(GlassFinish.Night, false)]
    public void Each_finish_is_recognised_and_only_frost_needs_dark_text(GlassFinish finish, bool darkText)
    {
        var style = new BoxStyle();

        Glass.Apply(style, finish);

        Assert.False(style.Blur);
        Assert.Equal(finish, Glass.FinishOf(style));
        Assert.Equal(darkText, Glass.NeedsDarkText(style));
    }

    [Fact]
    public void Blur_that_earlier_versions_turned_on_by_themselves_is_off_after_an_update()
    {
        var style = System.Text.Json.JsonSerializer.Deserialize<BoxStyle>("""{ "Glass": true, "Color": "#2A1512" }""", Tidyshelf.Core.Storage.Json.Options)!;

        Assert.False(style.Blur);
        Assert.Equal("#2A1512", style.Color);
    }

    [Fact]
    public void A_colour_of_your_own_is_no_finish()
    {
        Assert.Null(Glass.FinishOf(new BoxStyle { Color = "#336699" }));
    }

    [Theory]
    [InlineData("#FFFFFF", 0.9, true)]
    [InlineData("#FFFFFF", 0.1, false)]
    [InlineData("#80FFFFFF", 0.9, true)]
    [InlineData("#000000", 0.9, false)]
    [InlineData("not a colour", 0.9, false)]
    public void Dark_text_only_on_a_light_and_mostly_solid_box(string colour, double opacity, bool dark)
    {
        Assert.Equal(dark, Glass.NeedsDarkText(new BoxStyle { Color = colour, Opacity = opacity }));
    }
}
