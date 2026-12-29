using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Storage;

namespace Tidyshelf.Core.Tests;

public class GlassTests
{
    [Fact]
    public void New_boxes_are_clear_glass() => Assert.Equal(GlassFinish.Clear, Glass.FinishOf(new BoxStyle()));

    [Theory]
    [InlineData(GlassFinish.Clear)]
    [InlineData(GlassFinish.Frost)]
    [InlineData(GlassFinish.Night)]
    public void Each_finish_is_recognised(GlassFinish finish)
    {
        var style = new BoxStyle();

        Glass.Apply(style, finish);

        Assert.Equal(finish, Glass.FinishOf(style));
    }

    [Fact]
    public void A_colour_of_your_own_is_no_finish() => Assert.Null(Glass.FinishOf(new BoxStyle { Color = "#336699" }));

    [Fact]
    public void The_dark_glass_of_earlier_versions_becomes_clear_when_a_state_is_read()
    {
        var state = AppState.CreateDefault();
        (state.Settings.Style.Color, state.Settings.Style.Opacity) = ("#10143A", 0.62);

        Assert.Equal(GlassFinish.Clear, Glass.FinishOf(Json.ReadState(Json.Write(state))!.Settings.Style));
    }

    [Fact]
    public void An_earlier_theme_keeps_its_colour_but_lets_the_wallpaper_through()
    {
        var ember = Theme.BuiltIn.Single(t => t.Name == "Ember").Boxes;
        var state = AppState.CreateDefault();
        (state.Settings.Style.Color, state.Settings.Style.Opacity) = ("#2A1512", 0.66);

        var style = Json.ReadState(Json.Write(state))!.Settings.Style;

        Assert.Equal((ember.Color, ember.Opacity), (style.Color, style.Opacity));
    }

    [Fact]
    public void A_look_you_chose_yourself_is_left_alone()
    {
        var state = AppState.CreateDefault();
        (state.Settings.Style.Color, state.Settings.Style.Opacity) = ("#10143A", 0.9);

        Assert.Equal(0.9, Json.ReadState(Json.Write(state))!.Settings.Style.Opacity);
    }
}
