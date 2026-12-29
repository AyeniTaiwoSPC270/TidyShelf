using Tidyshelf.Core.Model;
using Tidyshelf.Core.Storage;

namespace Tidyshelf.Core.Tests;

public sealed class StoreTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private string Main => Path.Combine(_temp.Path, "state.json");

    public void Dispose() => _temp.Dispose();

    private static AppState WithBox(string title)
    {
        var state = AppState.CreateDefault();
        var box = new Box { Title = title };
        box.BoundsByResolution["1920x1080"] = new Rect(1, 2, 3, 4);
        state.Layout.Pages[0].Boxes.Add(box);
        return state;
    }

    [Fact]
    public void Roundtrip_preserves_boxes()
    {
        new Store(_temp.Path).Save(WithBox("Work"));
        var loaded = new Store(_temp.Path).Load();
        Assert.Equal(LoadSource.Main, loaded.Source);
        var box = Assert.Single(loaded.State.Layout.Boxes);
        Assert.Equal("Work", box.Title);
        Assert.Equal(new Rect(1, 2, 3, 4), box.BoundsByResolution["1920x1080"]);
    }

    [Fact]
    public void Settings_from_before_the_dock_still_load()
    {
        new Store(_temp.Path).Save(WithBox("Work"));
        var text = File.ReadAllText(Main);
        File.WriteAllText(Main, text.Replace("\"SearchKey\"", "\"Taskbar\": \"Blur\", \"TaskbarColor\": \"#112233\", \"StartStyle\": \"Grid\", \"StartMenuKey\": \"\", \"SearchKey\""));
        Assert.NotEqual(text, File.ReadAllText(Main));

        var loaded = new Store(_temp.Path).Load();

        Assert.Equal((LoadSource.Main, false), (loaded.Source, loaded.State.Settings.Makeover));
    }

    [Fact]
    public void Corrupt_main_loads_backup()
    {
        var store = new Store(_temp.Path);
        store.Save(WithBox("Old"));
        store.Save(WithBox("New"));
        File.WriteAllText(Main, "{ half");
        var loaded = store.Load();
        Assert.Equal(LoadSource.Backup, loaded.Source);
        Assert.Equal("Old", Assert.Single(loaded.State.Layout.Boxes).Title);
        Assert.True(File.Exists(Path.Combine(_temp.Path, "state.corrupt.json")));
    }

    [Fact]
    public void Saving_after_a_corrupt_main_keeps_the_good_backup()
    {
        var store = new Store(_temp.Path);
        store.Save(WithBox("Old"));
        store.Save(WithBox("New"));
        File.WriteAllText(Main, "{ half");
        store.Save(store.Load().State);
        File.WriteAllText(Main, "{ half");
        Assert.Equal(LoadSource.Backup, store.Load().Source);
    }

    [Fact]
    public void Both_corrupt_gives_Fresh_and_keeps_files()
    {
        File.WriteAllText(Main, "{ half");
        File.WriteAllText(Path.Combine(_temp.Path, "state.backup.json"), "{}");
        var loaded = new Store(_temp.Path).Load();
        Assert.Equal(LoadSource.Fresh, loaded.Source);
        Assert.Equal("{ half", File.ReadAllText(Path.Combine(_temp.Path, "state.corrupt.json")));
        Assert.Equal("{}", File.ReadAllText(Path.Combine(_temp.Path, "state.backup.corrupt.json")));
    }

    [Fact]
    public void Leftover_tmp_is_ignored()
    {
        var store = new Store(_temp.Path);
        store.Save(WithBox("Kept"));
        File.WriteAllText(Main + ".tmp", "garbage");
        Assert.Equal(LoadSource.Main, store.Load().Source);
        store.Save(WithBox("Next"));
        Assert.Equal("Next", Assert.Single(store.Load().State.Layout.Boxes).Title);
    }

    [Fact]
    public void Defaults_match_the_plan()
    {
        var settings = new Settings();
        Assert.False(settings.HideDesktopIcons);
        Assert.Equal("Alt+T", settings.ToggleQuickAccessKey);
        Assert.Equal("Ctrl+Alt+Right", settings.NextPageKey);
    }
}
