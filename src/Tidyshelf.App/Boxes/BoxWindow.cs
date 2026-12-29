using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Geometry;
using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Model;
using Rect = Tidyshelf.Core.Model.Rect;

namespace Tidyshelf.App.Boxes;

/// <summary>One box, or one group of tabbed boxes, sitting on the desktop.</summary>
internal partial class BoxWindow : Window
{
    private const string ItemFormat = "TidyshelfItem";
    private const double CellWidth = BoxMetrics.CellWidth, CellHeight = BoxMetrics.CellHeight, TitleHeight = BoxMetrics.TitleHeight, Edge = BoxMetrics.Edge;

    private readonly BoxManager _manager;
    private readonly List<Box> _boxes;
    private readonly Border _chrome = new() { Padding = new Thickness(Edge) };
    private readonly LiquidPane _glass = new() { Margin = new Thickness(LiquidPane.Shadow) };
    private readonly Grid _title = new() { Height = TitleHeight };
    private readonly List<UIElement> _tools = [];
    private readonly WrapPanel _items = new() { ItemWidth = CellWidth, ItemHeight = CellHeight };
    private readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }; // It would take the keyboard at every click.
    private Box _active;
    private bool _whiteText = true;

    public BoxWindow(BoxManager manager, List<Box> boxes)
    {
        _manager = manager;
        _boxes = boxes;
        _active = boxes[0];

        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowActivated = false;
        ShowInTaskbar = false;
        Title = "Tidyshelf box";
        GlassWindow.Sharpen(this);
        MinWidth = 2 * CellWidth + 2 * Edge + 2 * LiquidPane.Shadow;

        _scroll.Content = _items;
        DockPanel.SetDock(_title, Dock.Top);
        var body = new DockPanel();
        body.Children.Add(_title);
        body.Children.Add(_scroll);
        _chrome.Child = body;
        var root = new Grid();
        _glass.Child = _chrome;
        root.Children.Add(_glass);
        ResizeFrame.Add(root, new Size(2 * CellWidth + 2 * Edge, TitleHeight + CellHeight + 2 * Edge), () => _active.RolledUp ? Bounds with { H = _manager.BoundsFor(_active).H } : Bounds,
            () => _active.RolledUp, Apply, () => Commit(resized: true));
        Content = root;

        Apply(manager.BoundsFor(boxes[0]));

        _title.MouseLeftButtonDown += OnTitleDown;
        // The title, or any empty part of the box. Items handle their own right-click first.
        _title.MouseRightButtonUp += (_, e) => { ShowBoxMenu(); e.Handled = true; };
        _chrome.MouseRightButtonUp += (_, e) => { ShowBoxMenu(); e.Handled = true; };
        MouseEnter += (_, _) => Fade(away: false);
        MouseLeave += (_, _) => Fade(away: true);

        (Focusable, FocusVisualStyle) = (true, null);
        KeyDown += OnKey;
        Deactivated += (_, _) => Select(null);

        AllowDrop = true;
        DragOver += OnDragOver;
        Drop += OnDrop;

        DesktopHost.Attach(this);
        Wallpapers.DesktopBackdrop.Changed += CheckInk;
        LiquidPane.LetShadowThrough(this);
        Closed += (_, _) => Wallpapers.DesktopBackdrop.Changed -= CheckInk;
        Render();
    }

    /// <summary>The glass itself, without the room for its shadow.</summary>
    public Rect Bounds => new(Left + LiquidPane.Shadow, Top + LiquidPane.Shadow, Width - 2 * LiquidPane.Shadow, Height - 2 * LiquidPane.Shadow);

    public bool ExcludedFromQuickAccess => _boxes.All(b => b.ExcludeFromQuickAccess);

    private BoxStyle Style_ => _manager.Settings.Style;

    private void Apply(Rect r)
    {
        Left = r.X - LiquidPane.Shadow;
        Top = r.Y - LiquidPane.Shadow;
        Width = r.W + 2 * LiquidPane.Shadow;
        Height = (_active.RolledUp ? TitleHeight + 2 * Edge : r.H) + 2 * LiquidPane.Shadow;
    }

    public Rect SizeToItems(Rect r)
    {
        var chromeW = BoxMetrics.Width(0);
        var chromeH = BoxMetrics.Height(0);
        var inner = Placement.SizeToCells(new Rect(r.X, r.Y, r.W - chromeW, r.H - chromeH), CellWidth, CellHeight);
        return inner with { W = inner.W + chromeW, H = inner.H + chromeH };
    }

    private void Commit(bool resized)
    {
        var bounds = Bounds;
        var key = BoxManager.ResolutionKey;
        // While rolled up the window is short; keep the height it will roll out to.
        if (_active.RolledUp) bounds = bounds with { H = _manager.BoundsFor(_active).H };
        bounds = _manager.Arrange(this, bounds, resized);
        foreach (var box in _boxes) box.BoundsByResolution[key] = bounds;
        Apply(bounds);
        CheckInk();
        _manager.Changed();
    }

    public void Render()
    {
        var style = Style_;
        _glass.Glass = LiquidPane.Look(style);
        _whiteText = LiquidPane.WantsWhiteText(Bounds, _glass.Glass);
        // Nearly invisible, but enough for the mouse to notice the space between icons.
        _chrome.Background = new SolidColorBrush(Color.FromArgb(1, 255, 255, 255));
        Fade(away: !IsMouseOver);
        RenderTitle();
        RenderItems();
        _scroll.Visibility = _active.RolledUp ? System.Windows.Visibility.Collapsed : System.Windows.Visibility.Visible;
    }

    private void Fade(bool away)
    {
        var style = Style_;
        _glass.Opacity = away && style.FadeWhenAway ? Math.Max(0.05, style.AwayOpacity) : 1;
        var mode = _boxes.Count > 1 ? style.TabTitles : style.Titles;
        var shown = mode == TitleMode.Always || (mode == TitleMode.Hover && !away);
        // A hidden title bar still takes the mouse, so the box can always be moved.
        _title.Opacity = shown || _active.RolledUp ? 1 : 0.01;
        // The buttons keep out of the way until the pointer is on the box.
        foreach (var tool in _tools) tool.Opacity = away ? 0 : 1;
    }

    /// <summary>Text turns white or dark to suit the part of the wallpaper the box is on.</summary>
    private void CheckInk()
    {
        if (LiquidPane.WantsWhiteText(Bounds, _glass.Glass) != _whiteText) Render();
    }

    private static readonly Brush DarkInk = new SolidColorBrush(Color.FromRgb(16, 22, 61));

    private Brush Ink => _whiteText ? Brushes.White : DarkInk;

    private TextBlock Label(string text, double size) => new()
    {
        Text = text,
        Foreground = Ink,
        FontSize = size,
        FontFamily = new FontFamily(Style_.TitleFont),
        TextTrimming = TextTrimming.CharacterEllipsis,
    };

    /// <summary>
    /// A shadow on a layer of its own. An effect on the text itself would turn the letters into a
    /// picture and blur them. Call it once the text is fully set up.
    /// </summary>
    private FrameworkElement WithShadow(TextBlock text)
    {
        if (!Style_.LabelShadows || !_whiteText) return text;
        var shadow = new TextBlock
        {
            Text = text.Text, FontSize = text.FontSize, FontFamily = text.FontFamily, FontWeight = text.FontWeight, Foreground = Brushes.Black,
            TextWrapping = text.TextWrapping, TextAlignment = text.TextAlignment, TextTrimming = text.TextTrimming, MaxHeight = text.MaxHeight,
            HorizontalAlignment = text.HorizontalAlignment, VerticalAlignment = text.VerticalAlignment, Margin = text.Margin,
            Effect = new BlurEffect { Radius = 3 }, RenderTransform = new TranslateTransform(0, 1), Opacity = 0.9, IsHitTestVisible = false,
        };
        return new Grid { Children = { shadow, text } };
    }

    private void RenderItems()
    {
        _items.Children.Clear();
        _cells.Clear();
        _scroll.Content = _items;
        if (_active.PortalPath != null) { RenderPortal(); return; }
        if (_active.Items.Count == 0) { _scroll.Content = EmptyHint(); return; }
        foreach (var item in _active.Items) _items.Children.Add(Tile(item));
    }

    private FrameworkElement EmptyHint()
    {
        var line = Label(L.T("Drag files here"), 14);
        line.HorizontalAlignment = HorizontalAlignment.Center;
        var promise = Label(L.T("Your files stay where they are."), 12);
        (promise.HorizontalAlignment, promise.Opacity, promise.Margin) = (HorizontalAlignment.Center, 0.8, new Thickness(0, 4, 0, 0));
        return new StackPanel { Children = { WithShadow(line), WithShadow(promise) }, Margin = new Thickness(0, 26, 0, 0) };
    }

    /// <summary>One icon with its name, which lights up under the pointer.</summary>
    private Border Cell(ItemRef item, bool missing, object tip)
    {
        var plain = Style_.Icons == IconStyle.Original;
        var image = new Image { Width = plain ? 48 : 32, Height = plain ? 48 : 32, Stretch = Stretch.Uniform };
        ShellIcons.Show(image, item, missing);
        var picture = new Grid { Width = 48, Height = 48, Children = { Decorate(image) } };
        if (Style_.ShortcutArrows && item.Kind is ItemKind.Shortcut or ItemKind.Link)
            picture.Children.Add(new Border
            {
                Width = 15, Height = 15, CornerRadius = new CornerRadius(4), Background = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom,
                Child = Icons.Get(Icons.Shortcut, 11, new SolidColorBrush(Color.FromRgb(36, 78, 190)), 3),
            });

        var name = Label(Shell.NameOf(item.Path), 12);
        (name.TextWrapping, name.TextAlignment, name.MaxHeight, name.Margin) = (TextWrapping.Wrap, TextAlignment.Center, 33, new Thickness(0, 4, 0, 0));
        name.FontFamily = SystemFonts.IconFontFamily;
        var cell = new Border
        {
            Child = new StackPanel { Children = { picture, WithShadow(name) } }, Padding = new Thickness(3, 6, 3, 2), Margin = new Thickness(1),
            CornerRadius = new CornerRadius(12), Background = Brushes.Transparent, BorderThickness = new Thickness(1), BorderBrush = Brushes.Transparent,
            Opacity = missing ? 0.45 : 1, ToolTip = tip,
        };
        _cells.Add((item, cell));
        cell.MouseEnter += (_, _) =>
        {
            // Where one click opens, there is no click left for choosing. Pointing does it, as in File Explorer.
            if (SingleClick && IsActive) Select(item);
            (cell.Background, cell.BorderBrush) = (Lit, LitRim);
        };
        cell.MouseLeave += (_, _) => Mark(item, cell);
        cell.PreviewMouseDown += (_, _) => { Select(item); Focus(); };
        Mark(item, cell);
        return cell;
    }

    private readonly List<(ItemRef Item, Border Cell)> _cells = [];
    private string? _selected;

    /// <summary>The path of the marked item.</summary>
    public string? Selected => _selected;

    private void Mark(ItemRef item, Border cell) =>
        (cell.Background, cell.BorderBrush) = _selected != null && item.Matches(_selected) ? (Chosen, LitRim) : (Brushes.Transparent, Brushes.Transparent);

    /// <summary>Marks the item that the keyboard works on: Space previews it, Enter opens it, arrows go to the next.</summary>
    private void Select(ItemRef? item)
    {
        _selected = item?.Path;
        foreach (var (each, cell) in _cells) Mark(each, cell);
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        // Buttons and boxes to type in have their own use for these keys.
        if (e.OriginalSource != this || _cells.Count == 0) return;
        var at = _cells.FindIndex(c => _selected != null && c.Item.Matches(_selected));
        var across = Math.Max(1, (int)(_items.ActualWidth / CellWidth));
        var by = e.Key switch { Key.Left => -1, Key.Right => 1, Key.Up => -across, Key.Down => across, _ => 0 };
        if (by != 0)
        {
            var to = at < 0 ? 0 : at + by;
            if (to >= 0 && to < _cells.Count) { Select(_cells[to].Item); _cells[to].Cell.BringIntoView(); }
        }
        else if (e.Key == Key.Escape) Select(null);
        else if (at >= 0 && e.Key == Key.Space) PreviewItem(_cells[at].Item);
        else if (at >= 0 && e.Key == Key.Enter) (_active.PortalPath != null ? () => OpenInPortal(_cells[at].Item) : (Action)(() => Open(_cells[at].Item)))();
        else return;
        e.Handled = true;
    }

    private void PreviewItem(ItemRef item)
    {
        var items = _cells.Select(c => c.Item).ToList();
        Previews.PreviewWindow.Open(items, Math.Max(0, items.IndexOf(item)), last =>
        {
            if (!IsLoaded) return;
            Select(last);
            Activate();
            Focus();
        });
    }

    private static readonly Brush Chosen = new SolidColorBrush(Color.FromArgb(0x5A, 120, 165, 255));
    private static readonly Brush Lit = new SolidColorBrush(Color.FromArgb(0x38, 160, 190, 255));
    private static readonly Brush LitRim = new SolidColorBrush(Color.FromArgb(0x70, 255, 255, 255));

    private FrameworkElement Tile(ItemRef item)
    {
        var missing = _manager.Missing.Contains(item.Path);
        var tile = Cell(item, missing, missing ? L.F("Missing: {0}", item.Path) : item.Path == ItemRef.RecycleBin ? Shell.NameOf(item.Path) : item.Path);

        Point? down = null;
        tile.MouseLeftButtonDown += (_, e) =>
        {
            down = e.GetPosition(this);
            if (e.ClickCount == 2 && !SingleClick) Open(item);
        };
        tile.MouseLeftButtonUp += (_, _) =>
        {
            if (down != null && SingleClick) Open(item);
            down = null;
        };
        tile.MouseMove += (_, e) =>
        {
            if (down is not { } start || e.LeftButton != MouseButtonState.Pressed) return;
            var moved = e.GetPosition(this) - start;
            if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            down = null;
            // A private format, so dragging outside a box can never move or copy the file.
            DragDrop.DoDragDrop(tile, new DataObject(ItemFormat, item.Path), DragDropEffects.Link);
        };
        tile.MouseRightButtonUp += (_, e) => { e.Handled = true; ShowItemMenu(tile, item); };
        return tile;
    }

    private bool SingleClick => _manager.Settings.ClickMode == ClickMode.Single
                                || (_manager.Settings.ClickMode == ClickMode.FollowSystem && Shell.SystemUsesSingleClick);

    private void Open(ItemRef item)
    {
        if (_manager.Missing.Contains(item.Path)) { Ui.Error(L.F("Missing: {0}", item.Path)); return; }
        Ui.Safe(() => Shell.Open(item.Path));
    }

    private void ShowItemMenu(FrameworkElement tile, ItemRef item)
    {
        void Remove()
        {
            _manager.State.Layout.Remove(item);
            _manager.Changed();
            _manager.ItemsChanged();
        }

        if (_manager.Settings.MenuStyle == MenuStyle.Classic && item.Path != ItemRef.RecycleBin && !_manager.Missing.Contains(item.Path))
        {
            Ui.Safe(() => ShellMenu.Show(this, item.Path, L.T("Remove from box"), Remove));
            return;
        }
        var menu = new ContextMenu { PlacementTarget = tile };
        AddEntry(menu.Items, L.T("Open"), () => Open(item));
        AddEntry(menu.Items, L.T("Quick preview"), () => PreviewItem(item));
        if (item.Path != ItemRef.RecycleBin) AddEntry(menu.Items, L.T("Open file location"), () => System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{item.Path}\""));
        AddEntry(menu.Items, L.T("Remove from box"), Remove);
        menu.IsOpen = true;
    }

    private static MenuItem AddEntry(ItemCollection items, string text, Action click, bool? check = null)
    {
        var entry = new MenuItem { Header = text, IsChecked = check == true };
        entry.Click += (_, _) => Ui.Safe(click);
        items.Add(entry);
        return entry;
    }

    private void ShowBoxMenu()
    {
        var box = _active;
        var menu = new ContextMenu();
        if (box != _manager.DesktopBox)
        {
            AddEntry(menu.Items, L.T("Rename"), () =>
            {
                if (Ui.Prompt(L.T("Box name"), box.Title) is { Length: > 0 } name) { box.Title = name; _manager.Changed(); Render(); }
            });
            AddEntry(menu.Items, box.RolledUp ? L.T("Roll out") : L.T("Roll up"), () => ToggleRoll());
            AddEntry(menu.Items, L.T("Exclude from quick hide"), () => { box.ExcludeFromQuickHide ^= true; _manager.Changed(); }, box.ExcludeFromQuickHide);
            AddEntry(menu.Items, L.T("Exclude from quick access"), () => { box.ExcludeFromQuickAccess ^= true; _manager.Changed(); }, box.ExcludeFromQuickAccess);
            AddTabEntries(menu.Items, box);
            AddEntry(menu.Items, L.T("Delete box (files stay where they are)"), () =>
            {
                if (Ui.Confirm(L.F("Delete the box \"{0}\"? The files in it are not touched.", box.Title))) _manager.Delete(box);
            });
            menu.Items.Add(new Separator());
        }
        AddEntry(menu.Items, L.T("New box"), () => _manager.CreateAtDefaultPlace());
        AddEntry(menu.Items, L.T("New folder portal"), _manager.CreatePortal);
        AddEntry(menu.Items, L.T("Roll up all"), () => _manager.SetAllRolledUp(true));
        AddEntry(menu.Items, L.T("Roll out all"), () => _manager.SetAllRolledUp(false));
        menu.IsOpen = true;
    }

    private void ToggleRoll()
    {
        var full = _manager.BoundsFor(_active) with { X = Bounds.X, Y = Bounds.Y, W = Bounds.W };
        _active.RolledUp ^= true;
        foreach (var box in _boxes) box.RolledUp = _active.RolledUp;
        Apply(full);
        _manager.Changed();
        Render();
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        if (_active.PortalPath != null) { OnPortalDrag(e); return; }
        var accepts = e.Data.GetDataPresent(ItemFormat) || e.Data.GetDataPresent(DataFormats.FileDrop);
        // Never answer "Move": the source would then delete the original file.
        e.Effects = !accepts || _active == _manager.DesktopBox ? DragDropEffects.None
            : e.AllowedEffects.HasFlag(DragDropEffects.Link) ? DragDropEffects.Link : DragDropEffects.Copy;
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        if (_active.PortalPath != null) { OnPortalDrop(e); return; }
        OnDragOver(sender, e);
        if (e.Effects == DragDropEffects.None) return;
        var paths = e.Data.GetData(ItemFormat) is string one ? [one] : e.Data.GetData(DataFormats.FileDrop) as string[] ?? [];
        foreach (var path in paths) _manager.State.Layout.Place(_active.Id, Core.Desktop.DesktopScanner.Describe(path));
        _manager.Changed();
        _manager.ItemsChanged();
    }
}
