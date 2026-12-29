using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using Tidyshelf.App.Interop;

namespace Tidyshelf.App;

/// <summary>
/// The liquid glass surface: a tint that is brighter towards the top left, a lit rim, and
/// optionally Windows' own blur behind it. Windows cannot bend light through a window, so there is no refraction.
/// </summary>
internal static class GlassBrushes
{
    public const double Radius = 22;

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Window, object> Blurred = [];

    public static Brush Fill(Color tint)
    {
        static Color Lighter(Color c, double by) => Color.FromArgb(
            (byte)Math.Min(255, c.A + 60 * by),
            (byte)(c.R + (255 - c.R) * by), (byte)(c.G + (255 - c.G) * by), (byte)(c.B + (255 - c.B) * by));

        return new LinearGradientBrush(
        [
            new GradientStop(Lighter(tint, 0.28), 0),
            new GradientStop(tint, 0.45),
            new GradientStop(Lighter(tint, 0.10), 1),
        ], new Point(0, 0), new Point(1, 1));
    }

    /// <summary>Deep blue with soft pools of colour, so the glass on top of it has something to show.</summary>
    public static Brush Backdrop()
    {
        var group = new DrawingGroup();
        var area = new RectangleGeometry(new Rect(0, 0, 1, 1));
        group.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromRgb(13, 17, 48)), null, area));
        foreach (var (color, x, y, size) in new[] { ("#4B63E8", 0.05, 0.0, 0.75), ("#1FA6C4", 1.0, 0.15, 0.55), ("#8A45C9", 0.25, 1.05, 0.65), ("#E8735A", 1.0, 1.0, 0.55) })
        {
            var solid = (Color)ColorConverter.ConvertFromString(color);
            var pool = new RadialGradientBrush(Color.FromArgb(150, solid.R, solid.G, solid.B), Color.FromArgb(0, solid.R, solid.G, solid.B))
            {
                Center = new Point(x, y), GradientOrigin = new Point(x, y), RadiusX = size, RadiusY = size,
            };
            group.Children.Add(new GeometryDrawing(pool, null, area));
        }
        return new DrawingBrush(group);
    }

    /// <summary>Turns a plain window into a borderless glass panel, for things that pop up and go away.</summary>
    public static void Panel(Window window, UIElement content, Thickness padding)
    {
        (window.WindowStyle, window.ResizeMode, window.ShowInTaskbar, window.Topmost) = (WindowStyle.None, ResizeMode.NoResize, false, true);
        (window.Foreground, window.FontFamily, window.FontSize) = (Brushes.White, new FontFamily("Segoe UI Variable Text, Segoe UI"), 14);
        window.Content = new System.Windows.Controls.Border { Background = Backdrop(), Padding = padding, Child = content };
        GlassWindow.Sharpen(window);
        window.SourceInitialized += (_, _) => GlassWindow.Round(window);
    }

    public static Brush Rim(Color accent) => new LinearGradientBrush(
    [
        new GradientStop(Color.FromArgb(200, accent.R, accent.G, accent.B), 0),
        new GradientStop(Color.FromArgb(50, accent.R, accent.G, accent.B), 0.5),
        new GradientStop(Color.FromArgb(120, accent.R, accent.G, accent.B), 1),
    ], new Point(0, 0), new Point(1, 1));

    /// <summary>
    /// Turns the blur on or off. The blur fills the whole window rectangle, so the window itself
    /// has to be cut to the rounded shape, or square blurred corners would show.
    /// </summary>
    public static void Blur(Window window, bool on, double radius)
    {
        var handle = new WindowInteropHelper(window).Handle;
        // A window that never had a blur is left alone, so Windows draws it as plain see-through glass.
        if (handle == IntPtr.Zero || (!on && !Blurred.Remove(window))) return;
        if (on) Blurred.AddOrUpdate(window, window);
        Composition.Set(handle, on ? Composition.Accent.Blur : Composition.Accent.Disabled);
        var scale = PresentationSource.FromVisual(window)?.CompositionTarget?.TransformToDevice.M11 ?? 1;
        Composition.Round(handle, on ? radius * scale : 0, window.Width * scale, window.Height * scale);
    }
}
