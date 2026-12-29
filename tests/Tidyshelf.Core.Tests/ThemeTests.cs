using System.Text.Json;
using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Storage;

namespace Tidyshelf.Core.Tests;

public class ThemeTests
{
    private sealed class FakeWallpaper : IWallpaperSetter
    {
        public Dictionary<string, string> Now = new() { ["m1"] = "old.jpg" };
        public Dictionary<string, string> Current() => new(Now);
        public void Set(string monitor, string path) => Now[monitor] = path;
    }

    [Fact]
    public void Json_round_trip()
    {
        var theme = Theme.BuiltIn[0];
        var copy = JsonSerializer.Deserialize<Theme>(Json.Write(theme), Json.Options)!;
        Assert.Equal((theme.Name, theme.Wallpaper, theme.Dark, theme.Accent, theme.Boxes.Color),
            (copy.Name, copy.Wallpaper, copy.Dark, copy.Accent, copy.Boxes.Color));
    }

    [Fact]
    public void There_are_six_different_themes() => Assert.Equal(6, Theme.BuiltIn.Select(t => t.Name).Distinct().Count());

    [Fact]
    public void Undo_restores_previous()
    {
        var state = AppState.CreateDefault();
        state.Settings.Style.Color = "#123456";
        var wallpaper = new FakeWallpaper();

        ThemeService.Apply(state, Theme.BuiltIn[0], "new.png", wallpaper);
        ThemeService.Apply(state, Theme.BuiltIn[1], "newer.png", wallpaper);
        Assert.Equal("newer.png", wallpaper.Now["m1"]);
        Assert.Equal(Theme.BuiltIn[1].Boxes.Color, state.Settings.Style.Color);

        Assert.True(ThemeService.Undo(state, wallpaper));
        Assert.Equal("new.png", wallpaper.Now["m1"]);
        Assert.Equal(Theme.BuiltIn[0].Boxes.Color, state.Settings.Style.Color);
        Assert.False(ThemeService.Undo(state, wallpaper));
    }
}
