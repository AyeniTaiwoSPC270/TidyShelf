using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Tidyshelf.App.SettingsUi;

namespace Tidyshelf.App;

/// <summary>The window you get when you open Tidyshelf from the Start menu or its tray icon.</summary>
internal sealed class HomeWindow : Window
{
    private const double Corner = 28;

    // Drawn as shapes, so they look the same on Windows 10 and 11 without an icon font.
    private const string BoxIcon = "M4,4 H20 V20 H4 Z M4,9 H20 M12,12 V17 M9.5,14.5 H14.5";
    private const string FolderIcon = "M3,6 H9 L11,8 H21 V19 H3 Z";
    private const string SearchIcon = "M10,4 A6,6 0 1 1 9.99,4 Z M14.5,14.5 L20,20";
    private const string SettingsIcon = "M4,7 H20 M4,12 H20 M4,17 H20 M9,5 V9 M15,10 V14 M7,15 V19";
    private const string EyeIcon = "M2,12 C6,5 18,5 22,12 C18,19 6,19 2,12 Z M12,9 A3,3 0 1 1 11.99,9 Z";

    private readonly AppHost _host;
    private readonly TextBlock _status = new() { FontSize = 14, Foreground = Brushes.White, Opacity = 0.8 };

    public HomeWindow(AppHost host)
    {
        _host = host;
        Title = "Tidyshelf";
        Width = 600;
        Height = 560;
        ResizeMode = ResizeMode.CanMinimize;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI");

        var page = new StackPanel { Margin = new Thickness(28, 20, 28, 24) };
        page.Children.Add(TitleBar());
        page.Children.Add(Header());

        var primary = Button(Row(Glyph(BoxIcon, 22), Label(L.T("New box"), 17, FontWeights.SemiBold, 10)), () => _host.Run("new-box"));
        primary.Height = 58;
        primary.Margin = new Thickness(0, 22, 0, 12);
        primary.Background = new LinearGradientBrush(Color.FromRgb(70, 108, 242), Color.FromRgb(122, 78, 214), 0);
        primary.IsDefault = true;
        page.Children.Add(primary);

        var tiles = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Margin = new Thickness(-6, 0, -6, 0) };
        tiles.Children.Add(Tile(FolderIcon, L.T("Folder portal"), L.T("Show a folder on the desktop"), _host.Boxes.CreatePortal));
        tiles.Children.Add(Tile(SearchIcon, L.T("Search"), L.T("Find apps and files"), _host.ShowSearch));
        tiles.Children.Add(Tile(EyeIcon, L.T("Show or hide"), L.T("Clear the desktop for a moment"), () => _host.Boxes.SetQuickHidden(!_host.Boxes.QuickHidden)));
        tiles.Children.Add(Tile(SettingsIcon, L.T("Settings"), L.T("Looks, widgets and more"), () => new SettingsWindow(_host).Show()));
        page.Children.Add(tiles);

        var quit = Button(Label(L.T("Quit Tidyshelf"), 13, FontWeights.Normal, 0), () => Application.Current.Shutdown());
        quit.HorizontalAlignment = HorizontalAlignment.Right;
        quit.Padding = new Thickness(16, 7, 16, 7);
        var hint = Label(L.T("Closing keeps Tidyshelf running by the clock."), 12, FontWeights.Normal, 0);
        hint.Opacity = 0.7;
        hint.VerticalAlignment = VerticalAlignment.Center;
        var foot = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
        DockPanel.SetDock(quit, Dock.Right);
        foot.Children.Add(quit);
        foot.Children.Add(hint);
        page.Children.Add(foot);

        var surface = new Border
        {
            Child = page, CornerRadius = new CornerRadius(Corner), Background = GlassBrushes.Backdrop(),
            BorderThickness = new Thickness(1.5), BorderBrush = GlassBrushes.Rim(Colors.White),
        };
        surface.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
        Content = surface;

        SourceInitialized += (_, _) => GlassBrushes.Blur(this, false, Corner);
        Activated += (_, _) => Refresh();
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        Refresh();
    }

    private void Refresh()
    {
        var count = _host.Boxes.State.Layout.Boxes.Count();
        _status.Text = count == 1 ? L.T("1 box on your desktop") : L.F("{0} boxes on your desktop", count);
    }

    private UIElement TitleBar()
    {
        Button Round(string glyph, string name, Action click)
        {
            var button = Button(Glyph(glyph, 12), click);
            (button.Width, button.Height, button.Padding, button.Margin) = (34, 34, new Thickness(0), new Thickness(8, 0, 0, 0));
            button.ToolTip = name;
            System.Windows.Automation.AutomationProperties.SetName(button, name);
            return button;
        }
        var bar = Row(Round("M5,12 H19", L.T("Minimise"), () => WindowState = WindowState.Minimized), Round("M6,6 L18,18 M18,6 L6,18", L.T("Close"), Close));
        bar.HorizontalAlignment = HorizontalAlignment.Right;
        return bar;
    }

    private UIElement Header()
    {
        var logo = new Image { Source = new BitmapImage(new Uri("pack://application:,,,/logo.png")), Width = 76, Height = 76 };
        var words = new StackPanel { Margin = new Thickness(18, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        words.Children.Add(Label("Tidyshelf", 32, FontWeights.Bold, 0));
        words.Children.Add(_status);
        return Row(logo, words);
    }

    private Button Tile(string icon, string title, string line, Action click)
    {
        var text = Label(line, 12, FontWeights.Normal, 0);
        text.Opacity = 0.75;
        text.TextWrapping = TextWrapping.Wrap;
        var words = new StackPanel();
        var mark = Glyph(icon, 22);
        mark.HorizontalAlignment = HorizontalAlignment.Left;
        mark.Margin = new Thickness(0, 0, 0, 10);
        words.Children.Add(mark);
        words.Children.Add(Label(title, 15, FontWeights.SemiBold, 0));
        words.Children.Add(text);
        var tile = Button(words, click);
        (tile.Height, tile.Margin, tile.Padding) = (112, new Thickness(6), new Thickness(18, 12, 18, 12));
        tile.HorizontalContentAlignment = HorizontalAlignment.Left;
        System.Windows.Automation.AutomationProperties.SetName(tile, title);
        return tile;
    }

    private Button Button(object content, Action click)
    {
        var button = new Button { Content = content };
        button.SetResourceReference(StyleProperty, "GlassButton");
        button.Click += (_, _) => Ui.Safe(() => { click(); if (IsLoaded) Refresh(); });
        return button;
    }

    private static StackPanel Row(params UIElement[] children)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var child in children) row.Children.Add(child);
        return row;
    }

    private static TextBlock Label(string text, double size, FontWeight weight, double left) => new()
    {
        Text = text, FontSize = size, FontWeight = weight, Foreground = Brushes.White,
        Margin = new Thickness(left, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
    };

    private static FrameworkElement Glyph(string data, double size)
    {
        var canvas = new Canvas { Width = 24, Height = 24 };
        canvas.Children.Add(new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse(data), Stroke = Brushes.White, StrokeThickness = 1.8,
            StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
        });
        return new Viewbox { Width = size, Height = size, Child = canvas };
    }
}
