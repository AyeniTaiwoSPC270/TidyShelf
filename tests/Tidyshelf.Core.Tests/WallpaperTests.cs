using Tidyshelf.Core.Model;
using Tidyshelf.Core.Wallpapers;

namespace Tidyshelf.Core.Tests;

public sealed class WallpaperTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private readonly List<WallpaperEntry> _library = [];

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void Adding_a_folder_takes_pictures_and_videos_once()
    {
        _temp.File("b.jpg");
        _temp.File("a.MP4");
        _temp.File("notes.txt");
        Assert.Equal(2, WallpaperLibrary.Add(_library, _temp.Path, "Nature", DateTime.UtcNow));
        Assert.Equal(0, WallpaperLibrary.Add(_library, _temp.Path, "Nature", DateTime.UtcNow));
        Assert.True(Assert.Single(_library, e => e.Path.EndsWith("a.MP4")).IsLive);
    }

    [Fact]
    public void Search_filters_by_name_and_category_and_sorts()
    {
        _library.Add(new() { Path = @"C:\w\beach.jpg", Category = "Sea", Added = new DateTime(2026, 1, 1) });
        _library.Add(new() { Path = @"C:\w\alps.jpg", Category = "Hills", Added = new DateTime(2026, 2, 1) });
        Assert.Equal(["alps", "beach"], WallpaperLibrary.Find(_library, "", null, WallpaperSort.Name).Select(e => e.Name));
        Assert.Equal(["alps", "beach"], WallpaperLibrary.Find(_library, "", null, WallpaperSort.Newest).Select(e => e.Name));
        Assert.Equal("beach", Assert.Single(WallpaperLibrary.Find(_library, "EAC", null, WallpaperSort.Name)).Name);
        Assert.Equal("alps", Assert.Single(WallpaperLibrary.Find(_library, "", "Hills", WallpaperSort.Name)).Name);
    }

    [Theory]
    [InlineData("rain.mp4")]
    [InlineData("rain.MKV")]
    [InlineData("rain.avi")]
    [InlineData("rain.gif")]
    public void Videos_and_gifs_are_live(string file) => Assert.True(new WallpaperEntry { Path = @"C:\w\" + file }.IsLive);

    [Fact]
    public void Live_wallpapers_can_be_shown_alone()
    {
        _library.Add(new() { Path = @"C:\w\beach.jpg" });
        _library.Add(new() { Path = @"C:\w\waves.mp4" });
        Assert.Equal("waves", Assert.Single(WallpaperLibrary.Find(_library, "", null, WallpaperSort.Name, liveOnly: true)).Name);
    }

    [Theory]
    [InlineData(false, false, false, true)]
    [InlineData(true, false, false, false)]
    [InlineData(false, true, false, false)]
    [InlineData(false, false, true, false)]
    public void Playback_pauses_on_fullscreen_lock_and_battery_saver(bool saver, bool fullscreen, bool locked, bool plays) =>
        Assert.Equal(plays, PlaybackPolicy.ShouldPlay(new PowerState(OnBattery: saver, BatterySaver: saver), fullscreen, locked, saveBattery: true));

    [Fact]
    public void Battery_saver_only_pauses_playback_when_asked_to() =>
        Assert.True(PlaybackPolicy.ShouldPlay(new PowerState(OnBattery: true, BatterySaver: true), false, false, new Settings().PauseToSaveBattery));

    [Fact]
    public void A_video_that_stands_still_is_started_again()
    {
        var watch = new StallWatch();
        bool At(double seconds) => watch.Stuck(TimeSpan.FromSeconds(seconds));
        Assert.Equal([false, false, false], new[] { At(1), At(3), At(5) });
        Assert.Equal([false, false, true], new[] { At(5), At(5), At(5) });
        // It gets time to start before the next try.
        Assert.Equal([false, false, true], new[] { At(5), At(5), At(5) });
        Assert.False(At(0.5));
        At(0.5); At(0.5);
        watch.Reset();
        Assert.False(At(0.5));
    }

    [Fact]
    public void Crop_keeps_the_screen_shape_and_stays_inside_the_picture()
    {
        var centred = Cropping.For(4000, 2000, 1920, 1080, 0.5, 0.5);
        Assert.Equal(2000d * 16 / 9, centred.W, 6);
        Assert.Equal(2000d, centred.H, 6);
        Assert.Equal((4000 - centred.W) / 2, centred.X, 6);
        var tall = Cropping.For(1000, 2000, 1920, 1080, 0.5, 1);
        Assert.Equal((0d, 1000d, 2000 - tall.H), (tall.X, tall.W, tall.Y));
    }
}
