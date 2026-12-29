using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Tidyshelf.Core.Widgets;

namespace Tidyshelf.App.Widgets;

internal sealed class PomodoroWidget(PomodoroTimer timer) : Widget("pomodoro", L.T("Pomodoro"))
{
    private const double Side = 132, Line = 9;
    private DispatcherTimer? _refresh;

    public override Size DefaultSize => new(270, 168);

    public override void Start()
    {
        var phase = new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, Opacity = 0.85, FontSize = 13 };
        var left = new TextBlock { FontSize = 30, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center };
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { left, phase } };
        var track = new System.Windows.Shapes.Ellipse { Opacity = 0.2, StrokeThickness = Line };
        track.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Ink");
        var arc = new System.Windows.Shapes.Path { StrokeThickness = Line, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
        var ring = new Grid { Width = Side, Height = Side, Children = { track, arc, words } };

        var toggle = Ui.IconButton(Icons.Play, L.T("Start"), () => { if (timer.Running) timer.Pause(); else timer.Start(); }, 48, 20);
        var reset = Ui.IconButton(Icons.Reset, L.T("Reset"), timer.Reset, 40, 17);
        (toggle.Margin, reset.Margin) = (new Thickness(0, 0, 0, 12), new Thickness(0));
        reset.HorizontalAlignment = HorizontalAlignment.Center;
        var buttons = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Children = { toggle, reset } };
        var row = new DockPanel { Children = { ring, buttons } };
        View.Content = row;

        bool? shownRunning = null;
        _refresh = Every(TimeSpan.FromMilliseconds(250), () =>
        {
            var focus = timer.Phase == PomodoroPhase.Focus;
            phase.Text = focus ? L.T("Focus") : L.T("Break");
            left.Text = timer.Remaining.ToString(@"mm\:ss");
            arc.Stroke = new SolidColorBrush(focus ? Color.FromRgb(255, 138, 107) : Color.FromRgb(90, 214, 160));
            arc.Data = Arc(timer.Remaining / TimeSpan.FromMinutes(focus ? 25 : 5));
            if (shownRunning == timer.Running) return;
            shownRunning = timer.Running;
            var name = timer.Running ? L.T("Pause") : L.T("Start");
            (toggle.Content, toggle.ToolTip) = (Icons.Get(timer.Running ? Icons.Pause : Icons.Play, 20), name);
            System.Windows.Automation.AutomationProperties.SetName(toggle, name);
        });
    }

    /// <summary>The part of the ring that is left, clockwise from the top.</summary>
    private static Geometry Arc(double part)
    {
        // A full circle would start and end at the same point and draw nothing.
        part = Math.Clamp(part, 0.001, 0.999);
        const double radius = (Side - Line) / 2;
        var angle = part * 2 * Math.PI;
        var figure = new PathFigure { StartPoint = new Point(Side / 2, Line / 2) };
        figure.Segments.Add(new ArcSegment(new Point(Side / 2 + radius * Math.Sin(angle), Side / 2 - radius * Math.Cos(angle)), new Size(radius, radius), 0, part > 0.5, SweepDirection.Clockwise, true));
        return new PathGeometry([figure]);
    }

    public override void Stop() => _refresh?.Stop();
}
