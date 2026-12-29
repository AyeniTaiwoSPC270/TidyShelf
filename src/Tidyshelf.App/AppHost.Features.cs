using Tidyshelf.App.Tray;
using Forms = System.Windows.Forms;

namespace Tidyshelf.App;

internal partial class AppHost
{
    partial void AddFeatureMenu(Forms.ToolStripItemCollection items)
    {
        TrayIcon.Add(items, L.T("Search"), ShowSearch);
        TrayIcon.Add(items, L.T("New folder portal"), Boxes.CreatePortal);
        TrayIcon.Add(items, L.T("Settings"), ShowSettings);
    }

    private Search.SearchBar? _search;

    public void ShowSearch()
    {
        if (_search != null) { _search.Activate(); return; }
        var desktop = Boxes.State.Layout.Boxes.SelectMany(b => b.Items).Select(i => i.Path);
        _search = new Search.SearchBar(() => desktop, Boxes.Settings.SearchFolders);
        _search.Closed += (_, _) => _search = null;
        _search.Show();
    }

    partial void RegisterFeatureHotkeys(List<string> failed)
    {
        var key = Boxes.Settings.SearchKey;
        if (key.Length > 0 && !_hotkeys.Register(key, ShowSearch, null)) failed.Add(key);
    }

    partial void RunFeature(string command)
    {
        if (command == "settings") ShowSettings();
    }
}
