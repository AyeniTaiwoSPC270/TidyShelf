using System.Windows;
using Microsoft.Win32;
using Tidyshelf.App.Boxes;
using Tidyshelf.App.Interop;
using Tidyshelf.App.Tray;
using Tidyshelf.Core.Rules;
using Tidyshelf.Core.Storage;
using Forms = System.Windows.Forms;
using Rect = Tidyshelf.Core.Model.Rect;

namespace Tidyshelf.App;

/// <summary>Connects the boxes to the tray, hotkeys and desktop events.</summary>
internal partial class AppHost
{
    private readonly TrayIcon _tray;
    private readonly Hotkeys _hotkeys = new();
    private readonly DesktopClicks _clicks = new();
    private bool _accessRaised;
    private bool _down;

    public BoxManager Boxes { get; }

    public AppHost(Store store)
    {
        var loaded = store.Load();
        Boxes = new BoxManager(loaded.State, store);
        _tray = new TrayIcon(BuildMenu, ShowHome);
        Boxes.Notify += _tray.Notify;

        if (loaded.Source == LoadSource.Backup)
            _tray.Notify(L.T("The settings file was damaged. The backup was loaded and the damaged file kept."));
        else if (loaded.Source == LoadSource.Fresh && Directory.Exists(store.Folder) && Directory.EnumerateFiles(store.Folder, "*.corrupt*").Any())
            Ui.Error(L.F("The settings and their backup could not be read, so Tidyshelf started empty. The damaged files are kept in {0}.", store.Folder));

        var settings = loaded.State.Settings;
        Boxes.StartWatching();
        if (!settings.ShowIconsAtStartup) Boxes.SetQuickHidden(true);
        else Boxes.ShowPage();

        _clicks.DoubleClicked += () => { if (Boxes.Settings.DoubleClickToHide) Boxes.SetQuickHidden(!Boxes.QuickHidden); };
        _clicks.Dragged += OfferBox;
        DesktopHost.ExplorerRestarted += (_, _) =>
        {
            // Explorer needs a moment to build its icon view again.
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            timer.Tick += (_, _) => { timer.Stop(); Boxes.ApplyIconVisibility(); Boxes.ShowPage(); ShowWidgets(); StartLiveWallpaper(); };
            timer.Start();
        };
        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
        RegisterHotkeys();
        StartSnapshots();
        StartFeatures();
        if (loaded.Source == LoadSource.Fresh) Welcome();
    }

    /// <summary>A first start would otherwise show nothing but a tray icon.</summary>
    private void Welcome()
    {
        var box = Boxes.CreateAtDefaultPlace();
        box.Title = L.T("Drag files here");
        Boxes.Changed();
        Boxes.ShowPage();
        _tray.Notify(L.T("Tidyshelf is running. Right-click its tray icon for settings and more."));
    }

    partial void StartFeatures();
    partial void StopFeatures();
    partial void RegisterFeatureHotkeys(List<string> failed);
    partial void AddFeatureMenu(Forms.ToolStripItemCollection items);
    partial void RunFeature(string command);

    private void OnDisplayChanged(object? sender, EventArgs e) => Application.Current.Dispatcher.BeginInvoke(() => { Boxes.ShowPage(); ShowWidgets(); });

    public void RegisterHotkeys()
    {
        _hotkeys.Clear();
        var settings = Boxes.Settings;
        var failed = new List<string>();
        void Add(string gesture, Action down, Action? up = null)
        {
            if (gesture.Length > 0 && !_hotkeys.Register(gesture, down, up)) failed.Add(gesture);
        }
        Add(settings.HoldQuickAccessKey, () => Boxes.Raise(true), () => { if (!_accessRaised) Boxes.Raise(false); });
        Add(settings.ToggleQuickAccessKey, () => Boxes.Raise(_accessRaised = !_accessRaised));
        Add(settings.NextPageKey, Boxes.NextPage);
        RegisterFeatureHotkeys(failed);
        if (failed.Count > 0)
            _tray.Notify(L.F("These shortcuts are invalid or used by another program: {0}", string.Join(", ", failed)));
    }

    private HomeWindow? _home;

    public void ShowHome()
    {
        if (_home == null)
        {
            _home = new HomeWindow(this);
            _home.Closed += (_, _) => _home = null;
        }
        _home.Show();
        _home.WindowState = WindowState.Normal;
        _home.Activate();
    }

    public void Run(string command)
    {
        switch (command)
        {
            case "new-box": Boxes.CreateAtDefaultPlace(); break;
            case "show":
                if (Boxes.QuickHidden) Boxes.SetQuickHidden(false);
                ShowHome();
                break;
            case "quit": Application.Current.Shutdown(); break;
            default: RunFeature(command); break;
        }
    }

    private void OfferBox(Rect area)
    {
        if (!Boxes.Settings.DrawToCreate) return;
        var window = new Window
        {
            WindowStyle = WindowStyle.ToolWindow, SizeToContent = SizeToContent.WidthAndHeight, ShowInTaskbar = false,
            Topmost = true, ResizeMode = ResizeMode.NoResize, Title = "Tidyshelf", Left = area.X + area.W, Top = area.Y + area.H,
        };
        var closed = false;
        window.Closing += (_, _) => closed = true;
        window.Deactivated += (_, _) => { if (!closed) window.Close(); };
        window.Content = Ui.Button(L.T("Create box here"), () => { window.Close(); Boxes.Create(L.T("New box"), area); });
        window.Show();
        window.Activate();
    }

    private void BuildMenu(Forms.ToolStripItemCollection items)
    {
        TrayIcon.Add(items, L.T("Open Tidyshelf"), ShowHome);
        TrayIcon.Add(items, Boxes.QuickHidden ? L.T("Show boxes and icons") : L.T("Hide boxes and icons"), () => Boxes.SetQuickHidden(!Boxes.QuickHidden));
        TrayIcon.Add(items, L.T("Boxes enabled"), () => Boxes.SetEnabled(!Boxes.Settings.BoxesEnabled), Boxes.Settings.BoxesEnabled);
        TrayIcon.Add(items, L.T("Organize now"), () => _tray.Notify(L.F("{0} item(s) sorted.", Boxes.Organize(ApplyScope.Unassigned))));
        TrayIcon.Add(items, L.T("New box"), () => Run("new-box"));
        if (Boxes.CanUndoSort) TrayIcon.Add(items, L.T("Undo last sort"), Boxes.UndoSort);

        var pages = new Forms.ToolStripMenuItem(L.T("Pages"));
        for (var i = 0; i < Boxes.State.Layout.Pages.Count; i++)
        {
            var index = i;
            TrayIcon.Add(pages.DropDownItems, Boxes.State.Layout.Pages[i].Name, () => Boxes.GoToPage(index), i == Boxes.State.Layout.CurrentPage);
        }
        pages.DropDownItems.Add(new Forms.ToolStripSeparator());
        TrayIcon.Add(pages.DropDownItems, L.T("Add page"), Boxes.AddPage);
        TrayIcon.Add(pages.DropDownItems, L.T("Rename page"), Boxes.RenamePage);
        TrayIcon.Add(pages.DropDownItems, L.T("Delete page"), Boxes.DeletePage);
        items.Add(pages);

        AddFeatureMenu(items);
        items.Add(new Forms.ToolStripSeparator());
        TrayIcon.Add(items, L.T("Restore icons"), Boxes.RestoreIcons);
        TrayIcon.Add(items, L.T("Start with Windows"), ToggleStartup, Boxes.Settings.StartWithWindows);
        TrayIcon.Add(items, L.T("Quit"), () => Application.Current.Shutdown());
    }

    private void ToggleStartup()
    {
        Registration.StartWithWindows(!Boxes.Settings.StartWithWindows);
        Boxes.Settings.StartWithWindows ^= true;
        Boxes.Changed();
    }

    public void Shutdown()
    {
        if (_down) return;
        _down = true;
        SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
        StopFeatures();
        _clicks.Dispose();
        _hotkeys.Dispose();
        _tray.Dispose();
        Boxes.Shutdown();
    }
}
