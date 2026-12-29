using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Tidyshelf.App.Boxes;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Geometry;
using Tidyshelf.Core.Model;
using Rect = Tidyshelf.Core.Model.Rect;

namespace Tidyshelf.App.Widgets;

public interface IWidget
{
    string Id { get; }
    UserControl View { get; }
    void Start();
    void Stop();
}

internal abstract class Widget(string id, string name) : IWidget
{
    public string Id => id;
    public string Name => name;
    public UserControl View { get; } = new() { Foreground = Brushes.White };
    public virtual Size DefaultSize => new(280, 200);
    public virtual void Start() { }
    public virtual void Stop() { }

    protected static DispatcherTimer Every(TimeSpan interval, Action tick)
    {
        var timer = new DispatcherTimer { Interval = interval };
        timer.Tick += (_, _) => tick();
        timer.Start();
        tick();
        return timer;
    }
}

/// <summary>A widget's window. It sits on the desktop the same way a box does.</summary>
internal sealed class WidgetWindow : Window
{
    public WidgetWindow(BoxManager manager, Widget widget)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowActivated = false;
        ShowInTaskbar = false;
        Title = "Tidyshelf " + widget.Id;

        var state = manager.State.Widgets[widget.Id];
        var screens = Shell.Screens();
        var key = Placement.ResolutionKey(screens);
        var size = widget.DefaultSize;
        var bounds = Placement.Clamp(state.BoundsByResolution.GetValueOrDefault(key)
            ?? state.BoundsByResolution.Values.FirstOrDefault()
            ?? Placement.FreeSpot(size.Width, size.Height, screens, Taken(manager, key, widget.Id)), screens);
        (Left, Top, Width, Height) = (bounds.X, bounds.Y, bounds.W, bounds.H);
        // Remembered at once, so the next widget does not land on this one.
        state.BoundsByResolution[key] = bounds;

        void Remember()
        {
            state.BoundsByResolution[key] = new Rect(Left, Top, Width, Height);
            manager.Changed();
        }

        var title = new TextBlock { Text = widget.Name, Foreground = Brushes.White, FontWeight = FontWeights.SemiBold, Background = Brushes.Transparent, Padding = new Thickness(0, 0, 0, 4) };
        title.MouseLeftButtonDown += (_, e) => { if (e.LeftButton == MouseButtonState.Pressed) { DragMove(); Remember(); } };
        var close = new TextBlock { Text = "✕", Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Right, Cursor = Cursors.Hand, Background = Brushes.Transparent };
        close.MouseLeftButtonUp += (_, _) => { state.Enabled = false; manager.Changed(); widget.Stop(); Close(); };
        var header = new Grid();
        header.Children.Add(title);
        header.Children.Add(close);

        var body = new DockPanel();
        DockPanel.SetDock(header, Dock.Top);
        body.Children.Add(header);
        body.Children.Add(widget.View);

        var grip = new Thumb { Width = 14, Height = 14, Opacity = 0, Cursor = Cursors.SizeNWSE, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
        grip.DragDelta += (_, e) => { Width = Math.Max(140, Width + e.HorizontalChange); Height = Math.Max(60, Height + e.VerticalChange); };
        grip.DragCompleted += (_, _) => Remember();

        var root = new Grid();
        // Widgets stay night glass whatever the boxes use: their text and controls are drawn for it.
        root.Children.Add(new Border
        {
            Child = body, Padding = new Thickness(14), CornerRadius = new CornerRadius(GlassBrushes.Radius),
            Background = GlassBrushes.Fill(Color.FromArgb(175, 16, 20, 58)), BorderBrush = GlassBrushes.Rim(Colors.White), BorderThickness = new Thickness(1.5),
        });
        root.Children.Add(grip);
        Content = root;

        DesktopHost.Attach(this);
        SourceInitialized += (_, _) => GlassBrushes.Blur(this, manager.Settings.Style.Glass, GlassBrushes.Radius);
        SizeChanged += (_, _) => GlassBrushes.Blur(this, manager.Settings.Style.Glass, GlassBrushes.Radius);
        Closed += (_, _) => widget.Stop();
    }

    private static List<Rect> Taken(BoxManager manager, string key, string self) =>
    [
        .. manager.State.Widgets.Where(w => w.Key != self && w.Value.Enabled)
            .Select(w => w.Value.BoundsByResolution.GetValueOrDefault(key)).OfType<Rect>(),
        .. manager.State.Layout.Pages.SelectMany(p => p.Boxes)
            .Select(b => b.BoundsByResolution.GetValueOrDefault(key)).OfType<Rect>(),
    ];
}
