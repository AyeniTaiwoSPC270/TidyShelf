using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Tidyshelf.App.Interop;
using Tidyshelf.App.SettingsUi;
using Tidyshelf.Core.Desktop;
using Tidyshelf.Core.Looks;
using Visibility = System.Windows.Visibility;
using Forms = System.Windows.Forms;

namespace Tidyshelf.App.Makeover;

/// <summary>The glass dock at the bottom of the main screen: Start, apps, and the clock.</summary>
internal sealed class DockWindow : Window
{
    private const double Tile = 52, Bar = 66, Gap = 8, Room = LiquidPane.Shadow;

    private readonly AppHost _host;
    private readonly bool _replaces;
    private readonly OpenWindows _open = new();
    private readonly StackPanel _apps = new() { Orientation = Orientation.Horizontal };
    private readonly Dictionary<string, DockIcon> _icons = new(StringComparer.OrdinalIgnoreCase);
    private readonly Rectangle _divider = Divider();
    private readonly TextBlock _time = new() { FontSize = 14, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Right };
    private readonly TextBlock _date = new() { FontSize = 11.5, Opacity = 0.85, HorizontalAlignment = HorizontalAlignment.Right };
    private readonly TextBlock _battery = new() { FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
    private readonly TextBlock _mode = new() { FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(7, 0, 0, 0), MaxWidth = 90, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly Button _modes;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private IntPtr _handle;
    private DateTime _barUntil;
    private bool _dragging;

    /// <param name="replaces">False only for a look at the dock that leaves the Windows taskbar alone.</param>
    public DockWindow(AppHost host, bool replaces)
    {
        (_host, _replaces) = (host, replaces);
        (Title, WindowStyle, ResizeMode, AllowsTransparency, Background) = ("Tidyshelf dock", WindowStyle.None, ResizeMode.NoResize, true, Brushes.Transparent);
        (Topmost, ShowInTaskbar, ShowActivated, SizeToContent) = (true, false, false, SizeToContent.WidthAndHeight);
        (FontFamily, FontSize) = (new FontFamily("Segoe UI Variable Text, Segoe UI"), 14);
        GlassWindow.Sharpen(this);

        var start = Slot(StartMark(30), L.T("Start"), host.ToggleStart, Tile);
        start.MouseRightButtonUp += (_, e) => { e.Handled = true; StartMenuOptions(start); };
        var hidden = Slot(Icons.Get(Icons.Up, 16), L.T("Show the Windows taskbar and its hidden icons"), PeekAtWindowsBar, 34);
        var status = Slot(new StackPanel { Orientation = Orientation.Horizontal, Children = { Icons.Get(Icons.Wifi, 18), new Border { Width = 8 }, Icons.Get(Icons.Sound, 18), _battery } },
            L.T("Wi-Fi, sound and battery"), () => KeyWatch.Send('A'), double.NaN);
        // Windows 10 keeps notifications in the same panel as the quick settings.
        var clock = Slot(Ui.Stack(_time, _date), L.T("Calendar and notifications"), () => KeyWatch.Send(Environment.OSVersion.Version.Build >= 22000 ? 'N' : 'A'), double.NaN);

        _modes = Slot(new StackPanel { Orientation = Orientation.Horizontal, Children = { Icons.Get(Icons.Layers, 18), _mode } }, L.T("Modes"), ChooseMode, double.NaN);

        var row = new StackPanel { Orientation = Orientation.Horizontal, Children = { start, _divider, _apps, Divider(), _modes, hidden, status, clock } };
        Content = new LiquidPane(ownInk: true)
        {
            Child = new Border { Child = row, Padding = new Thickness(8, 6, 8, 6), Background = new SolidColorBrush(Color.FromArgb(1, 255, 255, 255)) },
            Glass = new GlassLook(24, 16, Room, 0x10143A, 0.08), Margin = new Thickness(Room), Height = Bar,
        };
        LiquidPane.LetShadowThrough(this);

        SourceInitialized += (_, _) => Begin();
        SizeChanged += (_, _) => Place();
        InstalledApps.Changed += AppsRead;
        Closed += (_, _) =>
        {
            _timer.Stop();
            InstalledApps.Changed -= AppsRead;
            ClosePreview();
            if (_replaces) WindowsBar.Release(_handle);
        };
        _timer.Tick += (_, _) => Tick();
    }

    private void Begin()
    {
        _handle = new WindowInteropHelper(this).Handle;
        // Clicking the dock must not take the keyboard away from the app in front.
        var style = Native.GetWindowLongPtr(_handle, Native.GwlExStyle).ToInt64();
        Native.SetWindowLongPtr(_handle, Native.GwlExStyle, new IntPtr(style | Native.WsExToolWindow | 0x8000000));
        HwndSource.FromHwnd(_handle)!.AddHook((IntPtr window, int message, IntPtr w, IntPtr l, ref bool handled) =>
        {
            if (message != 0x21 /* activate by mouse? */) return IntPtr.Zero;
            handled = true;
            return new IntPtr(3); // No, but do handle the click.
        });
        MakeRoom();
        InstalledApps.Refresh();
        AppsRead();
        _timer.Start();
        Tick();
    }

    /// <summary>Also needed again when the screen changes or Explorer restarts.</summary>
    public void MakeRoom()
    {
        if (_replaces)
        {
            WindowsBar.Release(_handle);
            WindowsBar.Hide();
            WindowsBar.Reserve(_handle, Forms.Screen.PrimaryScreen!.Bounds, (int)((Bar + 2 * Gap) * Shell.Scale));
        }
        Place();
    }

    /// <summary>The top of the dock, which is where Start stands on.</summary>
    public double Edge => Top + Room;

    private void Place()
    {
        var screen = Forms.Screen.PrimaryScreen!.Bounds;
        var scale = Shell.Scale;
        Left = screen.X / scale + (screen.Width / scale - ActualWidth) / 2;
        Top = screen.Bottom / scale - Gap - Bar - Room;
    }

    private void AppsRead()
    {
        if (InstalledApps.FillPins(_host.Boxes.Settings)) _host.Boxes.Changed();
        Update();
    }

    private void Tick()
    {
        var now = DateTime.Now;
        (_time.Text, _date.Text) = (now.ToShortTimeString(), now.ToString("ddd d MMM"));
        var power = Forms.SystemInformation.PowerStatus;
        _battery.Text = power.BatteryChargeStatus.HasFlag(Forms.BatteryChargeStatus.NoSystemBattery) || power.BatteryLifePercent > 1 ? "" : $"{power.BatteryLifePercent:P0}";
        _battery.Visibility = _battery.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

        var front = Native.GetForegroundWindow();
        if (_barUntil != default)
        {
            // The Windows bar stays for as long as it is being used.
            if (now < _barUntil || Native.ClassOf(front) is "Shell_TrayWnd" or "NotifyIconOverflowWindow" or "TopLevelWindowForOverflowXamlIsland") return;
            _barUntil = default;
        }
        var full = FullScreen(front);
        _host.WatchKeys(!full);
        Visibility = full ? Visibility.Hidden : Visibility.Visible;
        if (full) ClosePreview();
        if (_replaces) WindowsBar.KeepHidden();
        if (!full) Update();
    }

    /// <summary>A game or video over the whole screen. A maximised window stops above the dock, so it does not count.</summary>
    private static bool FullScreen(IntPtr front)
    {
        var screen = Forms.Screen.PrimaryScreen!;
        if (front == IntPtr.Zero || (Native.IsZoomed(front) && screen.WorkingArea.Bottom == screen.Bounds.Bottom)) return false;
        if (Native.ClassOf(front) is "Progman" or "WorkerW" or "Windows.UI.Core.CoreWindow" or "XamlExplorerHostIslandWindow" or "MultitaskingViewFrame" or "ForegroundStaging") return false;
        return Native.GetWindowRect(front, out var r) && r.Left <= screen.Bounds.Left && r.Top <= screen.Bounds.Top && r.Right >= screen.Bounds.Right && r.Bottom >= screen.Bounds.Bottom;
    }

    private void Update()
    {
        if (_dragging) return;
        var items = DockModel.Build(_host.Boxes.Settings.DockPins, InstalledApps.All, _open.List());
        var front = Front;
        if (_preview is { } shown && !items.Any(i => i.Windows.Select(w => w.Handle).SequenceEqual(shown.Windows))) ClosePreview();
        _divider.Visibility = items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var gone in _icons.Keys.Where(id => items.All(i => !i.App.Id.Equals(id, StringComparison.OrdinalIgnoreCase))).ToList())
        {
            _apps.Children.Remove(_icons[gone]);
            _icons.Remove(gone);
        }
        var state = _host.Boxes.State;
        _mode.Text = state.Modes.Find(m => m.Id == state.CurrentMode)?.Name ?? "";
        _modes.Visibility = _mode.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        // With many apps open the places get narrower, so that the dock still fits the screen.
        var width = Math.Clamp((SystemParameters.PrimaryScreenWidth - (_mode.Text.Length > 0 ? 560 : 420)) / Math.Max(1, items.Count), 30, Tile);
        for (var i = 0; i < items.Count; i++)
        {
            if (!_icons.TryGetValue(items[i].App.Id, out var icon)) _icons[items[i].App.Id] = icon = new DockIcon(this, items[i].App);
            icon.Show(items[i], front, width);
            var at = _apps.Children.IndexOf(icon);
            if (at == i) continue;
            if (at >= 0) _apps.Children.RemoveAt(at);
            _apps.Children.Insert(i, icon);
        }
    }

    private long _front;

    /// <summary>The window in front, not counting the dock itself; for a dialog, the window it belongs to.</summary>
    private long Front
    {
        get
        {
            var now = Native.GetAncestor(Native.GetForegroundWindow(), 3);
            if (now != _handle) _front = now;
            return Native.IsIconic(new IntPtr(_front)) ? 0 : _front;
        }
    }

    public void PeekAtWindowsBar()
    {
        if (!_replaces) return;
        _barUntil = DateTime.Now.AddSeconds(8);
        Visibility = Visibility.Hidden;
        WindowsBar.Show();
        // Win+B puts the keyboard on the hidden icons, which slides the bar in and keeps it there.
        KeyWatch.Send('B');
    }

    private void ChooseMode()
    {
        var menu = Menu(_modes);
        foreach (var mode in _host.Boxes.State.Modes)
        {
            var entry = Entry(mode.Name, () => _host.SwitchMode(mode.Id));
            entry.IsChecked = mode.Id == _host.Boxes.State.CurrentMode;
            menu.Items.Add(entry);
        }
        menu.Items.Add(new Separator());
        menu.Items.Add(Entry(L.T("Change modes"), () => _host.ShowSettings(Icons.Spark, 1)));
        menu.IsOpen = true;
    }

    private void StartMenuOptions(FrameworkElement at)
    {
        var menu = Menu(at);
        void Add(string text, Action run) => menu.Items.Add(Entry(text, run));
        Add(L.T("Tidyshelf settings"), () => _host.ShowSettings(Icons.Dock));
        Add(L.T("Windows settings"), () => Shell.Open("ms-settings:"));
        Add(L.T("Task Manager"), () => Shell.Open("taskmgr.exe"));
        Add(L.T("Show the Windows taskbar for a moment"), PeekAtWindowsBar);
        menu.Items.Add(new Separator());
        Add(L.T("Go back to the Windows taskbar and Start"), () => _host.SetMakeover(false));
        menu.IsOpen = true;
    }

    /// <summary>The dock comes to the front for its menu, because only then does a click elsewhere close it.</summary>
    private ContextMenu Menu(FrameworkElement at)
    {
        Native.BringToFront(_handle);
        return new ContextMenu { PlacementTarget = at, Placement = System.Windows.Controls.Primitives.PlacementMode.Top };
    }

    private static MenuItem Entry(string text, Action run)
    {
        // A single underscore would mark a shortcut letter.
        var entry = new MenuItem { Header = text.Replace("_", "__") };
        entry.Click += (_, _) => Ui.Safe(run);
        return entry;
    }

    private static Button Slot(UIElement content, string name, Action click, double width)
    {
        var button = new Button { Content = content, Width = width, Height = Tile, Focusable = false, ToolTip = name, VerticalAlignment = VerticalAlignment.Center };
        button.SetResourceReference(StyleProperty, "BareButton");
        button.Padding = double.IsNaN(width) ? new Thickness(10, 0, 10, 0) : new Thickness(0);
        System.Windows.Automation.AutomationProperties.SetName(button, name);
        button.Click += (_, _) => Ui.Safe(click);
        return button;
    }

    /// <summary>Four small panes of coloured glass.</summary>
    public static FrameworkElement StartMark(double size)
    {
        var mark = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Width = size, Height = size };
        foreach (var colour in new[] { "#7C5CFF", "#3EA6FF", "#FF7A6B", "#25C2AE" })
            mark.Children.Add(new Border { Margin = new Thickness(size / 20), CornerRadius = new CornerRadius(size / 7), Background = GlassBrushes.Fill((Color)ColorConverter.ConvertFromString(colour)), BorderBrush = new SolidColorBrush(Color.FromArgb(0x90, 255, 255, 255)), BorderThickness = new Thickness(1) });
        return mark;
    }

    private static Rectangle Divider()
    {
        var line = new Rectangle { Width = 1, Height = 30, Opacity = 0.3, Margin = new Thickness(6, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
        line.SetResourceReference(Shape.FillProperty, "Ink");
        return line;
    }

    /// <summary>One app: its icon, and a mark below it while it has windows. The mark is long for the app in front.</summary>
    private sealed class DockIcon : Border
    {
        private readonly DockWindow _dock;
        private readonly Border _mark = new() { Height = 4, CornerRadius = new CornerRadius(2), VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 1) };
        private readonly TranslateTransform _shift = new();
        private readonly Image _image;
        private DockItem _item;
        private Point? _pressed;
        private readonly DispatcherTimer _hover = new() { Interval = TimeSpan.FromMilliseconds(400) };

        public DockIcon(DockWindow dock, AppEntry app)
        {
            (_dock, _item) = (dock, new(app, false, []));
            (Height, CornerRadius, Background, RenderTransform) = (Tile, new CornerRadius(14), Brushes.Transparent, _shift);
            _image = InstalledApps.Icon(app, 38);
            _mark.SetResourceReference(BackgroundProperty, "AccentInk");
            Child = new Grid { Children = { _image, _mark } };
            System.Windows.Automation.AutomationProperties.SetName(this, app.Name);
            MouseEnter += (_, _) => SetResourceReference(BackgroundProperty, "HoverFill");
            MouseLeave += (_, _) => Background = Brushes.Transparent;
            _hover.Tick += (_, _) => { _hover.Stop(); if (IsMouseOver && _pressed == null) Ui.Safe(() => _dock.Preview(this, _item)); };
            MouseEnter += (_, _) => _hover.Start();
            MouseLeave += (_, _) => _hover.Stop();
            PreviewMouseDown += (_, _) => { _hover.Stop(); _dock.ClosePreview(); };
            MouseLeftButtonDown += (_, e) => { _pressed = e.GetPosition(_dock); CaptureMouse(); };
            MouseMove += OnDrag;
            MouseLeftButtonUp += (_, _) => Release(run: true);
            LostMouseCapture += (_, _) => Release(run: false);
            MouseRightButtonUp += (_, e) => { e.Handled = true; Options(); };
            // The middle button opens another window, as on the Windows taskbar.
            MouseDown += (_, e) => { if (e.ChangedButton == MouseButton.Middle) InstalledApps.Open(_item.App); };
        }

        public void Show(DockItem item, long front, double width)
        {
            _item = item;
            Width = width;
            _image.Width = _image.Height = Math.Min(38, width - 6);
            var active = item.Windows.Any(w => w.Handle == front);
            _mark.Width = item.Windows.Count == 0 ? 0 : active ? 18 : 5;
            _mark.Opacity = active ? 1 : 0.7;
            // An app with windows shows their pictures, which say more than its name.
            ToolTip = item.Windows.Count == 0 ? item.App.Name : null;
        }

        private void OnDrag(object sender, MouseEventArgs e)
        {
            if (_pressed is not { } from || !_item.Pinned) return;
            var moved = e.GetPosition(_dock).X - from.X;
            if (!_dock._dragging && Math.Abs(moved) < 8) return;
            _dock._dragging = true;
            _shift.X = moved;
            Panel.SetZIndex(this, 1);
        }

        private void Release(bool run)
        {
            if (_pressed == null) return;
            _pressed = null;
            ReleaseMouseCapture();
            if (_dock._dragging)
            {
                var by = (int)Math.Round(_shift.X / ActualWidth);
                (_dock._dragging, _shift.X) = (false, 0);
                Panel.SetZIndex(this, 0);
                if (run && by != 0)
                {
                    DockModel.Move(_dock._host.Boxes.Settings.DockPins, _item.App.Id, by);
                    _dock._host.Boxes.Changed();
                }
            }
            else if (run && IsMouseOver) Click();
            _dock.Update();
        }

        private void Click()
        {
            _dock._host.HideStart();
            var (act, window) = DockModel.Click(_item.Windows.Select(w => w.Handle).ToList(), _dock.Front);
            switch (act)
            {
                case DockAct.Open: InstalledApps.Open(_item.App); break;
                case DockAct.Show: Native.BringToFront(new IntPtr(window)); break;
                case DockAct.Minimise: Native.Minimise(new IntPtr(window)); break;
            }
        }

        private void Options()
        {
            var item = _item;
            var menu = _dock.Menu(this);
            foreach (var window in item.Windows) menu.Items.Add(Entry(window.Title, () => Native.BringToFront(new IntPtr(window.Handle))));
            if (item.Windows.Count > 0) menu.Items.Add(new Separator());
            menu.Items.Add(Entry(item.Windows.Count > 0 ? L.T("Open another window") : L.T("Open"), () => InstalledApps.Open(item.App)));
            menu.Items.Add(Entry(item.Pinned ? L.T("Unpin from the dock") : L.T("Pin to the dock"), () => _dock._host.TogglePin(_dock._host.Boxes.Settings.DockPins, item.App)));
            if (item.Windows.Count > 0)
                menu.Items.Add(Entry(item.Windows.Count > 1 ? L.T("Close all windows") : L.T("Close"), () => { foreach (var window in item.Windows) Native.AskToClose(new IntPtr(window.Handle)); }));
            menu.IsOpen = true;
        }
    }

    private DockPreview? _preview;

    private void Preview(FrameworkElement icon, DockItem item)
    {
        ClosePreview();
        if (item.Windows.Count == 0 || _dragging) return;
        _host.HideStart();
        var middle = Left + icon.TranslatePoint(new Point(icon.ActualWidth / 2, 0), this).X;
        var preview = new DockPreview(item.Windows, middle, Edge, () => icon.IsMouseOver, ClosePreview);
        preview.Closed += (_, _) => { if (_preview == preview) _preview = null; };
        _preview = preview;
        preview.Show();
    }

    private void ClosePreview()
    {
        var open = _preview;
        _preview = null;
        open?.Close();
    }

    public void Refresh() => Update();
}
