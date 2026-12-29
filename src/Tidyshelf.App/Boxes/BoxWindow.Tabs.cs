using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Model;
using Rect = Tidyshelf.Core.Model.Rect;

namespace Tidyshelf.App.Boxes;

internal partial class BoxWindow
{
    private void RenderTitle()
    {
        _title.Children.Clear();
        _title.Background = Brushes.Transparent;

        _tools.Clear();
        Tool(Icons.Menu, L.T("Box menu"), HorizontalAlignment.Left, ShowBoxMenu);
        Tool(_active.RolledUp ? Icons.Down : Icons.Up, _active.RolledUp ? L.T("Roll out") : L.T("Roll up"), HorizontalAlignment.Right, ToggleRoll);

        var headers = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(26, 0, 26, 0) };
        foreach (var box in _boxes) headers.Children.Add(Header(box));
        _title.Children.Add(headers);
    }

    private void Tool(string icon, string name, HorizontalAlignment side, Action click)
    {
        var tool = new Border
        {
            Child = Icons.Get(icon, 15, Ink), Width = 26, Height = 26, Background = Brushes.Transparent, CornerRadius = new CornerRadius(13),
            Cursor = Cursors.Hand, HorizontalAlignment = side, VerticalAlignment = VerticalAlignment.Center, ToolTip = name, Opacity = IsMouseOver ? 1 : 0,
        };
        System.Windows.Automation.AutomationProperties.SetName(tool, name);
        tool.MouseEnter += (_, _) => tool.Background = Lit;
        tool.MouseLeave += (_, _) => tool.Background = Brushes.Transparent;
        tool.MouseLeftButtonDown += (_, e) => e.Handled = true;
        tool.MouseLeftButtonUp += (_, e) => { e.Handled = true; click(); };
        _tools.Add(tool);
        _title.Children.Add(tool);
    }

    private FrameworkElement Header(Box box)
    {
        var text = Label(box.Title, _manager.Settings.Style.TitleSize);
        if (_manager.Settings.ShowNewCount && box.NewCount > 0) text.Text = L.F("{0}  (+{1})", box.Title, box.NewCount);
        var header = new Border
        {
            Padding = new Thickness(10, 3, 10, 4), CornerRadius = new CornerRadius(12),
            Background = _boxes.Count > 1 && box == _active ? new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)) : Brushes.Transparent,
        };
        text.VerticalAlignment = VerticalAlignment.Center;
        text.FontWeight = _boxes.Count == 1 || box == _active ? FontWeights.SemiBold : FontWeights.Normal;
        header.Child = WithShadow(text);
        header.VerticalAlignment = VerticalAlignment.Center;
        if (_boxes.Count == 1) return header;

        Point? down = null;
        header.MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            down = e.GetPosition(this);
            header.CaptureMouse();
        };
        header.MouseLeftButtonUp += (_, e) =>
        {
            header.ReleaseMouseCapture();
            if (down == null) return;
            down = null;
            var at = e.GetPosition(this);
            if (at.X < 0 || at.Y < 0 || at.X > ActualWidth || at.Y > ActualHeight) Split(box);
            else Activate(box);
        };
        header.MouseRightButtonUp += (_, e) => { e.Handled = true; Activate(box); ShowBoxMenu(); };
        header.MouseEnter += (_, _) =>
        {
            if (_manager.Settings.TabSwitch == TabSwitch.Hover && down == null && box != _active) Activate(box);
        };
        return header;
    }

    private void Activate(Box box)
    {
        _active = box;
        box.NewCount = 0;
        _manager.Changed();
        // Re-render after the current mouse event has finished with the old header.
        Dispatcher.BeginInvoke(Render);
    }

    private void OnTitleDown(object sender, MouseButtonEventArgs e)
    {
        if (_active.NewCount > 0) Activate(_active);
        if (e.LeftButton != MouseButtonState.Pressed) return;
        var start = Bounds;
        DragMove();
        if (Bounds == start) return;

        var cursor = System.Windows.Forms.Cursor.Position;
        var target = _manager.WindowAt(new Point(cursor.X / Shell.Scale, cursor.Y / Shell.Scale), this);
        if (target != null && _active != _manager.DesktopBox && target._active != _manager.DesktopBox) JoinGroup(target);
        else Commit(resized: false);
    }

    private void JoinGroup(BoxWindow target)
    {
        var group = target._boxes[0].TabGroup ?? Guid.NewGuid();
        foreach (var box in target._boxes.Concat(_boxes))
        {
            box.TabGroup = group;
            box.BoundsByResolution[BoxManager.ResolutionKey] = target.Bounds with { H = _manager.BoundsFor(target._active).H };
        }
        _manager.Changed();
        Dispatcher.BeginInvoke(_manager.ShowPage);
    }

    private void Split(Box box)
    {
        var cursor = System.Windows.Forms.Cursor.Position;
        var size = _manager.BoundsFor(box);
        box.TabGroup = null;
        box.BoundsByResolution[BoxManager.ResolutionKey] = new Rect(cursor.X / Shell.Scale - 40, cursor.Y / Shell.Scale - 10, size.W, size.H);
        var rest = _boxes.Where(b => b != box).ToList();
        if (rest.Count == 1) rest[0].TabGroup = null;
        _manager.Changed();
        Dispatcher.BeginInvoke(_manager.ShowPage);
    }

    private void AddTabEntries(ItemCollection items, Box box)
    {
        if (_boxes.Count > 1) AddEntry(items, L.T("Move tab to its own box"), () => Split(box));
    }

    public bool TitleContains(Point point) =>
        new System.Windows.Rect(Bounds.X, Bounds.Y, Bounds.W, TitleHeight + 2 * Edge).Contains(point);
}
