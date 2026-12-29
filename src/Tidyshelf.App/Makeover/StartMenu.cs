using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Desktop;
using Tidyshelf.Core.Looks;
using Visibility = System.Windows.Visibility;

namespace Tidyshelf.App.Makeover;

/// <summary>Tidyshelf's Start menu: search first, then pinned apps, all apps, and the power buttons.</summary>
internal sealed class StartMenu : Window
{
    [DllImport("user32.dll")] private static extern bool LockWorkStation();

    private const double Room = LiquidPane.Shadow, Wide = 620, Tall = 640;

    private readonly AppHost _host;
    private readonly Grid _root = new();
    private readonly TextBox _search = new() { FontSize = 16, MinHeight = 44, ToolTip = L.T("Search apps") };
    private readonly TextBlock _heading = new() { FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button _switch;
    private readonly WrapPanel _pinned = new();
    private readonly ScrollViewer _pinnedPage;
    private readonly ListBox _list = new() { Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
    private bool _all, _menuOpen;

    public StartMenu(AppHost host)
    {
        _host = host;
        (Title, WindowStyle, ResizeMode, AllowsTransparency, Background) = (L.T("Start"), WindowStyle.None, ResizeMode.NoResize, true, Brushes.Transparent);
        (Topmost, ShowInTaskbar) = (true, false);
        (FontFamily, FontSize) = (new FontFamily("Segoe UI Variable Text, Segoe UI"), 14);
        GlassWindow.Sharpen(this);
        System.Windows.Automation.AutomationProperties.SetName(_search, L.T("Search apps"));

        _switch = Ui.Button("", () => { _all = !_all; Fill(); _search.Focus(); });
        _switch.Margin = new Thickness(0);
        var head = new DockPanel { Margin = new Thickness(6, 16, 0, 8), Children = { _switch, _heading } };
        DockPanel.SetDock(_switch, Dock.Right);

        _list.ItemTemplate = new DataTemplate { VisualTree = new FrameworkElementFactory(typeof(Row)) };
        ScrollViewer.SetHorizontalScrollBarVisibility(_list, ScrollBarVisibility.Disabled);
        System.Windows.Automation.AutomationProperties.SetName(_list, L.T("Apps"));
        _list.PreviewMouseLeftButtonUp += (_, e) => { if (Under(e) is { } app) Open(app); };
        _list.MouseRightButtonUp += (_, e) => { if (Under(e) is { } app) Options(app); };
        _pinnedPage = new ScrollViewer { Content = _pinned, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };

        Button Tool(string icon, string name, Action run) => Ui.IconButton(icon, name, () => { Hide(); run(); }, 38, 18, bare: true);
        var left = Ui.Row(
            Tool(Icons.Home, L.T("Open Tidyshelf"), host.ShowHome),
            Tool(Icons.Search, L.T("Search files"), host.ShowSearch),
            Tool(Icons.Sliders, L.T("Windows settings"), () => Shell.Open("ms-settings:")));
        var right = Ui.Row(
            Tool(Icons.Lock, L.T("Lock"), () => LockWorkStation()),
            Tool(Icons.Leave, L.T("Sign out"), () => Power("/l", L.T("Sign out now?"))),
            Tool(Icons.Moon, L.T("Sleep"), () => System.Windows.Forms.Application.SetSuspendState(System.Windows.Forms.PowerState.Suspend, false, false)),
            Tool(Icons.Reset, L.T("Restart"), () => Power("/r /t 0", L.T("Restart this PC now?"))),
            Tool(Icons.Power, L.T("Shut down"), () => Power("/s /t 0", L.T("Shut down this PC now?"))));
        var foot = new DockPanel { Margin = new Thickness(0, 10, -8, 0), LastChildFill = false, Children = { left, right } };
        DockPanel.SetDock(right, Dock.Right);

        var body = new DockPanel();
        foreach (var (part, side) in new (UIElement, Dock)[] { (_search, Dock.Top), (head, Dock.Top), (foot, Dock.Bottom) })
        {
            DockPanel.SetDock(part, side);
            body.Children.Add(part);
        }
        body.Children.Add(new Grid { Children = { _pinnedPage, _list } });

        _root.Children.Add(new LiquidPane(ownInk: true)
        {
            Child = new Border { Child = body, Padding = new Thickness(22, 20, 22, 14), Background = new SolidColorBrush(Color.FromArgb(1, 255, 255, 255)) },
            // Frosted more than the dock: anything can be open behind it, and its text must stay easy to read.
            Glass = new GlassLook(GlassBrushes.Radius, 16, Room, 0x10143A, 0.5), Margin = new Thickness(Room),
        });
        Content = _root;
        LiquidPane.LetShadowThrough(this);

        _search.TextChanged += (_, _) => Fill();
        PreviewKeyDown += OnKey;
        Deactivated += (_, _) => { if (!_menuOpen) Hide(); };
        InstalledApps.Changed += Fill;
        Closed += (_, _) => InstalledApps.Changed -= Fill;
    }

    /// <param name="edge">The top of the dock.</param>
    public void Open(double edge)
    {
        InstalledApps.Refresh();
        var screen = System.Windows.Forms.Screen.PrimaryScreen!.Bounds;
        var scale = Shell.Scale;
        Width = Wide + 2 * Room;
        Height = Math.Min(Tall, edge - screen.Y / scale - 24) + 2 * Room;
        Left = screen.X / scale + (screen.Width / scale - Width) / 2;
        Top = edge - 12 - Height + Room;
        _root.SetValue(LiquidPane.Stage, Behind(scale));

        _all = _host.Boxes.Settings.Pinned.Count == 0;
        _search.Clear();
        Fill();
        Show();
        Native.BringToFront(new WindowInteropHelper(this).Handle);
        Activate();
        _search.Focus();
    }

    /// <summary>What is on the screen where Start will be, so that its glass also bends open windows.</summary>
    private LiquidPane.StagePicture? Behind(double scale)
    {
        try
        {
            int width = (int)(Width * scale), height = (int)(Height * scale);
            using var picture = new System.Drawing.Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
            using (var graphics = System.Drawing.Graphics.FromImage(picture)) graphics.CopyFromScreen((int)(Left * scale), (int)(Top * scale), 0, 0, new(width, height));
            var data = picture.LockBits(new(0, 0, width, height), System.Drawing.Imaging.ImageLockMode.ReadOnly, picture.PixelFormat);
            var bits = new byte[width * height * 4];
            Marshal.Copy(data.Scan0, bits, 0, bits.Length);
            picture.UnlockBits(data);
            // Blurred more than the wallpaper is, because there can be small text behind.
            return new(_root, new GlassBackdrop(bits, width, height, blur: 18), scale);
        }
        // Then the glass shows the wallpaper.
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or ExternalException or ArgumentException) { return null; }
    }

    private void Fill()
    {
        var text = _search.Text.Trim();
        var settings = _host.Boxes.Settings;
        var list = text.Length > 0 || _all;
        (_pinnedPage.Visibility, _list.Visibility) = (list ? Visibility.Collapsed : Visibility.Visible, list ? Visibility.Visible : Visibility.Collapsed);
        _switch.Visibility = text.Length > 0 ? Visibility.Hidden : Visibility.Visible;
        _switch.Content = _all ? L.T("Back to pinned") : L.T("All apps");
        if (list)
        {
            var found = text.Length > 0 ? DockModel.Search(InstalledApps.All, text) : InstalledApps.All;
            _heading.Text = text.Length == 0 ? L.T("All apps") : found.Count > 0 ? L.T("Best matches") : L.T("No app has that name");
            _list.ItemsSource = found;
            if (text.Length > 0 && found.Count > 0) _list.SelectedIndex = 0;
            return;
        }
        _heading.Text = !InstalledApps.Ready ? L.T("Looking for your apps…") : settings.Pinned.Count == 0 ? L.T("Nothing pinned. Right-click an app to pin it.") : L.T("Pinned");
        _pinned.Children.Clear();
        foreach (var id in settings.Pinned)
            if (InstalledApps.All.FirstOrDefault(a => a.Id.Equals(id, StringComparison.OrdinalIgnoreCase)) is { } app) _pinned.Children.Add(PinnedTile(app));
    }

    private Button PinnedTile(AppEntry app)
    {
        var name = new TextBlock { Text = app.Name, FontSize = 12, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 33, Margin = new Thickness(0, 7, 0, 0) };
        var tile = new Button { Content = Ui.Stack(InstalledApps.Icon(app, 42), name), Width = 95, Height = 100, Padding = new Thickness(4, 8, 4, 0), ToolTip = app.Name };
        tile.SetResourceReference(StyleProperty, "BareButton");
        tile.VerticalContentAlignment = VerticalAlignment.Top;
        System.Windows.Automation.AutomationProperties.SetName(tile, app.Name);
        tile.Click += (_, _) => Open(app);
        tile.MouseRightButtonUp += (_, _) => Options(app);
        return tile;
    }

    private void Open(AppEntry app)
    {
        Hide();
        InstalledApps.Open(app);
    }

    private static AppEntry? Under(RoutedEventArgs e) => (e.OriginalSource as FrameworkElement)?.DataContext as AppEntry;

    private void Options(AppEntry app)
    {
        var settings = _host.Boxes.Settings;
        var menu = new ContextMenu { PlacementTarget = this };
        void Add(string text, Action run)
        {
            var entry = new MenuItem { Header = text };
            entry.Click += (_, _) => Ui.Safe(run);
            menu.Items.Add(entry);
        }
        Add(L.T("Open"), () => Open(app));
        Add(settings.Pinned.Contains(app.Id) ? L.T("Unpin from Start") : L.T("Pin to Start"), () => { _host.TogglePin(settings.Pinned, app); Fill(); });
        Add(settings.DockPins.Contains(app.Id) ? L.T("Unpin from the dock") : L.T("Pin to the dock"), () => _host.TogglePin(settings.DockPins, app));
        menu.Closed += (_, _) => { _menuOpen = false; if (!IsActive) Hide(); };
        _menuOpen = menu.IsOpen = true;
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        var count = _list.Items.Count;
        var list = _list.Visibility == Visibility.Visible && count > 0;
        switch (e.Key)
        {
            case Key.Escape when _search.Text.Length > 0: _search.Clear(); break;
            case Key.Escape: Hide(); break;
            case Key.Down when list: _list.SelectedIndex = Math.Min(count - 1, _list.SelectedIndex + 1); break;
            case Key.Up when list: _list.SelectedIndex = Math.Max(0, _list.SelectedIndex - 1); break;
            case Key.Enter when list && _search.IsKeyboardFocusWithin: if (_list.SelectedItem is AppEntry app) Open(app); break;
            default: return;
        }
        if (_list.SelectedItem != null) _list.ScrollIntoView(_list.SelectedItem);
        e.Handled = true;
    }

    private static void Power(string arguments, string question)
    {
        if (Ui.Confirm(question)) Process.Start(new ProcessStartInfo("shutdown.exe", arguments) { CreateNoWindow = true });
    }

    /// <summary>An app in the list. It builds itself when it scrolls into view.</summary>
    private sealed class Row : Border
    {
        public Row() => DataContextChanged += (_, _) =>
        {
            if (DataContext is not AppEntry app) return;
            var icon = InstalledApps.Icon(app, 28);
            (icon.Margin, icon.VerticalAlignment) = (new Thickness(2, 3, 14, 3), VerticalAlignment.Center);
            // Transparent, not empty, so that a click beside the name counts too.
            Background = Brushes.Transparent;
            Child = new DockPanel { Children = { icon, new TextBlock { Text = app.Name, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center } } };
            System.Windows.Automation.AutomationProperties.SetName(this, app.Name);
        };
    }
}
