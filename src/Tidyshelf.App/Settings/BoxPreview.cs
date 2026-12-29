using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.SettingsUi;

/// <summary>A drawing of a box in a given style, for the pages that change how boxes look.</summary>
internal static class BoxPreview
{
    private static readonly (string Back, string Icon)[] Samples =
        [("#3D7BFF", Icons.Folder), ("#22A873", Icons.Chat), ("#F08A4B", Icons.Picture), ("#9B5CF0", Icons.File), ("#18A6C4", Icons.Spark), ("#E0567A", Icons.Note)];

    public static FrameworkElement Box(BoxStyle style, string? title, double width, double height, int icons, double iconSize = 34)
    {
        var look = LiquidPane.Look(style) with { Bevel = 11, Margin = 9 };
        if (look.Radius > 0) look = look with { Radius = 18 };
        // The sample pictures are of middling brightness, so only the glass colour decides here.
        Brush ink = Core.Looks.LiquidGlass.WantsWhiteText(130, look) ? Brushes.White : new SolidColorBrush(Color.FromRgb(16, 22, 61));
        var body = new StackPanel();
        if (title != null)
            body.Children.Add(new TextBlock
            {
                Text = title, Foreground = ink, FontFamily = new FontFamily(style.TitleFont), FontSize = style.TitleSize * iconSize / 38,
                FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 6),
            });
        var grid = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var (back, icon) in Samples.Take(icons)) grid.Children.Add(Icon(style.Icons, back, icon, iconSize));
        body.Children.Add(grid);
        return new LiquidPane { Width = width, Height = height, Glass = look, Child = new Border { Child = body, Padding = new Thickness(8), ClipToBounds = true } };
    }

    public static FrameworkElement Icon(IconStyle style, string back, string icon, double size)
    {
        var colour = new SolidColorBrush(Parse(back, "#3D7BFF"));
        var radius = size * style switch { IconStyle.Squircle => .36, IconStyle.Circle => .5, IconStyle.Square => 0, _ => .22 };
        Brush fill = style switch
        {
            IconStyle.Original => colour,
            IconStyle.Squircle => new LinearGradientBrush(Color.FromRgb(91, 124, 250), Color.FromRgb(138, 79, 214), 90),
            _ => Brushes.White,
        };
        var stroke = style is IconStyle.Original or IconStyle.Squircle ? Brushes.White : colour;
        return new Border { Width = size, Height = size, CornerRadius = new CornerRadius(radius), Background = fill, Margin = new Thickness(size * .13), Child = Icons.Get(icon, size * .6, stroke) };
    }

    private static readonly Dictionary<(string, double, double), Core.Looks.GlassBackdrop> Stages = [];

    /// <summary>Something wallpaper-like for a preview to sit on.</summary>
    public static Border Scene(UIElement content, double width, double height, string? wallpaper = null)
    {
        var scene = new Border { Width = width, Height = height, CornerRadius = new CornerRadius(14), Child = content };
        var picture = wallpaper == null ? null : Wallpapers.BuiltIn.Thumbnail(wallpaper);
        Brush paint = picture == null ? GlassBrushes.Backdrop() : new ImageBrush(picture) { Stretch = Stretch.UniformToFill };
        scene.Background = paint;
        var key = (wallpaper ?? "", width, height);
        const double scale = 1;
        if (!Stages.TryGetValue(key, out var stage))
        {
            var visual = new DrawingVisual();
            using (var draw = visual.RenderOpen()) draw.DrawRectangle(paint, null, new System.Windows.Rect(0, 0, width, height));
            var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap((int)width, (int)height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var bits = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
            bitmap.CopyPixels(bits, bitmap.PixelWidth * 4, 0);
            Stages[key] = stage = new(bits, bitmap.PixelWidth, bitmap.PixelHeight, blur: 5);
        }
        scene.SetValue(LiquidPane.Stage, new LiquidPane.StagePicture(scene, stage, scale));
        return scene;
    }

    public static Color Parse(string text, string otherwise)
    {
        try { return (Color)ColorConverter.ConvertFromString(text); }
        catch (FormatException) { return (Color)ColorConverter.ConvertFromString(otherwise); }
    }
}
