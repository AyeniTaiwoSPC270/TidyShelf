using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;

namespace Tidyshelf.App;

/// <summary>An ordinary Windows window (it snaps, resizes and minimises as usual) painted as liquid glass.</summary>
internal class GlassWindow : Window
{
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    private readonly ContentControl _body = new() { Focusable = false };

    public GlassWindow(string title, bool resizable = false, bool titleBar = true)
    {
        Title = title;
        Sharpen(this);
        Foreground = new SolidColorBrush(Color.FromRgb(0x0E, 0x10, 0x24));
        Background = new SolidColorBrush(Color.FromRgb(222, 211, 202));
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
        FontSize = 14;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ResizeMode = resizable ? ResizeMode.CanResize : ResizeMode.CanMinimize;
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 52, CornerRadius = new CornerRadius(0), GlassFrameThickness = new Thickness(0, 0, 0, 1),
            ResizeBorderThickness = new Thickness(resizable ? 6 : 0), UseAeroCaptionButtons = false,
        });

        var root = new Grid();
        if (titleBar)
        {
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
            root.RowDefinitions.Add(new RowDefinition());
            Grid.SetRow(_body, 1);
            root.Children.Add(new TextBlock { Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(20, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false });
        }
        root.Children.Add(_body);
        root.Children.Add(CaptionButtons(resizable));
        Content = GlassBrushes.Ground(root);

        SourceInitialized += (_, _) =>
        {
            Round(this);
            // A window sized to its content measures itself with the old frame first.
            if (SizeToContent != SizeToContent.Manual) InvalidateMeasure();
        };
        // A maximised window hangs a little over the screen's edges.
        StateChanged += (_, _) => root.Margin = new Thickness(WindowState == WindowState.Maximized ? 7 : 0);
    }

    /// <summary>Puts text and edges on whole pixels. Without it, small text looks soft on ordinary screens.</summary>
    public static void Sharpen(Window window)
    {
        window.UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(window, TextFormattingMode.Display);
    }

    /// <summary>Windows 11 only. Windows 10 answers with an error and keeps square corners.</summary>
    public static void Round(Window window)
    {
        var round = 2;
        try { DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, 33, ref round, sizeof(int)); }
        catch (DllNotFoundException) { }
    }

    public UIElement? Body { get => _body.Content as UIElement; set => _body.Content = value; }

    private StackPanel CaptionButtons(bool resizable)
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 12, 14, 0),
        };
        void Add(string icon, string name, Action click)
        {
            var button = Ui.IconButton(icon, name, click, 30, 11);
            button.Margin = new Thickness(8, 0, 0, 0);
            button.SetResourceReference(StyleProperty, "ClearButton");
            WindowChrome.SetIsHitTestVisibleInChrome(button, true);
            row.Children.Add(button);
        }
        if (resizable)
        {
            Add(Icons.Minus, L.T("Minimise"), () => WindowState = WindowState.Minimized);
            Add(Icons.Maximise, L.T("Maximise"), () => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized);
        }
        Add(Icons.Close, L.T("Close"), Close);
        return row;
    }
}
