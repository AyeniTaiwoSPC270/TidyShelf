using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Tidyshelf.App.Wallpapers;
using Tidyshelf.Core.Wallpapers;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private string _wallpaperSearch = "";
    private string? _wallpaperCategory;
    private WallpaperSort _wallpaperSort;
    private int _wallpaperMonitor = -1;

    private UIElement WallpaperTab()
    {
        var state = _host.Boxes.State;
        var category = new TextBox { Width = 140, Text = L.T("Mine") };
        var list = new StackPanel();
        IReadOnlyList<string> monitors = [];
        string? unavailable = null;
        try { monitors = DesktopWallpaper.Monitors(); }
        catch (COMException) { unavailable = L.T("Windows did not let Tidyshelf read the wallpaper, so per-monitor wallpapers are not available."); }

        void Fill()
        {
            list.Children.Clear();
            foreach (var entry in WallpaperLibrary.Find(state.Wallpapers, _wallpaperSearch, _wallpaperCategory, _wallpaperSort).Take(100))
            {
                var picture = new Image { Width = 120, Height = 68, Stretch = System.Windows.Media.Stretch.UniformToFill };
                if (!entry.IsLive && File.Exists(entry.Path)) picture.Source = Small(entry.Path);
                var text = Ui.Text($"{entry.Name}\n{entry.Category}{(entry.IsLive ? " · " + L.T("live") : "")}");
                text.Width = 220;
                list.Children.Add(Ui.Row(picture, text,
                    Ui.Button(L.T("Apply"), () => _host.ApplyWallpaper(entry, _wallpaperMonitor >= 0 && _wallpaperMonitor < monitors.Count ? monitors[_wallpaperMonitor] : null)),
                    Ui.Button(L.T("Remove"), () => { state.Wallpapers.Remove(entry); _host.Boxes.Changed(); Fill(); })));
            }
        }

        void Add(string path)
        {
            WallpaperLibrary.Add(state.Wallpapers, path, category.Text.Trim(), DateTime.UtcNow);
            _host.Boxes.Changed();
            Reload();
        }

        var search = new TextBox { Width = 220, Text = _wallpaperSearch };
        search.TextChanged += (_, _) => { _wallpaperSearch = search.Text; Fill(); };
        var categories = new List<(string, string?)> { (L.T("All categories"), null) };
        categories.AddRange(state.Wallpapers.Select(e => e.Category).Distinct().Order().Select(c => (c, (string?)c)));
        var targets = new List<(string, int)> { (L.T("All monitors"), -1) };
        targets.AddRange(monitors.Select((_, i) => (L.F("Monitor {0}", i + 1), i)));

        var focusX = 0.5;
        var focusY = 0.5;
        var loop = true;

        var panel = Ui.Stack(
            Ui.Text(unavailable ?? ""),
            Ui.Heading(L.T("My wallpapers")),
            Ui.Row(Ui.Text(L.T("Category for new ones")), category),
            Ui.Row(
                Ui.Button(L.T("Add files"), () =>
                {
                    var dialog = new OpenFileDialog { Multiselect = true, Filter = L.T("Pictures and videos") + "|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.mp4;*.wmv;*.m4v;*.mov" };
                    if (dialog.ShowDialog() == true) foreach (var file in dialog.FileNames) Add(file);
                }),
                Ui.Button(L.T("Add folder"), () => { var dialog = new OpenFolderDialog(); if (dialog.ShowDialog() == true) Add(dialog.FolderName); }),
                Ui.Button(L.T("Restore previous wallpaper"), _host.RestoreWallpaper),
                Ui.Button(L.T("Stop live wallpaper"), _host.StopLiveWallpaper)),
            Ui.Row(Ui.Text(L.T("Search")), search),
            Ui.Choice(L.T("Category"), categories, _wallpaperCategory, v => { _wallpaperCategory = v; Fill(); }),
            Ui.Choice(L.T("Sort by"), [(L.T("Name"), WallpaperSort.Name), (L.T("Newest"), WallpaperSort.Newest)], _wallpaperSort, v => { _wallpaperSort = v; Fill(); }),
            Ui.Choice(L.T("Apply pictures to"), targets, _wallpaperMonitor, v => _wallpaperMonitor = v),
            list,
            Ui.Heading(L.T("Create your own")),
            Ui.Text(L.T("Pick a picture, video or GIF and which part of it to keep in view.")),
            Ui.Slider(L.T("Left to right"), focusX, 0, 1, v => focusX = v),
            Ui.Slider(L.T("Top to bottom"), focusY, 0, 1, v => focusY = v),
            Ui.Check(L.T("Loop videos"), loop, v => loop = v),
            Ui.Button(L.T("Choose file and create"), () =>
            {
                var dialog = new OpenFileDialog { Filter = L.T("Pictures and videos") + "|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.mp4;*.wmv;*.m4v;*.mov" };
                if (dialog.ShowDialog() != true) return;
                _host.CreateWallpaper(dialog.FileName, focusX, focusY, loop);
                Reload();
            }),
            Ui.Text(L.T("Live wallpapers play on the main monitor and pause for full-screen apps, the lock screen and battery saver.")));
        Fill();
        return panel;
    }

    private static BitmapImage? Small(string path)
    {
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = 240;
            bitmap.UriSource = new Uri(path);
            bitmap.EndInit();
            return bitmap;
        }
        catch (Exception e) when (e is IOException or NotSupportedException or UnauthorizedAccessException) { return null; }
    }
}
