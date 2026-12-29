using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;

namespace Tidyshelf.App.SettingsUi;

/// <summary>Tidyshelf's one main window: Home and all options. Every change applies at once and is saved.</summary>
internal partial class SettingsWindow : GlassWindow
{
    private sealed record Part(string Title, Func<UIElement> Build);
    private sealed record Section(string Icon, string Title, List<Part> Parts) { public int Current { get; set; } }

    private readonly AppHost _host;
    private readonly List<Section> _sections;
    private readonly List<RadioButton> _nav = [];
    private readonly StackPanel _tabs = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(24, 14, 130, 6), MinHeight = 36, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly ScrollViewer _page = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
    private readonly List<Action> _whenLeaving = [];
    private Section _section;

    public SettingsWindow(AppHost host) : base("Tidyshelf", resizable: true, titleBar: false)
    {
        _host = host;
        (Width, Height, MinWidth, MinHeight) = (1020, 670, 780, 520);
        _sections =
        [
            new(Icons.Home, L.T("Home"), [new(L.T("Home"), HomePage)]),
            new(Icons.Box, L.T("Boxes"),
            [
                new(L.T("Boxes"), BoxTab), new(L.T("Appearance"), AppearanceTab), new(L.T("Sorting"), OrganizationTab),
                new(L.T("Shortcuts"), QuickActionsTab), new(L.T("Layout"), LayoutTab), new(L.T("Snapshots"), SnapshotTab),
            ]),
            new(Icons.Picture, L.T("Wallpapers"), [new(L.T("Gallery"), WallpaperTab), new(L.T("Make your own"), WallpaperMaker)]),
            new(Icons.Brush, L.T("Style"),
                [new(L.T("Themes"), ThemesTab), new(L.T("Icons"), IconsTab), new(L.T("Start and taskbar"), TaskbarTab), new(L.T("Mouse"), CursorsTab)]),
            new(Icons.Widgets, L.T("Widgets"), [new(L.T("Widgets"), WidgetsTab)]),
            new(Icons.Spark, L.T("AI"), [new(L.T("AI tools"), AiTab), new(L.T("Pet"), PetTab)]),
            new(Icons.Sliders, L.T("General"), [new(L.T("General"), GeneralTab)]),
        ];
        _section = _sections[0];

        var side = new StackPanel { Margin = new Thickness(12, 12, 12, 8) };
        side.Children.Add(new Image { Source = Logo, Width = 40, Height = 40, Margin = new Thickness(0, 0, 0, 10) });
        foreach (var section in _sections) side.Children.Add(NavItem(section));

        var right = new DockPanel();
        DockPanel.SetDock(_tabs, Dock.Top);
        WindowChrome.SetIsHitTestVisibleInChrome(_tabs, true);
        right.Children.Add(_tabs);
        right.Children.Add(_page);

        var body = new DockPanel();
        var rail = new Border
        {
            Width = 112, Background = new SolidColorBrush(Color.FromArgb(0x55, 5, 7, 26)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x2E, 255, 255, 255)), BorderThickness = new Thickness(0, 0, 1, 0),
            Child = new ScrollViewer { Content = side, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false },
        };
        DockPanel.SetDock(rail, Dock.Left);
        body.Children.Add(rail);
        body.Children.Add(right);
        Body = body;

        Closed += (_, _) => Leave();
        Open(_section, 0);
    }

    public static BitmapImage Logo { get; } = new(new Uri("pack://application:,,,/logo.png"));

    public IEnumerable<string> Tabs => _sections.SelectMany(s => s.Parts.Select(p => $"{s.Title}: {p.Title}"));

    public void Show(int tab)
    {
        foreach (var section in _sections)
        {
            if (tab < section.Parts.Count) { Open(section, tab); return; }
            tab -= section.Parts.Count;
        }
    }

    public void Show(string icon) => Open(_sections.First(s => s.Icon == icon), 0);

    private Core.Model.Settings Options => _host.Boxes.Settings;

    private RadioButton NavItem(Section section)
    {
        var icon = Icons.Get(section.Icon, 22);
        icon.Margin = new Thickness(0, 0, 0, 5);
        var item = new RadioButton
        {
            GroupName = "sections", Tag = section, Width = 86,
            Content = Ui.Stack(icon, new TextBlock { Text = section.Title, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center }),
        };
        item.SetResourceReference(StyleProperty, "NavItem");
        System.Windows.Automation.AutomationProperties.SetName(item, section.Title);
        item.Checked += (_, _) => { if (_section != section) Open(section, section.Current); };
        _nav.Add(item);
        return item;
    }

    private void Open(Section section, int part)
    {
        _section = section;
        section.Current = part;
        foreach (var item in _nav) item.IsChecked = ReferenceEquals(item.Tag, section);

        _tabs.Children.Clear();
        if (section.Parts.Count == 1)
            _tabs.Children.Add(new TextBlock { Text = section.Title, FontSize = 22, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        else
            for (var i = 0; i < section.Parts.Count; i++)
            {
                var index = i;
                var tab = new RadioButton { GroupName = "parts", Content = section.Parts[i].Title, IsChecked = i == part };
                tab.SetResourceReference(StyleProperty, "TabItemPill");
                tab.Checked += (_, _) => { if (section.Current != index) { section.Current = index; Reload(); _page.ScrollToTop(); } };
                _tabs.Children.Add(tab);
            }
        Reload();
        _page.ScrollToTop();
    }

    private void Reload()
    {
        Leave();
        var content = _section.Parts[_section.Current].Build();
        if (content is FrameworkElement f) (f.Margin, f.MaxWidth) = (new Thickness(24, 10, 24, 20), 980);
        _page.Content = content;
    }

    /// <summary>Stops whatever the page being left had running, such as live widget previews.</summary>
    private void Leave()
    {
        foreach (var action in _whenLeaving) action();
        _whenLeaving.Clear();
        _preview = null;
    }

    private void Apply(bool recreate = false)
    {
        _host.Boxes.Changed();
        _preview?.Invoke();
        if (recreate) _host.Boxes.ShowPage();
        else _host.Boxes.Refresh();
    }
}
