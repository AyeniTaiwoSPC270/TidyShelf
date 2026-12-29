using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Tidyshelf.App.Wallpapers;
using Tidyshelf.Core.Wallpapers;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private const string LiveFiles = "*.mp4;*.wmv;*.m4v;*.mov;*.avi;*.mkv;*.gif", WallpaperFiles = "|*.jpg;*.jpeg;*.png;*.bmp;" + LiveFiles;
    private bool _wallpaperLive;
    private string _wallpaperSearch = "";
    private string? _wallpaperCategory;
    private WallpaperSort _wallpaperSort;
    private int _wallpaperMonitor = -1;

    private UIElement WallpaperTab()
    {
        var state = _host.Boxes.State;
        var builtIn = BuiltIn.Entries();
        var all = builtIn.Concat(state.Wallpapers).ToList();
        var gallery = new WrapPanel();
        IReadOnlyList<string> monitors = [];
        string? unavailable = null;
        try { monitors = DesktopWallpaper.Monitors(); }
        catch (COMException) { unavailable = L.T("Windows did not let Tidyshelf read the wallpaper, so per-monitor wallpapers are not available."); }

        void Fill()
        {
            gallery.Children.Clear();
            foreach (var entry in WallpaperLibrary.Find(all, _wallpaperSearch, _wallpaperCategory, _wallpaperSort, _wallpaperLive).Take(100))
                gallery.Children.Add(WallpaperCard(entry, !builtIn.Contains(entry), monitors));
            if (gallery.Children.Count == 0) gallery.Children.Add(Ui.Text(_wallpaperLive ? L.T("No live wallpapers yet. Add a video or GIF with the button above, or drop one here.") : L.T("Nothing here. Add pictures or videos of your own.")));
        }

        void Add(string path)
        {
            WallpaperLibrary.Add(state.Wallpapers, path, L.T("Mine"), DateTime.UtcNow);
            _host.Boxes.Changed();
            Reload();
        }

        var search = new TextBox { Width = 200, Text = _wallpaperSearch, ToolTip = L.T("Search") };
        System.Windows.Automation.AutomationProperties.SetName(search, L.T("Search wallpapers"));
        search.TextChanged += (_, _) => { _wallpaperSearch = search.Text; Fill(); };

        var categories = new WrapPanel();
        foreach (var (name, value, live) in all.Select(e => (e.Category, (string?)e.Category, false)).Distinct().Prepend((L.T("Live"), null, true)).Prepend((L.T("All"), null, false)))
        {
            var pill = new RadioButton { GroupName = "wallpapers", Content = name, IsChecked = value == _wallpaperCategory && live == _wallpaperLive };
            pill.SetResourceReference(StyleProperty, "TabItemPill");
            pill.Checked += (_, _) => { (_wallpaperCategory, _wallpaperLive) = (value, live); Fill(); };
            categories.Children.Add(pill);
        }
        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
        var find = Ui.Row(Icons.Get(Icons.Search, 18), search);
        find.Margin = new Thickness(0);
        DockPanel.SetDock(find, Dock.Right);
        top.Children.Add(find);
        top.Children.Add(categories);

        var targets = new List<(string, int)> { (L.T("All monitors"), -1) };
        targets.AddRange(monitors.Select((_, i) => (L.F("Monitor {0}", i + 1), i)));

        Fill();
        // Videos were hard to find among the options below the pictures, so they have their own place on top.
        var addLive = Ui.Primary(L.T("Add live wallpaper"), () =>
        {
            var dialog = new OpenFileDialog { Filter = L.T("Videos and GIFs") + "|" + LiveFiles };
            if (dialog.ShowDialog(this) == true) AddLive(dialog.FileName);
        });
        var playing = _host.Playing;
        var liveCard = Ui.Card(Ui.Line(playing == null ? L.T("Live wallpaper") : L.F("Playing: {0}", playing.Name), playing == null ? addLive
                : Ui.Row(addLive, Ui.Button(L.T("Stop"), () => { _host.StopLiveWallpaper(); Reload(); })),
            L.T("Choose a video or GIF and it plays behind your icons, without sound.")),
            Ui.Switch(L.T("Pause while Windows saves battery"), _host.Boxes.Settings.PauseToSaveBattery, on => { _host.Boxes.Settings.PauseToSaveBattery = on; _host.Boxes.Changed(); },
                L.T("A moving wallpaper uses some battery.")));

        void AddLive(string path)
        {
            WallpaperLibrary.Add(state.Wallpapers, path, L.T("Mine"), DateTime.UtcNow);
            if (state.Wallpapers.FirstOrDefault(e => Core.Model.ItemRef.PathComparer.Equals(e.Path, path)) is { } entry) _host.ApplyWallpaper(entry, null);
            _host.Boxes.Changed();
            Reload();
        }

        var panel = Ui.Stack(liveCard, top, gallery, Ui.Section(L.T("Your own"),
            Ui.Wrap(
                Ui.Primary(L.T("Add files"), () =>
                {
                    var dialog = new OpenFileDialog { Multiselect = true, Filter = L.T("Pictures and videos") + WallpaperFiles };
                    if (dialog.ShowDialog(this) == true) foreach (var file in dialog.FileNames) Add(file);
                }),
                Ui.Button(L.T("Add folder"), () => { var dialog = new OpenFolderDialog(); if (dialog.ShowDialog(this) == true) Add(dialog.FolderName); }),
                Ui.Button(L.T("Restore previous wallpaper"), _host.RestoreWallpaper)),
            Ui.Choice(L.T("Sort by"), [(L.T("Name"), WallpaperSort.Name), (L.T("Newest"), WallpaperSort.Newest)], _wallpaperSort, v => { _wallpaperSort = v; Fill(); }),
            Ui.Choice(L.T("Apply pictures to"), targets, _wallpaperMonitor, v => _wallpaperMonitor = v),
            Ui.Hint(L.T("Live wallpapers play on the main monitor and pause for full-screen apps and the lock screen."))));
        (panel.AllowDrop, panel.Background) = (true, Brushes.Transparent);
        panel.Drop += (_, e) =>
        {
            if (e.Data.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } files) return;
            if (files is [var one] && new WallpaperEntry { Path = one }.IsLive) { AddLive(one); return; }
            foreach (var file in files) WallpaperLibrary.Add(state.Wallpapers, file, L.T("Mine"), DateTime.UtcNow);
            _host.Boxes.Changed();
            Reload();
        };
        if (unavailable != null) panel.Children.Add(Ui.Hint(unavailable));
        return panel;
    }

    private FrameworkElement WallpaperCard(WallpaperEntry entry, bool mine, IReadOnlyList<string> monitors)
    {
        var picture = new Border { Width = 262, Height = 148, CornerRadius = new CornerRadius(14), Background = GlassBrushes.Backdrop() };
        // Large pictures and videos are read away from the interface thread.
        _ = BuiltIn.Preview(entry).ContinueWith(t =>
        {
            if (t.Result is { } small) picture.Background = new ImageBrush(small) { Stretch = Stretch.UniformToFill };
        }, TaskScheduler.FromCurrentSynchronizationContext());
        if (entry.IsLive)
        {
            var badge = new StackPanel { Orientation = Orientation.Horizontal, Children = { Icons.Get(Icons.Play, 13, Brushes.White), new TextBlock { Text = L.T("Live"), FontSize = 12, Foreground = Brushes.White, Margin = new Thickness(5, 0, 0, 0) } } };
            picture.Child = new Border { Child = badge, Background = new SolidColorBrush(Color.FromArgb(0xB0, 14, 16, 36)), CornerRadius = new CornerRadius(10), Padding = new Thickness(9, 3, 10, 4), Margin = new Thickness(9), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        }

        var name = new TextBlock { Text = entry.Name, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        var apply = Ui.Button(L.T("Use"), () =>
        {
            var before = _host.Boxes.State.LiveWallpaper;
            _host.ApplyWallpaper(entry, _wallpaperMonitor >= 0 && _wallpaperMonitor < monitors.Count ? monitors[_wallpaperMonitor] : null);
            if (_host.Boxes.State.LiveWallpaper != before) Reload();
        });
        System.Windows.Automation.AutomationProperties.SetName(apply, L.F("Use {0}", entry.Name));
        var tools = new StackPanel { Orientation = Orientation.Horizontal };
        if (mine) tools.Children.Add(Ui.IconButton(Icons.Trash, L.F("Remove {0} from this list", entry.Name), () =>
        {
            _host.Boxes.State.Wallpapers.Remove(entry);
            _host.Boxes.Changed();
            Reload();
        }, bare: true));
        tools.Children.Add(apply);
        var line = new DockPanel { Margin = new Thickness(4, 4, 0, 0) };
        DockPanel.SetDock(tools, Dock.Right);
        line.Children.Add(tools);
        line.Children.Add(name);
        var card = Ui.Stack(picture, line);
        (card.Width, card.Margin) = (262, new Thickness(0, 0, 14, 14));
        return card;
    }

    private UIElement WallpaperMaker()
    {
        var (x, y, loop) = (0.5, 0.5, true);
        return Ui.Section(L.T("Make a wallpaper from a picture, video or GIF"),
            Ui.Text(L.T("Choose which part to keep when the picture does not fit your screen.")),
            Ui.Slider(L.T("Left to right"), x, 0, 1, v => x = v),
            Ui.Slider(L.T("Top to bottom"), y, 0, 1, v => y = v),
            Ui.Switch(L.T("Loop videos"), loop, v => loop = v),
            Ui.Primary(L.T("Choose file and create"), () =>
            {
                var dialog = new OpenFileDialog { Filter = L.T("Pictures and videos") + WallpaperFiles };
                if (dialog.ShowDialog(this) != true) return;
                _host.CreateWallpaper(dialog.FileName, x, y, loop);
                Show(Icons.Picture);
            }));
    }
}
