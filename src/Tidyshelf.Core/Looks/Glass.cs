using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Looks;

public enum GlassFinish { Clear, Frost, Night }

/// <summary>The three ready-made glass looks. Each is only a colour and an amount of it, so it stays editable.</summary>
public static class Glass
{
    private static (string Colour, double Opacity) Values(GlassFinish finish) => finish switch
    {
        GlassFinish.Clear => ("#FFFFFF", 0.06),
        GlassFinish.Frost => ("#FFFFFF", 0.45),
        _ => ("#10143A", 0.45),
    };

    public static void Apply(BoxStyle style, GlassFinish finish) => (style.Color, style.Opacity) = Values(finish);

    public static GlassFinish? FinishOf(BoxStyle style)
    {
        foreach (var finish in Enum.GetValues<GlassFinish>())
            if (Is(style, Values(finish))) return finish;
        return null;
    }

    private static bool Is(BoxStyle style, (string Colour, double Opacity) look) =>
        style.Color.Equals(look.Colour, StringComparison.OrdinalIgnoreCase) && Math.Abs(style.Opacity - look.Opacity) < 0.001;

    /// <summary>
    /// Up to 0.3.1 the ready-made looks were mostly solid, because the wallpaper behind was not blurred.
    /// Saved ones become their clear versions. Looks people mixed themselves are not touched.
    /// </summary>
    public static void Upgrade(BoxStyle style)
    {
        if (Is(style, ("#10143A", 0.62)) || Is(style, ("#FFFFFF", 0.10))) Apply(style, GlassFinish.Clear);
        else if (Is(style, ("#F4F6FF", 0.70))) Apply(style, GlassFinish.Frost);
        else if (Theme.BuiltIn.FirstOrDefault(t => new[] { 0.62, 0.64, 0.66, 0.78 }.Any(old => Is(style, (t.Boxes.Color, old)))) is { } theme)
            style.Opacity = theme.Boxes.Opacity;
    }
}
