using System.Windows.Controls;
using System.Windows.Media;
using System.Windows;
using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private bool _taskbarWarned;

    private UIElement TaskbarTab()
    {
        var taskbar = new List<UIElement>();
        if (!TaskbarSupport.IsSupported(Environment.OSVersion.Version.Build, out var reason))
            taskbar.Add(Ui.Text(L.T(reason)));
        else
        {
            taskbar.Add(Ui.Text(L.T("This uses a method Windows does not support. It can break after updates and may make antivirus software complain.")));
            taskbar.Add(Ui.Choice(L.T("Style"),
                [(L.T("Leave as it is"), TaskbarStyle.Unchanged), (L.T("Transparent"), TaskbarStyle.Transparent), (L.T("Blur"), TaskbarStyle.Blur), (L.T("Colour"), TaskbarStyle.Colour)],
                Options.Taskbar, v =>
                {
                    if (v != TaskbarStyle.Unchanged && !_taskbarWarned && !(_taskbarWarned = Ui.Confirm(L.T("Change the taskbar anyway? It is put back when you quit.")))) { Reload(); return; }
                    Options.Taskbar = v;
                    _host.ApplyTaskbar();
                    _host.Boxes.Changed();
                }));
            taskbar.Add(Ui.Field(L.T("Taskbar colour (#RRGGBB)"), Options.TaskbarColor, v => { Options.TaskbarColor = v; _host.ApplyTaskbar(); _host.Boxes.Changed(); }));
        }
        (string, StartStyle, UIElement) Option(string name, StartStyle style) => (name, style, BoxPreview.Scene(LauncherSketch(style), 200, 150, "Night Peaks"));
        return Ui.Stack(
            Ui.Section(L.T("Start launcher"),
                Ui.Hint(L.T("Tidyshelf's own launcher. It does not change the Windows Start menu.")),
                Ui.Pictures([Option(L.T("List"), StartStyle.List), Option(L.T("Grid"), StartStyle.Grid), Option(L.T("Compact"), StartStyle.Compact)],
                    Options.StartStyle, v => { Options.StartStyle = v; _host.Boxes.Changed(); }),
                Ui.Field(L.T("Shortcut (such as Ctrl+Alt+S)"), Options.StartMenuKey, v => { Options.StartMenuKey = v.Trim(); _host.Boxes.Changed(); _host.RegisterHotkeys(); }),
                Ui.Primary(L.T("Open launcher"), _host.ShowStart)),
            Ui.Section(L.T("Taskbar style (risky, off by default)"), [.. taskbar]));
    }

    private static Border LauncherSketch(StartStyle style)
    {
        var light = new SolidColorBrush(Color.FromArgb(0x90, 255, 255, 255));
        string[] colours = ["#3D7BFF", "#22A873", "#F08A4B", "#9B5CF0", "#18A6C4", "#E0567A"];
        var apps = style == StartStyle.Grid ? (Panel)new WrapPanel() : new StackPanel();
        for (var i = 0; i < (style == StartStyle.Grid ? 12 : 5); i++)
        {
            var dot = new Border { Width = 14, Height = 14, CornerRadius = new CornerRadius(4), Background = new SolidColorBrush(BoxPreview.Parse(colours[i % 6], "#FFFFFF")), Margin = new Thickness(4) };
            apps.Children.Add(style == StartStyle.Grid ? dot : new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children = { dot, new Border { Width = 34 + i * 13 % 30, Height = 5, CornerRadius = new CornerRadius(2.5), Background = light } },
            });
        }
        return new Border
        {
            Width = style == StartStyle.Compact ? 88 : 114, Height = 130, CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 9, 6, 6),
            Background = GlassBrushes.Fill(Color.FromArgb(150, 16, 20, 58)), BorderBrush = GlassBrushes.Rim(Colors.White), BorderThickness = new Thickness(1),
            HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(10, 0, 0, 0),
            Child = Ui.Stack(new Border { Height = 9, CornerRadius = new CornerRadius(4.5), Background = light, Margin = new Thickness(2, 0, 6, 6), Opacity = 0.5 }, apps),
        };
    }
}
