using System.Globalization;
using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Looks;

public enum GlassFinish { Clear, Frost, Night }

/// <summary>The three ready-made glass looks. Each is only a colour and an opacity, so it stays editable.</summary>
public static class Glass
{
    private static (string Colour, double Opacity) Values(GlassFinish finish) => finish switch
    {
        GlassFinish.Clear => ("#FFFFFF", 0.10),
        GlassFinish.Frost => ("#F4F6FF", 0.70),
        _ => ("#10143A", 0.62),
    };

    public static void Apply(BoxStyle style, GlassFinish finish)
    {
        (style.Color, style.Opacity) = Values(finish);
        style.Glass = true;
    }

    public static GlassFinish? FinishOf(BoxStyle style)
    {
        foreach (var finish in Enum.GetValues<GlassFinish>())
            if (Values(finish) is var (colour, opacity) && style.Color.Equals(colour, StringComparison.OrdinalIgnoreCase) && Math.Abs(style.Opacity - opacity) < 0.001)
                return finish;
        return null;
    }

    /// <summary>White text is unreadable on a pale box that hides most of the wallpaper.</summary>
    public static bool NeedsDarkText(BoxStyle style)
    {
        var hex = style.Color.TrimStart('#');
        if (hex.Length == 8) hex = hex[2..];
        if (hex.Length != 6 || !int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb)) return false;
        var light = 0.299 * (rgb >> 16) + 0.587 * ((rgb >> 8) & 255) + 0.114 * (rgb & 255);
        return light > 150 && style.Opacity >= 0.45;
    }
}
