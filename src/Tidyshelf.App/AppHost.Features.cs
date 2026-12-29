using Tidyshelf.App.Screenshots;
using Tidyshelf.App.Tray;
using Forms = System.Windows.Forms;

namespace Tidyshelf.App;

internal partial class AppHost
{
    partial void AddFeatureMenu(Forms.ToolStripItemCollection items)
    {
        TrayIcon.Add(items, L.T("Search"), ShowSearch);
        TrayIcon.Add(items, L.T("Start launcher"), ShowStart);
        TrayIcon.Add(items, L.T("Private box"), ShowPrivateBox);
        TrayIcon.Add(items, L.T("AI tools"), ShowAi);
        TrayIcon.Add(items, L.T("New folder portal"), Boxes.CreatePortal);
        var shots = new Forms.ToolStripMenuItem(L.T("Screenshot"));
        foreach (var (name, kind) in ScreenshotKinds())
            TrayIcon.Add(shots.DropDownItems, name, () => TakeScreenshot(kind));
        items.Add(shots);
        AddWidgetMenu(items);
        TrayIcon.Add(items, L.T("Settings"), ShowSettings);
    }

    private Search.SearchBar? _search;

    public void ShowSearch()
    {
        if (_search != null) { _search.Activate(); return; }
        var desktop = Boxes.State.Layout.Boxes.SelectMany(b => b.Items).Select(i => i.Path).Where(p => p != Core.Model.ItemRef.RecycleBin);
        _search = new Search.SearchBar(() => desktop, Boxes.Settings.SearchFolders);
        _search.Closed += (_, _) => _search = null;
        _search.Show();
    }

    public static (string, ShotKind)[] ScreenshotKinds() =>
    [
        (L.T("Region"), ShotKind.Region), (L.T("Window (in 3 seconds)"), ShotKind.Window),
        (L.T("Full screen"), ShotKind.FullScreen), (L.T("Scrolling area (Esc stops)"), ShotKind.Scrolling),
    ];

    public async void TakeScreenshot(ShotKind kind)
    {
        try { await Capture.Run(kind); }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or System.Runtime.InteropServices.ExternalException or IOException or ArgumentException or UnauthorizedAccessException)
        {
            Ui.Error(e.Message);
        }
    }

    partial void RegisterFeatureHotkeys(List<string> failed)
    {
        var key = Boxes.Settings.SearchKey;
        if (key.Length > 0 && !_hotkeys.Register(key, ShowSearch, null)) failed.Add(key);
        var start = Boxes.Settings.StartMenuKey;
        if (start.Length > 0 && !_hotkeys.Register(start, ShowStart, null)) failed.Add(start);
    }

    partial void RunFeature(string command)
    {
        if (command == "settings") ShowSettings();
    }
}
