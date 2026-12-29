using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;

namespace Tidyshelf.App;

/// <summary>Colours and backgrounds for glass drawn inside windows. Glass on the desktop is a <see cref="LiquidPane"/>.</summary>
internal static class GlassBrushes
{
    public const double Radius = 28;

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

    private static ResourceDictionary? _dark;

    /// <summary>Gives everything inside an element the colours for dark glass, or the normal light ones.</summary>
    public static void SetDark(FrameworkElement element, bool dark)
    {
        element.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Ink");
        var there = _dark != null && element.Resources.MergedDictionaries.Contains(_dark);
        if (dark == there) return;
        _dark ??= new ResourceDictionary { Source = new Uri("pack://application:,,,/DarkGlass.xaml") };
        if (dark) element.Resources.MergedDictionaries.Add(_dark);
        else element.Resources.MergedDictionaries.Remove(_dark);
    }

    /// <summary>A warm wall in window light, with a soft slate shadow falling over its upper right corner.</summary>
    private static ImageBrush Studio { get; } = MakeStudio();

    private static ImageBrush MakeStudio()
    {
        const int width = 240, height = 160;
        var bits = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                double u = (double)x / width, v = (double)y / height;
                // How far into the shadow, across a wide soft edge that runs diagonally.
                var into = Math.Clamp((u - 0.62 - v * 0.62) / 0.34 + 0.5, 0, 1);
                var shadow = into * into * (3 - 2 * into) * 0.72;
                var i = (y * width + x) * 4;
                double[] wall = [208 - 14 * v + 6 * (1 - u), 217 - 18 * v + 5 * (1 - u), 228 - 20 * v + 6 * (1 - u)], slate = [152, 138, 122];
                for (var c = 0; c < 3; c++) bits[i + c] = (byte)Math.Clamp(wall[c] + (slate[c] - wall[c]) * shadow, 0, 255);
            }
        var brush = new ImageBrush(System.Windows.Media.Imaging.BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr32, null, bits, width * 4)) { Stretch = Stretch.Fill };
        brush.Freeze();
        return brush;
    }

    /// <summary>
    /// A shape's long soft shadow, and the light that falls through glass into it. Coloured glass
    /// gives its own brush, and casts that colour.
    /// </summary>
    public static Border Shadow(double radius, Brush? colour = null) => new()
    {
        Margin = new Thickness(12, 16, -8, -16), CornerRadius = new CornerRadius(radius), IsHitTestVisible = false,
        Background = colour, Opacity = colour == null ? 0.24 : 0.7,
        BorderBrush = new SolidColorBrush(Color.FromRgb(0x2B, 0x26, 0x38)), BorderThickness = new Thickness(colour == null ? 9 : 0),
        Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 20 },
    };

    public static Border Spill()
    {
        var light = new Border
        {
            Width = 54, Height = 12, CornerRadius = new CornerRadius(6), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 8, -12), IsHitTestVisible = false, Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 10 },
        };
        light.SetResourceReference(Border.BackgroundProperty, "Spill");
        return light;
    }

    /// <summary>The background of a whole window: a clear pane of glass in front of the studio wall.</summary>
    public static Grid Ground(UIElement content)
    {
        var pane = new Border { CornerRadius = new CornerRadius(22), BorderThickness = new Thickness(1.6), Background = new SolidColorBrush(Color.FromArgb(0x18, 255, 255, 255)), IsHitTestVisible = false };
        pane.SetResourceReference(Border.BorderBrushProperty, "GlassRim");
        // A second, faint line inside the first gives the pane its thickness.
        var inner = new Border { CornerRadius = new CornerRadius(17), Margin = new Thickness(5), BorderThickness = new Thickness(1), BorderBrush = new SolidColorBrush(Color.FromArgb(0x30, 255, 255, 255)), IsHitTestVisible = false };
        var shadow = Shadow(22);
        shadow.Margin = new Thickness(3, 4, -3, -4);
        var ground = new Grid { Background = Studio, ClipToBounds = true, Children = { new Grid { Margin = new Thickness(8), Children = { shadow, pane, inner, content } } } };
        SetDark(ground, false);
        return ground;
    }

    /// <summary>Turns a plain window into a borderless glass panel, for things that pop up and go away.</summary>
    public static void Panel(Window window, UIElement content, Thickness padding)
    {
        (window.WindowStyle, window.ResizeMode, window.ShowInTaskbar, window.Topmost) = (WindowStyle.None, ResizeMode.NoResize, false, true);
        (window.Foreground, window.FontFamily, window.FontSize) = (new SolidColorBrush(Color.FromRgb(0x0E, 0x10, 0x24)), new FontFamily("Segoe UI Variable Text, Segoe UI"), 14);
        window.Content = Ground(new Border { Padding = padding, Child = content });
        GlassWindow.Sharpen(window);
        window.SourceInitialized += (_, _) => GlassWindow.Round(window);
    }

    public static Brush Rim(Color accent) => new LinearGradientBrush(
    [
        new GradientStop(Color.FromArgb(200, accent.R, accent.G, accent.B), 0),
        new GradientStop(Color.FromArgb(50, accent.R, accent.G, accent.B), 0.5),
        new GradientStop(Color.FromArgb(120, accent.R, accent.G, accent.B), 1),
    ], new Point(0, 0), new Point(1, 1));
}
