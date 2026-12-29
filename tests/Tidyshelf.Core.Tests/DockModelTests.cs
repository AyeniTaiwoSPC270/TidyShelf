using Tidyshelf.Core.Desktop;

namespace Tidyshelf.Core.Tests;

public class DockModelTests
{
    private static readonly AppEntry Files = new("shell:AppsFolder\\Microsoft.Windows.Explorer", "File Explorer", @"C:\Windows\explorer.exe");
    private static readonly AppEntry Browser = new("shell:AppsFolder\\Browser", "Browser", @"C:\Apps\browser.exe");
    private static readonly AppEntry Mail = new("shell:AppsFolder\\Mail.App!App", "Mail", null);
    private static readonly AppEntry[] Apps = [Files, Browser, Mail];

    private static OpenWindow Window(long handle, string exe, string? id = null) => new(handle, "Window " + handle, exe, id);

    [Fact]
    public void Pinned_apps_come_first_and_keep_their_order()
    {
        var dock = DockModel.Build([Browser.Id, Files.Id], Apps, [Window(1, @"C:\Windows\explorer.exe")]);

        Assert.Equal(["Browser", "File Explorer"], dock.Select(d => d.App.Name));
        Assert.Empty(dock[0].Windows);
        Assert.Single(dock[1].Windows);
    }

    [Fact]
    public void Windows_of_one_app_share_a_place()
    {
        var dock = DockModel.Build([], Apps, [Window(1, @"c:\apps\BROWSER.exe"), Window(2, @"C:\Apps\browser.exe")]);

        var item = Assert.Single(dock);
        Assert.Equal((Browser, false, 2), (item.App, item.Pinned, item.Windows.Count));
    }

    [Fact]
    public void A_store_app_is_found_by_its_id_because_its_program_is_shared()
    {
        var dock = DockModel.Build([Mail.Id], Apps, [Window(1, @"C:\Windows\System32\ApplicationFrameHost.exe", "Mail.App!App")]);

        Assert.Single(Assert.Single(dock).Windows);
    }

    [Fact]
    public void A_program_without_a_Start_entry_still_gets_a_place()
    {
        var dock = DockModel.Build([], Apps, [Window(1, @"D:\Tools\odd-tool.exe")]);

        Assert.Equal((@"D:\Tools\odd-tool.exe", "odd-tool"), (dock[0].App.Id, dock[0].App.Name));
    }

    [Fact]
    public void Two_store_apps_in_the_same_program_are_kept_apart()
    {
        const string frame = @"C:\Windows\System32\ApplicationFrameHost.exe";

        Assert.Equal(2, DockModel.Build([], Apps, [Window(1, frame, "One!App"), Window(2, frame, "Two!App")]).Count);
    }

    [Fact]
    public void A_pin_whose_app_was_removed_is_not_shown() =>
        Assert.Empty(DockModel.Build(["shell:AppsFolder\\Gone"], Apps, []));

    [Theory]
    [InlineData(new long[0], 0, DockAct.Open, 0)]
    [InlineData(new long[] { 5 }, 9, DockAct.Show, 5)]
    [InlineData(new long[] { 5 }, 5, DockAct.Minimise, 5)]
    [InlineData(new long[] { 5, 6 }, 9, DockAct.Show, 5)]
    [InlineData(new long[] { 5, 6 }, 5, DockAct.Show, 6)]
    [InlineData(new long[] { 5, 6 }, 6, DockAct.Show, 5)]
    public void A_click_opens_shows_or_minimises(long[] windows, long front, DockAct act, long target) =>
        Assert.Equal((act, target), DockModel.Click(windows, front));

    [Fact]
    public void A_pin_can_be_moved()
    {
        List<string> pins = ["a", "b", "c"];

        DockModel.Move(pins, "a", 2);
        Assert.Equal(["b", "c", "a"], pins);

        DockModel.Move(pins, "a", -4);
        Assert.Equal(["a", "b", "c"], pins);

        DockModel.Move(pins, "not pinned", 1);
        Assert.Equal(["a", "b", "c"], pins);
    }

    [Fact]
    public void Search_puts_the_best_name_first()
    {
        AppEntry App(string name) => new(name, name, null);
        AppEntry[] all = [App("Notepad++"), App("OneNote"), App("Sticky Notes"), App("Paint")];

        Assert.Equal(["Notepad++", "Sticky Notes", "OneNote"], DockModel.Search(all, "note").Select(a => a.Name));
        Assert.Empty(DockModel.Search(all, "zzz"));
    }

    [Fact]
    public void First_pins_follow_the_old_taskbar_and_then_everyday_apps()
    {
        var pins = DockModel.FirstPins(Apps, [@"C:\Apps\browser.exe", @"C:\Missing\x.exe"], [Files.Id, Browser.Id, "shell:AppsFolder\\NotHere"]);

        Assert.Equal([Browser.Id, Files.Id], pins);
    }
}
