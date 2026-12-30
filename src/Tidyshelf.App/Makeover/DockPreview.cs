using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Desktop;

namespace Tidyshelf.App.Makeover;

/// <summary>
/// The small live pictures of an app's windows that stand above its icon on the dock. Windows draws the
/// pictures itself (DWM), straight onto this window, which therefore cannot be a see-through one.
/// </summary>
internal sealed class DockPreview : Window
{
    [StructLayout(LayoutKind.Sequential)] private struct Box { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct Extent { public int Width, Height; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Look { public int Flags; public Box Destination, Source; public byte Opacity; public int Visible, ClientOnly; }

    [DllImport("dwmapi.dll")] private static extern int DwmRegisterThumbnail(IntPtr onto, IntPtr of, out IntPtr thumbnail);
    [DllImport("dwmapi.dll")] private static extern int DwmUnregisterThumbnail(IntPtr thumbnail);
    [DllImport("dwmapi.dll")] private static extern int DwmQueryThumbnailSourceSize(IntPtr thumbnail, out Extent size);
    [DllImport("dwmapi.dll")] private static extern int DwmUpdateThumbnailProperties(IntPtr thumbnail, in Look look);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, in int value, int size);

    private const double CardWidth = 220, PictureHeight = 130, Pad = 8;

    private readonly List<IntPtr> _thumbnails = [];
    private readonly List<(IntPtr Window, Border Place)> _places = [];
    private readonly StackPanel _cards = new() { Orientation = Orientation.Horizontal };
    private readonly DispatcherTimer _leave = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private readonly Func<bool> _overIcon;

    /// <summary>The windows on show, so that the dock can tell when they are no longer the right ones.</summary>
    public IReadOnlyList<long> Windows { get; }

    /// <param name="middle">The middle of the icon, and <paramref name="bottom"/> the top of the dock.</param>
    public DockPreview(IReadOnlyList<OpenWindow> windows, double middle, double bottom, Func<bool> overIcon, Action picked)
    {
        _overIcon = overIcon;
        Windows = windows.Select(w => w.Handle).ToList();
        (Title, WindowStyle, ResizeMode, ShowInTaskbar, ShowActivated, Topmost) = ("Tidyshelf window previews", WindowStyle.None, ResizeMode.NoResize, false, false, true);
        Background = new SolidColorBrush(Color.FromRgb(0x1C, 0x20, 0x34));
        // As many as fit the screen; with more they get narrower.
        var width = Math.Min(CardWidth, (SystemParameters.PrimaryScreenWidth - 40) / Math.Max(1, windows.Count) - Pad);
        foreach (var window in windows) _cards.Children.Add(Card(window, width, picked));
        Content = new Border { Padding = new Thickness(Pad / 2), Child = _cards };
        (Width, Height) = (windows.Count * (width + Pad) + Pad, PictureHeight + 30 + 2 * Pad);
        Left = Math.Clamp(middle - Width / 2, 8, Math.Max(8, SystemParameters.PrimaryScreenWidth - Width - 8));
        Top = bottom - Height - 6;

        SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            var style = Native.GetWindowLongPtr(handle, Native.GwlExStyle).ToInt64();
            Native.SetWindowLongPtr(handle, Native.GwlExStyle, new IntPtr(style | Native.WsExToolWindow | 0x8000000 /* never active */));
            // Round corners, where Windows has them.
            DwmSetWindowAttribute(handle, 33, 2, 4);
            // A click must reach the card without taking the keyboard from the app in use.
            HwndSource.FromHwnd(handle)!.AddHook((IntPtr _, int message, IntPtr _, IntPtr _, ref bool handled) =>
            {
                if (message != 0x21 /* activate by mouse? */) return IntPtr.Zero;
                handled = true;
                return new IntPtr(3); // No, but do handle the click.
            });
        };
        ContentRendered += (_, _) => Draw();
        _leave.Tick += (_, _) => { if (!IsMouseOver && !_overIcon()) Close(); };
        _leave.Start();
        Closed += (_, _) =>
        {
            _leave.Stop();
            foreach (var thumbnail in _thumbnails) DwmUnregisterThumbnail(thumbnail);
            _thumbnails.Clear();
        };
    }

    private UIElement Card(OpenWindow window, double width, Action picked)
    {
        var handle = new IntPtr(window.Handle);
        var title = new TextBlock { Text = window.Title, Foreground = Brushes.White, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        var close = new Button { Content = "✕", Width = 24, Height = 22, Foreground = Brushes.White, Focusable = false, ToolTip = L.T("Close") };
        close.SetResourceReference(StyleProperty, "BareButton");
        close.Padding = new Thickness(0);
        System.Windows.Automation.AutomationProperties.SetName(close, L.T("Close"));
        close.Click += (_, _) => { Native.AskToClose(handle); picked(); };
        var head = new DockPanel { Height = 26, Children = { close, title } };
        DockPanel.SetDock(close, Dock.Right);
        var place = new Border { Height = PictureHeight, Background = Brushes.Transparent };
        _places.Add((handle, place));
        var card = new Border { Width = width, Margin = new Thickness(Pad / 2), Padding = new Thickness(4), CornerRadius = new CornerRadius(8), Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = new StackPanel { Children = { head, place } } };
        System.Windows.Automation.AutomationProperties.SetName(card, window.Title);
        card.MouseEnter += (_, _) => card.Background = new SolidColorBrush(Color.FromArgb(0x30, 255, 255, 255));
        card.MouseLeave += (_, _) => card.Background = Brushes.Transparent;
        card.MouseLeftButtonUp += (_, _) => { Native.BringToFront(handle); picked(); };
        return card;
    }

    /// <summary>Asks Windows to put each window's picture in its place, keeping its shape.</summary>
    private void Draw()
    {
        var onto = new WindowInteropHelper(this).Handle;
        var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        foreach (var (window, place) in _places)
        {
            if (DwmRegisterThumbnail(onto, window, out var thumbnail) != 0 || thumbnail == IntPtr.Zero) continue;
            _thumbnails.Add(thumbnail);
            if (DwmQueryThumbnailSourceSize(thumbnail, out var size) != 0 || size.Width <= 0 || size.Height <= 0) continue;
            var corner = place.TranslatePoint(new Point(0, 0), (UIElement)Content);
            var fit = Math.Min(place.ActualWidth / size.Width, place.ActualHeight / size.Height);
            double w = size.Width * fit, h = size.Height * fit, x = corner.X + (place.ActualWidth - w) / 2, y = corner.Y + (place.ActualHeight - h) / 2;
            var look = new Look
            {
                Flags = 1 /* place */ | 4 /* opacity */ | 8 /* visible */,
                Destination = new Box { Left = (int)(x * scale), Top = (int)(y * scale), Right = (int)((x + w) * scale), Bottom = (int)((y + h) * scale) },
                Opacity = 255, Visible = 1,
            };
            DwmUpdateThumbnailProperties(thumbnail, look);
        }
    }

    /// <summary>The middle of the first picture on the screen, in pixels. For the self-check.</summary>
    public Point FirstPicture => _places[0].Place.PointToScreen(new Point(_places[0].Place.ActualWidth / 2, _places[0].Place.ActualHeight / 2));
}
