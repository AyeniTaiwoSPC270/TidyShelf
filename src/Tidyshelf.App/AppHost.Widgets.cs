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
        ShowWidgets();
        StartLiveWallpaper();
        ShowPet();
        // A crash may have left the taskbar styled: put it back before applying the setting.
        Taskbar.Restore();
        ApplyTaskbar();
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

    /// <summary>Buttons for the quick tools bar. Later features add their own here.</summary>
    private IEnumerable<(string, Action)> QuickTools()
    {
        yield return (L.T("Search"), ShowSearch);
        yield return (L.T("New box"), () => Run("new-box"));
        yield return (L.T("Folder portal"), Boxes.CreatePortal);
        yield return (L.T("Screenshot"), () => TakeScreenshot(Screenshots.ShotKind.Region));
        yield return (L.T("Notes"), () => SetWidget("notes", true));
        yield return (L.T("Private box"), ShowPrivateBox);
        yield return (L.T("Wallpaper"), ShowSettings);
        yield return (L.T("Widgets"), ShowSettings);
        foreach (var tool in MoreTools) yield return tool;
    }

    public List<(string, Action)> MoreTools { get; } = [];

    private IEnumerable<Widget> CreateWidgets()
    {
        yield return new ClockWidget(Boxes.State, Boxes.Changed);
        yield return new NotesWidget(Boxes.State, Boxes.Changed);
        yield return new ScheduleWidget(Boxes.State, Boxes.Changed);
        yield return new PomodoroWidget(Pomodoro);
        yield return new WeatherWidget(Boxes.State, Boxes.Changed);
        yield return new AiBarWidget(ShowAi);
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
        _minute.Stop();
        _live?.Dispose();
        _private?.Close();
        _pet?.Close();
        Taskbar.Restore();
        foreach (var window in _widgetWindows.Values) window.Close();
        _widgetWindows.Clear();
    }
}
