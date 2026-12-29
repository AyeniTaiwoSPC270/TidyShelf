using System.Windows;
using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private bool _taskbarWarned;

    private UIElement TaskbarTab()
    {
        var panel = Ui.Stack(Ui.Heading(L.T("Taskbar style (risky, off by default)")));
        if (!TaskbarSupport.IsSupported(Environment.OSVersion.Version.Build, out var reason))
            panel.Children.Add(Ui.Text(L.T(reason)));
        else
        {
            panel.Children.Add(Ui.Text(L.T("This uses a method Windows does not support. It can break after updates and may make antivirus software complain.")));
            panel.Children.Add(Ui.Choice(L.T("Style"),
                [(L.T("Leave as it is"), TaskbarStyle.Unchanged), (L.T("Transparent"), TaskbarStyle.Transparent), (L.T("Blur"), TaskbarStyle.Blur), (L.T("Colour"), TaskbarStyle.Colour)],
                Options.Taskbar, v =>
                {
                    if (v != TaskbarStyle.Unchanged && !_taskbarWarned && !(_taskbarWarned = Ui.Confirm(L.T("Change the taskbar anyway? It is put back when you quit.")))) { Reload(); return; }
                    Options.Taskbar = v;
                    _host.ApplyTaskbar();
                    _host.Boxes.Changed();
                }));
            panel.Children.Add(Ui.Field(L.T("Taskbar colour (#RRGGBB)"), Options.TaskbarColor, v => { Options.TaskbarColor = v; _host.ApplyTaskbar(); _host.Boxes.Changed(); }));
        }
        panel.Children.Add(Ui.Heading(L.T("Start launcher")));
        panel.Children.Add(Ui.Text(L.T("Tidyshelf's own launcher. It does not change the Windows Start menu.")));
        panel.Children.Add(Ui.Button(L.T("Open launcher"), _host.ShowStart));
        panel.Children.Add(Ui.Choice(L.T("Style"), [(L.T("List"), StartStyle.List), (L.T("Grid"), StartStyle.Grid), (L.T("Compact"), StartStyle.Compact)],
            Options.StartStyle, v => { Options.StartStyle = v; _host.Boxes.Changed(); }));
        panel.Children.Add(Ui.Field(L.T("Shortcut (such as Ctrl+Alt+S)"), Options.StartMenuKey, v => { Options.StartMenuKey = v.Trim(); _host.Boxes.Changed(); _host.RegisterHotkeys(); }));
        return panel;
    }
}
