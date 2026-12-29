using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Boxes;

internal partial class BoxWindow
{
    /// <summary>Puts a backplate behind an icon in a box. Real desktop icons are not changed.</summary>
    private UIElement Decorate(UIElement icon)
    {
        var (radius, fill) = Style_.Icons switch
        {
            IconStyle.Tile => (10d, Gradient("#FFFFFF", "#E4E7EE")),
            IconStyle.Squircle => (16d, Gradient("#5B7CFA", "#8A4FD6")),
            IconStyle.Circle => (24d, Gradient("#FFFFFF", "#E4E7EE")),
            IconStyle.Square => (0d, Gradient("#FFFFFF", "#E4E7EE")),
            _ => (0d, null),
        };
        if (fill == null) return icon;
        return new Border { Width = 48, Height = 48, CornerRadius = new CornerRadius(radius), Background = fill, Child = icon };
    }

    private static Brush Gradient(string from, string to) =>
        new LinearGradientBrush((Color)ColorConverter.ConvertFromString(from), (Color)ColorConverter.ConvertFromString(to), 90);
}
