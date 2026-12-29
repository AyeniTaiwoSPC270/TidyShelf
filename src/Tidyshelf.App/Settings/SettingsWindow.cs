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
        Content = _tabs;
        Ui.Themed(this);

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
            tab.Content = new ScrollViewer { Content = build(), VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    private void Apply(bool recreate = false)
    {
        _host.Boxes.Changed();
        if (recreate) _host.Boxes.ShowPage();
        else _host.Boxes.Refresh();
    }
}
