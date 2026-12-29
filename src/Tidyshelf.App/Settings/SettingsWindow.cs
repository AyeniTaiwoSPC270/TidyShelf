using System.Windows;
using System.Windows.Controls;

namespace Tidyshelf.App.SettingsUi;

/// <summary>All options. Every change applies at once and is saved.</summary>
internal partial class SettingsWindow : Window
{
    private readonly AppHost _host;
    private readonly TabControl _tabs = new() { TabStripPlacement = Dock.Left };
    private readonly List<(string Title, Func<UIElement> Build)> _pages = [];

    public SettingsWindow(AppHost host)
    {
        _host = host;
        Title = L.T("Tidyshelf settings");
        Width = 820;
        Height = 640;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        // Painted on a panel: the Windows 11 theme may replace a window's own background.
        Content = new Border { Background = GlassBrushes.Backdrop(), Padding = new Thickness(10), Child = _tabs };
        var buttons = new Style(typeof(Button), (Style)Application.Current.FindResource("GlassButton"));
        Resources.Add(typeof(Button), buttons);
        Ui.Themed(this);
        _tabs.Background = System.Windows.Media.Brushes.Transparent;
        _tabs.BorderThickness = new Thickness(0);

        AddPages();
        foreach (var page in _pages)
            _tabs.Items.Add(new TabItem { Header = page.Title, Tag = page.Build });
        _tabs.SelectionChanged += (_, e) => { if (e.Source == _tabs) Reload(); };
        _tabs.SelectedIndex = 0;
    }

    public IEnumerable<string> Tabs => _pages.Select(p => p.Title);

    public void Show(int tab)
    {
        _tabs.SelectedIndex = tab;
        Reload();
    }

    private Core.Model.Settings Options => _host.Boxes.Settings;

    private void AddPage(string title, Func<UIElement> build) => _pages.Add((title, build));

    private void Reload()
    {
        if (_tabs.SelectedItem is TabItem { Tag: Func<UIElement> build } tab)
            tab.Content = new ScrollViewer { Content = Card((string)tab.Header, build()), VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    private static Border Card(string title, UIElement page)
    {
        var body = new StackPanel();
        body.Children.Add(new TextBlock { Text = title, FontSize = 22, FontWeight = FontWeights.SemiBold, Margin = new Thickness(10, 0, 0, 2) });
        body.Children.Add(page);
        var card = new Border { Child = body, Padding = new Thickness(14), Margin = new Thickness(10, 0, 4, 0), CornerRadius = new CornerRadius(20), BorderThickness = new Thickness(1.2) };
        card.SetResourceReference(Border.BackgroundProperty, "GlassFill");
        card.SetResourceReference(Border.BorderBrushProperty, "GlassRim");
        return card;
    }

    private void Apply(bool recreate = false)
    {
        _host.Boxes.Changed();
        if (recreate) _host.Boxes.ShowPage();
        else _host.Boxes.Refresh();
    }
}
