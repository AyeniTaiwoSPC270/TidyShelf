using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Tidyshelf.App.Boxes;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Desktop;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Looks;

/// <summary>Tidyshelf's own launcher. The Windows Start menu is left exactly as it is.</summary>
internal sealed class StartLauncher : Window
{
    private readonly Core.Model.Settings _settings;
    private readonly Action _changed;
    private readonly TextBox _search = new() { FontSize = 16, Margin = new Thickness(0, 0, 0, 14), ToolTip = L.T("Search apps") };
    private readonly Panel _apps;
    private readonly WrapPanel _pinned = new();
    private readonly List<ItemRef> _all;
    private bool _closing;

    public StartLauncher(Core.Model.Settings settings, Action changed)
    {
        _settings = settings;
        _changed = changed;
        Title = "Tidyshelf Start";
        Width = settings.StartStyle == StartStyle.Compact ? 320 : 560;
        Height = 620;
        var screen = Shell.Screens()[0];
        Left = screen.X + 8;
        Top = screen.Y + screen.H - Height - 8;
        _apps = settings.StartStyle == StartStyle.Grid ? new WrapPanel() : new StackPanel();
        _all = AllApps();

        var power = Ui.Row(
            Ui.IconButton(Icons.Pause, L.T("Sleep"), () => { Close(); System.Windows.Forms.Application.SetSuspendState(System.Windows.Forms.PowerState.Suspend, false, false); }),
            Ui.IconButton(Icons.Reset, L.T("Restart"), () => Power("/r /t 0", L.T("Restart this PC now?"))),
            Ui.IconButton(Icons.Power, L.T("Shut down"), () => Power("/s /t 0", L.T("Shut down this PC now?"))),
            Ui.Button(L.T("Sign out"), () => Power("/l", L.T("Sign out now?"))));
        power.Margin = new Thickness(0, 12, 0, 0);
        var body = new StackPanel();
        if (settings.StartStyle != StartStyle.Compact)
        {
            body.Children.Add(Ui.Heading(L.T("Pinned (right-click an app to pin it)")));
            body.Children.Add(_pinned);
        }
        body.Children.Add(Ui.Heading(L.T("All apps")));
        body.Children.Add(_apps);

        var root = new DockPanel();
        DockPanel.SetDock(_search, Dock.Top);
        DockPanel.SetDock(power, Dock.Bottom);
        root.Children.Add(_search);
        root.Children.Add(power);
        root.Children.Add(new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        System.Windows.Automation.AutomationProperties.SetName(_search, L.T("Search apps"));
        GlassBrushes.Panel(this, root, new Thickness(18, 16, 18, 14));

        _search.TextChanged += (_, _) => Fill();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        Loaded += (_, _) => { Activate(); _search.Focus(); };
        Closing += (_, _) => _closing = true;
        Deactivated += (_, _) => { if (!_closing && OwnedWindows.Count == 0 && !_confirming) Close(); };
        Fill();
    }

    private bool _confirming;

    private void Power(string arguments, string question)
    {
        _confirming = true;
        var yes = Ui.Confirm(question);
        _confirming = false;
        if (yes) Process.Start(new ProcessStartInfo("shutdown.exe", arguments) { CreateNoWindow = true });
    }

    private static List<ItemRef> AllApps()
    {
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
        return new[] { Environment.SpecialFolder.StartMenu, Environment.SpecialFolder.CommonStartMenu }
            .Select(Environment.GetFolderPath).Where(Directory.Exists)
            .SelectMany(f => Directory.EnumerateFiles(f, "*.lnk", options))
            .Select(DesktopScanner.Describe)
            .GroupBy(i => PathText.DisplayName(i.Path), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(i => PathText.DisplayName(i.Path), StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private void Fill()
    {
        _apps.Children.Clear();
        _pinned.Children.Clear();
        var text = _search.Text.Trim();
        foreach (var app in _all.Where(a => PathText.DisplayName(a.Path).Contains(text, StringComparison.CurrentCultureIgnoreCase)).Take(300))
            _apps.Children.Add(Entry(app, _settings.StartStyle == StartStyle.Grid));
        foreach (var path in _settings.Pinned.Where(File.Exists))
            _pinned.Children.Add(Entry(DesktopScanner.Describe(path), tile: true));
    }

    private FrameworkElement Entry(ItemRef app, bool tile)
    {
        var name = new TextBlock { Text = PathText.DisplayName(app.Path), TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        var content = new StackPanel { Orientation = tile ? Orientation.Vertical : Orientation.Horizontal };
        var image = new Image { Width = tile ? 32 : 22, Height = tile ? 32 : 22, Margin = new Thickness(0, 0, tile ? 0 : 10, 0) };
        ShellIcons.Show(image, app, false);
        content.Children.Add(image);
        content.Children.Add(name);
        if (tile) (name.HorizontalAlignment, name.Margin, name.FontSize) = (HorizontalAlignment.Center, new Thickness(0, 5, 0, 0), 12);
        var button = new Button { Content = content, Margin = new Thickness(2) };
        button.SetResourceReference(StyleProperty, "BareButton");
        button.HorizontalContentAlignment = tile ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        button.ToolTip = PathText.DisplayName(app.Path);
        if (tile) button.Width = 96;
        button.Click += (_, _) => { Close(); Ui.Safe(() => Shell.Open(app.Path)); };
        button.MouseRightButtonUp += (_, _) =>
        {
            if (!_settings.Pinned.Remove(app.Path)) _settings.Pinned.Add(app.Path);
            _changed();
            Fill();
        };
        return button;
    }
}
