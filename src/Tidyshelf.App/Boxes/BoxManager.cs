using System.Windows.Threading;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Desktop;
using Tidyshelf.Core.Geometry;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Storage;
using Rect = Tidyshelf.Core.Model.Rect;

namespace Tidyshelf.App.Boxes;

/// <summary>Owns the box windows and keeps them in step with the saved state.</summary>
public partial class BoxManager
{
    private readonly Store _store;
    private readonly List<BoxWindow> _windows = [];
    private bool _desktopShown;
    private readonly DispatcherTimer _save = new() { Interval = TimeSpan.FromMilliseconds(500) };

    public BoxManager(AppState state, Store store)
    {
        State = state;
        _store = store;
        _save.Tick += (_, _) => SaveNow();
    }

    public AppState State { get; }
    public Settings Settings => State.Settings;
    public bool QuickHidden { get; private set; }
    public HashSet<string> Missing { get; private set; } = new(ItemRef.PathComparer);

    public event Action? Saved;

    public Page Page => State.Layout.Pages[Math.Clamp(State.Layout.CurrentPage, 0, State.Layout.Pages.Count - 1)];

    public void Changed()
    {
        _save.Stop();
        _save.Start();
    }

    public void SaveNow()
    {
        _save.Stop();
        Ui.Safe(() => _store.Save(State));
        Saved?.Invoke();
    }

    public void ShowPage()
    {
        foreach (var window in _windows.ToList()) window.Close();
        _windows.Clear();
        _desktopShown = false;
        if (!Settings.BoxesEnabled) return;

        var boxes = Page.Boxes.ToList();
        _desktopShown = DesktopBox is { Items.Count: > 0 };
        if (_desktopShown) boxes.Add(DesktopBox!);
        foreach (var group in boxes.GroupBy(b => b.TabGroup ?? b.Id))
        {
            var visible = group.Where(b => Visibility.IsVisible(b, QuickHidden)).ToList();
            if (visible.Count == 0) continue;
            var window = new BoxWindow(this, visible);
            _windows.Add(window);
            window.Show();
        }
    }

    /// <summary>Redraws every box after items or appearance changed, without recreating windows.</summary>
    public void Refresh()
    {
        foreach (var window in _windows) window.Render();
    }

    public Box Create(string title, Rect bounds)
    {
        var box = new Box { Title = title };
        box.BoundsByResolution[ResolutionKey] = Placement.Clamp(bounds, Shell.Screens());
        Page.Boxes.Add(box);
        Changed();
        ShowPage();
        return box;
    }

    public Box CreateAtDefaultPlace()
    {
        var screen = Shell.Screens()[0];
        var wanted = new Rect(screen.X + 80, screen.Y + 80, 320, 240);
        return Create(L.T("New box"), Placement.Avoid(wanted, _windows.Select(w => w.Bounds).ToList(), screen));
    }

    public void CreatePortal()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog();
        if (dialog.ShowDialog() != true) return;
        var box = CreateAtDefaultPlace();
        box.PortalPath = dialog.FolderName;
        box.Title = Path.GetFileName(Path.TrimEndingDirectorySeparator(dialog.FolderName)) is { Length: > 0 } name ? name : dialog.FolderName;
        Changed();
        ShowPage();
    }

    public void Delete(Box box)
    {
        foreach (var page in State.Layout.Pages) page.Boxes.Remove(box);
        State.Rules.RemoveAll(r => r.BoxId == box.Id);
        Changed();
        ShowPage();
    }

    public void SetAllRolledUp(bool v)
    {
        foreach (var box in Page.Boxes) box.RolledUp = v;
        Changed();
        ShowPage();
    }

    public void SetEnabled(bool v)
    {
        Settings.BoxesEnabled = v;
        ApplyIconVisibility();
        Changed();
        ShowPage();
    }

    public void SetQuickHidden(bool hidden)
    {
        QuickHidden = hidden;
        ApplyIconVisibility();
        ShowPage();
    }

    public static string ResolutionKey => Placement.ResolutionKey(Shell.Screens());

    public Rect BoundsFor(Box box)
    {
        var screens = Shell.Screens();
        var key = Placement.ResolutionKey(screens);
        var saved = box.BoundsByResolution.GetValueOrDefault(key)
                    ?? box.BoundsByResolution.Values.FirstOrDefault()
                    ?? new Rect(screens[0].X + 80, screens[0].Y + 80, 320, 240);
        return Placement.Clamp(saved, screens);
    }

    /// <summary>Applies the layout options after a move or resize. Holding Shift skips them.</summary>
    internal Rect Arrange(BoxWindow window, Rect bounds, bool resized)
    {
        var free = Settings.ShiftOverrides && System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Shift);
        var screens = Shell.Screens();
        if (!free)
        {
            if (resized && Settings.SizeToCells) bounds = window.SizeToItems(bounds);
            if (!resized && Settings.SnapWhenMoving) bounds = Placement.Snap(bounds, _windows.Where(w => w != window).Select(w => w.Bounds).ToList());
            if (Settings.AvoidIcons)
            {
                var screen = screens.FirstOrDefault(s => Placement.Overlaps(s, bounds)) ?? screens[0];
                bounds = Placement.Avoid(bounds, IconPositions.Read(), screen);
            }
        }
        return Placement.Clamp(bounds, screens);
    }

    public void ResetPositions()
    {
        var screen = Shell.Screens()[0];
        var x = screen.X + 20;
        var y = screen.Y + 20;
        foreach (var box in Page.Boxes)
        {
            if (x + 320 > screen.X + screen.W) { x = screen.X + 20; y += 260; }
            box.BoundsByResolution[ResolutionKey] = Placement.Clamp(new Rect(x, y, 320, 240), [screen]);
            x += 340;
        }
        Changed();
        ShowPage();
    }

    internal BoxWindow? WindowAt(System.Windows.Point point, BoxWindow except) =>
        _windows.FirstOrDefault(w => w != except && w.TitleContains(point));

    internal void Raise(bool raised)
    {
        foreach (var window in _windows.Where(w => !w.ExcludedFromQuickAccess)) DesktopHost.Raise(window, raised);
    }
}
