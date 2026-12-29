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

    public static Border Box(BoxStyle style, string? title, double width, double height, int icons, double iconSize = 34)
    {
        var tint = Parse(style.Color, "#10143A");
        tint.A = (byte)Math.Clamp(style.Opacity * 255, 1, 255);
        Brush ink = Glass.NeedsDarkText(style) ? new SolidColorBrush(Color.FromRgb(16, 22, 61)) : Brushes.White;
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
        return new Border
        {
            Width = width, Height = height, Child = body, Padding = new Thickness(8), ClipToBounds = true,
            CornerRadius = new CornerRadius(style.RoundedCorners ? 16 : 0), Background = GlassBrushes.Fill(tint),
            BorderBrush = GlassBrushes.Rim(Parse(style.Accent, "#FFFFFF")), BorderThickness = new Thickness(style.Border ? 1.2 : 0),
        };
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

    /// <summary>Something wallpaper-like for a preview to sit on.</summary>
    public static Border Scene(UIElement content, double width, double height, string? wallpaper = null) => new()
    {
        Width = width, Height = height, CornerRadius = new CornerRadius(12), Child = content,
        Background = wallpaper != null && Wallpapers.BuiltIn.Thumbnail(wallpaper) is { } picture
            ? new ImageBrush(picture) { Stretch = Stretch.UniformToFill } : GlassBrushes.Backdrop(),
    };

    public static Color Parse(string text, string otherwise)
    {
        try { return (Color)ColorConverter.ConvertFromString(text); }
        catch (FormatException) { return (Color)ColorConverter.ConvertFromString(otherwise); }
    }
}
