using System.Windows.Threading;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Desktop;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Rules;

namespace Tidyshelf.App.Boxes;

public partial class BoxManager
{
    private readonly List<FileSystemWatcher> _watchers = [];
    private DispatcherTimer? _debounce;
    private IReadOnlyList<ItemRef> _desktop = [];

    public event Action<string>? Notify;

    /// <summary>Holds unboxed icons while the real desktop icons are hidden. Not part of any page.</summary>
    public Box? DesktopBox => Settings.HideDesktopIcons && !QuickHidden ? State.DesktopBox ??= new Box { Title = L.T("Desktop") } : null;

    private static string[] DesktopFolders =>
    [
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
    ];

    private IReadOnlyList<ItemType> AllTypes => [.. ItemTypes.BuiltIn, .. State.CustomTypes];

    private string IconMarker => Path.Combine(_store.Folder, "icons-hidden");

    public void StartWatching()
    {
        // Icons left hidden by a crash come back before the setting is applied again.
        if (File.Exists(IconMarker)) RestoreIcons();

        _debounce = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _debounce.Tick += (_, _) => { _debounce.Stop(); Rescan(); };
        foreach (var folder in DesktopFolders.Where(Directory.Exists))
        {
            var watcher = new FileSystemWatcher(folder) { EnableRaisingEvents = true };
            FileSystemEventHandler changed = (_, _) => _debounce.Dispatcher.BeginInvoke(() => { _debounce.Stop(); _debounce.Start(); });
            watcher.Created += changed;
            watcher.Deleted += changed;
            watcher.Renamed += (s, e) => changed(s, e);
            _watchers.Add(watcher);
        }
        Rescan();
        ApplyIconVisibility();
    }

    public void Rescan()
    {
        IReadOnlyList<ItemRef> found = [];
        Ui.Safe(() => found = DesktopScanner.Scan(DesktopFolders).ToList());
        _desktop = found;

        var result = Reconciler.Reconcile(State.Layout, _desktop, Exists, Settings.ShortcutsReturn);
        Missing = result.Missing.ToHashSet(ItemRef.PathComparer);

        var known = State.KnownDesktopItems.ToHashSet(ItemRef.PathComparer);
        var firstRun = known.Count == 0;
        var fresh = result.New.Where(i => !known.Contains(i.Path)).ToList();
        State.KnownDesktopItems = _desktop.Select(i => i.Path).ToList();

        // Only genuinely new items are sorted automatically, so removing one from a box sticks.
        if (!firstRun && fresh.Count > 0)
        {
            var placed = RuleEngine.Apply(State.Layout, fresh, State.Rules, AllTypes, ApplyScope.Unassigned, Shell.ShortcutTarget);
            if (Settings.NotifyNewIcons)
                Notify?.Invoke(L.F("{0} new desktop item(s); {1} sorted into boxes.", fresh.Count, placed));
        }
        Changed();
        ItemsChanged(rescanned: true);
    }

    private static bool Exists(string path) => File.Exists(path) || Directory.Exists(path);

    public void ItemsChanged(bool rescanned = false)
    {
        Missing = State.Layout.Boxes.SelectMany(b => b.Items).Select(i => i.Path).Where(p => !Exists(p)).ToHashSet(ItemRef.PathComparer);
        ShellIcons.Clear();
        if (DesktopBox is { } box) box.Items = _desktop.Where(i => State.Layout.Find(i.Path) == null).ToList();
        Refresh();
    }

    private Core.Extras.SortUndo? _undo;

    public bool CanUndoSort => _undo != null;

    public void UndoSort()
    {
        _undo?.Restore(State.Layout);
        _undo = null;
        Changed();
        ItemsChanged();
    }

    public IReadOnlyList<Core.Extras.Suggestion> SuggestBoxes() =>
        Core.Extras.BoxSuggester.Suggest(State.Layout, _desktop, AllTypes, Shell.ShortcutTarget);

    public void AddSuggested(IEnumerable<Core.Extras.Suggestion> suggestions)
    {
        _undo = Core.Extras.SortUndo.Capture(State.Layout);
        foreach (var suggestion in suggestions)
        {
            var box = CreateAtDefaultPlace();
            box.Title = L.T(suggestion.Title);
            foreach (var item in suggestion.Items) State.Layout.Place(box.Id, item);
        }
        Changed();
        ShowPage();
        ItemsChanged();
    }

    public int Organize(ApplyScope scope)
    {
        _undo = Core.Extras.SortUndo.Capture(State.Layout);
        var placed = RuleEngine.Apply(State.Layout, _desktop, State.Rules, AllTypes, scope, Shell.ShortcutTarget);
        Changed();
        ItemsChanged();
        return placed;
    }

    public void ApplyIconVisibility()
    {
        // With boxes switched off there would be no Desktop box, so the icons must stay.
        if ((Settings.HideDesktopIcons && Settings.BoxesEnabled) || QuickHidden) HideIcons();
        else if (File.Exists(IconMarker)) RestoreIcons();
        if (DesktopBox is { } box) box.Items = _desktop.Where(i => State.Layout.Find(i.Path) == null).ToList();
    }

    private void HideIcons()
    {
        // Icons the user had already hidden in Explorer are left alone, so they are not "restored" later.
        if (!File.Exists(IconMarker) && !DesktopIcons.IsVisible) return;
        Directory.CreateDirectory(_store.Folder);
        File.WriteAllText(IconMarker, "Tidyshelf hid the desktop icons. Run Tidyshelf.App.exe --restore-icons to show them.");
        DesktopIcons.SetVisible(false);
    }

    public void RestoreIcons()
    {
        DesktopIcons.SetVisible(true);
        File.Delete(IconMarker);
    }

    /// <summary>Puts the desktop back the way it was found. Called on every way out.</summary>
    public void Shutdown()
    {
        foreach (var watcher in _watchers) watcher.Dispose();
        _watchers.Clear();
        if (File.Exists(IconMarker)) RestoreIcons();
        SaveNow();
    }
}
