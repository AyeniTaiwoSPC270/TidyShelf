using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Storage;

namespace Tidyshelf.Core.Tests;

public class SceneTests
{
    [Fact]
    public void Built_in_scenes_have_different_names_and_colours()
    {
        Assert.Equal(6, Scene.BuiltIn.Select(s => s.Name).Distinct().Count());
        Assert.Equal(6, Scene.BuiltIn.Select(s => s.Glass).Distinct().Count());
    }

    [Fact]
    public void A_built_in_scene_changes_colours_but_keeps_your_other_choices()
    {
        var state = AppState.CreateDefault();
        (state.Settings.Style.Icons, state.Settings.Style.TitleSize) = (IconStyle.Circle, 19);

        Scene.BuiltIn[0].PutOn(state);

        Assert.Equal(Scene.BuiltIn[0].Boxes.Color, state.Settings.Style.Color);
        Assert.Equal(Scene.BuiltIn[0].Glass, state.Settings.Glass);
        Assert.Equal((IconStyle.Circle, 19), (state.Settings.Style.Icons, state.Settings.Style.TitleSize));
        Assert.True(Scene.BuiltIn[0].IsOn(state));
        Assert.False(Scene.BuiltIn[1].IsOn(state));
    }

    [Fact]
    public void Putting_a_captured_scene_back_restores_everything()
    {
        var state = AppState.CreateDefault();
        (state.Settings.Style.Icons, state.Settings.Style.Color, state.Settings.GlassAmount) = (IconStyle.Tile, "#123456", 0.3);
        state.LiveWallpaper = new() { Path = "sea.mp4" };
        state.CursorSet = "Midnight";
        var before = Scene.Capture(state, new() { ["m1"] = "old.jpg" });

        Scene.BuiltIn[2].PutOn(state);
        state.Settings.Style.Icons = IconStyle.Square;
        before.PutOn(state);

        Assert.Equal((IconStyle.Tile, "#123456", 0.3), (state.Settings.Style.Icons, state.Settings.Style.Color, state.Settings.GlassAmount));
        Assert.Equal(("sea.mp4", "Midnight", "old.jpg"), (before.Live!.Path, before.Cursors, before.Wallpapers["m1"]));
        Assert.Equal("", state.SceneName);
    }

    [Fact]
    public void A_captured_scene_does_not_change_when_the_settings_do()
    {
        var state = AppState.CreateDefault();
        var scene = Scene.Capture(state, []);
        state.Settings.Style.Color = "#000001";
        Assert.NotEqual("#000001", scene.Boxes.Color);
        scene.PutOn(state);
        state.Settings.Style.Color = "#000002";
        Assert.NotEqual("#000002", scene.Boxes.Color);
    }

    [Fact]
    public void A_screen_that_was_not_there_gets_one_of_the_saved_pictures()
    {
        var scene = new Scene { Wallpapers = new() { ["m1"] = "a.jpg", ["m2"] = "b.jpg" } };
        Assert.Equal(new() { ["m2"] = "b.jpg", ["new"] = "a.jpg" }, scene.PicturesFor(["m2", "new"]));
        Assert.Empty(new Scene().PicturesFor(["m1"]));
    }

    [Fact]
    public void Scenes_survive_saving()
    {
        var state = AppState.CreateDefault();
        var mine = Scene.Capture(state, new() { ["m1"] = "a.jpg" });
        mine.Name = "Mine";
        state.Scenes.Add(mine);
        state.SceneUndo = Scene.Capture(state, []);

        var copy = Json.ReadState(Json.Write(state))!;

        Assert.Equal(("Mine", "a.jpg"), (copy.Scenes[0].Name, copy.Scenes[0].Wallpapers["m1"]));
        Assert.NotNull(copy.SceneUndo);
        Assert.Null(Json.ReadState(Json.Write(state).Replace("\"Scenes\": [", "\"Scenes\": [null,")));
    }
}
