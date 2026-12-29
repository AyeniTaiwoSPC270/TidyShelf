using Tidyshelf.App.Looks;
using Tidyshelf.App.Tray;
using Tidyshelf.App.Widgets;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Widgets;
using Forms = System.Windows.Forms;

namespace Tidyshelf.App;

internal partial class AppHost
{
    private readonly Dictionary<string, WidgetWindow> _widgetWindows = [];

    public IReadOnlyList<Widget> Widgets { get; private set; } = [];

    partial void StartFeatures()
    {
        Widgets = CreateWidgets().ToList();
        Wallpapers.DesktopBackdrop.Start();
        ShowWidgets();
        StartLiveWallpaper();
        // Left by the AI tools and the taskbar colours of earlier versions. Nothing uses them any more.
        Ui.Safe(() => { foreach (var old in new[] { "ai.key", "image.key", "taskbar-styled" }.Select(name => Path.Combine(App.DataFolder, name)).Where(File.Exists)) File.Delete(old); });
        if (Boxes.Settings.Makeover) StartMakeover();
        // The taskbar can still be hidden from last time when the PC lost power.
        else Makeover.WindowsBar.Restore();
        // The timer and reminders run whether or not their widgets are showing.
        _minute.Tick += (_, _) => CheckTimers();
        _minute.Start();
    }

    private readonly System.Windows.Threading.DispatcherTimer _minute = new() { Interval = TimeSpan.FromSeconds(1) };

    public PomodoroTimer Pomodoro { get; } = new();

    private void CheckTimers()
    {
        if (Pomodoro.Tick())
            _tray.Notify(Pomodoro.Phase == PomodoroPhase.Break ? L.T("Focus finished. Take a short break.") : L.T("Break over. Back to focus."));

        var now = DateTime.Now;
        var last = Boxes.State.RemindersCheckedAt ?? now;
        var due = Recurrence.Due(Boxes.State.Events, last, now);
        foreach (var e in due) _tray.Notify(L.F("Reminder: {0}", e.Title));
        var save = due.Count > 0 || Boxes.State.RemindersCheckedAt == null || now - last > TimeSpan.FromMinutes(1);
        if (due.Count > 0 || save)
        {
            Boxes.State.RemindersCheckedAt = now;
            Boxes.Changed();
        }
    }

    private IEnumerable<(string Icon, string Name, Action Run)> QuickTools() =>
    [
        (Icons.Search, L.T("Search"), ShowSearch),
        (Icons.NewBox, L.T("New box"), () => Run("new-box")),
        (Icons.NewFolder, L.T("Folder portal"), Boxes.CreatePortal),
        (Icons.Crop, L.T("Screenshot"), () => TakeScreenshot(Screenshots.ShotKind.Region)),
        (Icons.Note, L.T("Notes"), () => SetWidget("notes", true)),
        (Icons.Lock, L.T("Private box"), ShowPrivateBox),
        (Icons.Picture, L.T("Wallpapers"), () => ShowSettings(Icons.Picture)),
        (Icons.Eye, L.T("Hide or show everything"), () => Boxes.SetQuickHidden(!Boxes.QuickHidden)),
    ];

    /// <summary>A second set for the Widgets page, because a view can only be in one window.</summary>
    public IEnumerable<Widget> PreviewWidgets() => CreateWidgets().Select(widget =>
    {
        if (widget.Id != "notes" || Boxes.State.Notes.Count > 0) return widget;
        var sample = new AppState { Notes = [new StickyNote { Text = L.T("Write something to remember here.") }, new StickyNote { Color = "#CFE4FF" }] };
        return new NotesWidget(sample, () => { });
    });

    private IEnumerable<Widget> CreateWidgets()
    {
        yield return new ClockWidget(Boxes.State, Boxes.Changed);
        yield return new NotesWidget(Boxes.State, Boxes.Changed);
        yield return new ScheduleWidget(Boxes.State, Boxes.Changed);
        yield return new PomodoroWidget(Pomodoro);
        yield return new MusicWidget();
        yield return new WeatherWidget(Boxes.State, Boxes.Changed);
        yield return new QuickToolsWidget(QuickTools);
    }

    public bool IsEnabled(string id) => Boxes.State.Widgets.TryGetValue(id, out var s) && s.Enabled;

    public void SetWidget(string id, bool enabled)
    {
        if (!Boxes.State.Widgets.TryGetValue(id, out var state)) Boxes.State.Widgets[id] = state = new WidgetState();
        state.Enabled = enabled;
        Boxes.Changed();
        ShowWidgets();
    }

    public void ShowWidgets()
    {
        foreach (var window in _widgetWindows.Values) window.Close();
        _widgetWindows.Clear();
        // Widgets cannot reuse a view still attached to a closed window, so they are rebuilt.
        Widgets = CreateWidgets().ToList();
        foreach (var widget in Widgets.Where(w => IsEnabled(w.Id)))
        {
            widget.Start();
            var window = new WidgetWindow(Boxes, widget);
            _widgetWindows[widget.Id] = window;
            window.Show();
        }
    }

    private void AddWidgetMenu(Forms.ToolStripItemCollection items)
    {
        var menu = new Forms.ToolStripMenuItem(L.T("Widgets"));
        foreach (var widget in Widgets)
            TrayIcon.Add(menu.DropDownItems, widget.Name, () => SetWidget(widget.Id, !IsEnabled(widget.Id)), IsEnabled(widget.Id));
        items.Add(menu);
    }

    partial void StopFeatures()
    {
        // First, so that nothing that goes wrong later can leave the PC without a taskbar.
        StopMakeover();
        _minute.Stop();
        Wallpapers.DesktopBackdrop.Stop();
        _live?.Dispose();
        _private?.Close();
        foreach (var window in _widgetWindows.Values) window.Close();
        _widgetWindows.Clear();
    }
}
