using Tidyshelf.App.Tray;
using Tidyshelf.App.Widgets;
using Tidyshelf.Core.Model;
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
    }

    private IEnumerable<Widget> CreateWidgets()
    {
        yield return new ClockWidget(Boxes.State, Boxes.Changed);
        yield return new NotesWidget(Boxes.State, Boxes.Changed);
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
        foreach (var window in _widgetWindows.Values) window.Close();
        _widgetWindows.Clear();
    }
}
