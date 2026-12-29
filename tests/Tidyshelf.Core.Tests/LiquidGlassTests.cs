using Tidyshelf.Core.Looks;

namespace Tidyshelf.Core.Tests;

public class LiquidGlassTests
{
    private const int Size = 200;
    private static readonly GlassLook Clear = new(Radius: 30, Bevel: 16, Margin: 0, Tint: 0xFFFFFF, TintAmount: 0, Lift: 0);

    private static GlassBackdrop Picture(Func<int, int, byte> grey)
    {
        var bits = new byte[Size * Size * 4];
        for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
            {
                var i = (y * Size + x) * 4;
                bits[i] = bits[i + 1] = bits[i + 2] = grey(x, y);
                bits[i + 3] = 255;
            }
        return new GlassBackdrop(bits, Size, Size);
    }

    private static byte At(byte[] pane, int width, int x, int y, int channel = 1) => pane[(y * width + x) * 4 + channel];

    [Fact]
    public void Corners_are_cut_and_the_middle_is_solid()
    {
        var pane = LiquidGlass.Render(Picture((_, _) => 100), 20, 20, 120, 100, Clear);

        Assert.Equal(0, At(pane, 120, 0, 0, 3));
        Assert.Equal(255, At(pane, 120, 60, 50, 3));
    }

    [Fact]
    public void Fine_detail_behind_the_middle_is_blurred_away()
    {
        var pane = LiquidGlass.Render(Picture((x, _) => (byte)(x % 4 < 2 ? 0 : 200)), 20, 20, 120, 100, Clear);

        var row = Enumerable.Range(50, 20).Select(x => (int)At(pane, 120, x, 50)).ToList();
        Assert.True(row.Max() - row.Min() < 12, $"{row.Min()} to {row.Max()}");
    }

    [Fact]
    public void The_edge_bends_what_is_behind_it_towards_the_middle()
    {
        // Dark on the left, bright from 34 on. The glass starts at 20, so its left edge covers only dark.
        var pane = LiquidGlass.Render(Picture((x, _) => (byte)(x < 34 ? 0 : 200)), 20, 20, 120, 100, Clear with { Shine = 0 });

        Assert.True(At(pane, 120, 1, 50) > 120, "the edge should show what lies further in");
        Assert.True(At(pane, 120, 9, 50) < At(pane, 120, 1, 50), "and bend less with depth");
    }

    [Fact]
    public void Glass_partly_off_the_picture_is_still_drawn()
    {
        var pane = LiquidGlass.Render(Picture((_, _) => 100), -40, 170, 120, 100, Clear);

        Assert.Equal(255, At(pane, 120, 60, 50, 3));
    }

    [Fact]
    public void Without_a_picture_the_glass_is_see_through()
    {
        var pane = LiquidGlass.Render(null, 0, 0, 120, 100, Clear with { TintAmount = 0.2, Lift = 0.1 });

        Assert.InRange(At(pane, 120, 60, 50, 3), 20, 200);
    }

    [Theory]
    [InlineData(30, true)]
    [InlineData(235, false)]
    public void Text_is_white_on_dark_glass_and_dark_on_bright_glass(byte grey, bool white) =>
        Assert.Equal(white, LiquidGlass.WantsWhiteText(LiquidGlass.Brightness(Picture((_, _) => grey), 20, 20, 120, 100), Clear));

    [Theory]
    [InlineData(20)]
    [InlineData(235)]
    public void Glass_for_white_controls_is_only_darkened_as_far_as_needed(byte grey)
    {
        var light = LiquidGlass.Brightness(Picture((_, _) => grey), 20, 20, 120, 100);

        var look = LiquidGlass.ForWhiteText(Clear with { Tint = 0x10143A, TintAmount = 0.1 }, light);

        if (grey == 20) Assert.Equal(0.1, look.TintAmount);
        else Assert.InRange(LiquidGlass.Under(light, look), 100, 130);
    }

    [Fact]
    public void The_shadow_falls_to_the_lower_right()
    {
        var pane = LiquidGlass.Render(Picture((_, _) => 100), 20, 20, 160, 140, Clear with { Margin = 20, Iris = 0 });

        Assert.True(At(pane, 160, 80, 126, 3) > At(pane, 160, 80, 13, 3), "darker below than above");
        Assert.True(At(pane, 160, 146, 70, 3) > At(pane, 160, 13, 70, 3), "darker right than left");
        Assert.Equal(0, At(pane, 160, 0, 0, 3));
    }

    [Fact]
    public void Rainbow_light_colours_the_rim_but_not_the_middle()
    {
        var pane = LiquidGlass.Render(Picture((_, _) => 100), 20, 20, 160, 140, Clear with { Margin = 20, Iris = 1 });

        int Spread(int x, int y) => Enumerable.Range(0, 3).Max(c => At(pane, 160, x, y, c)) - Enumerable.Range(0, 3).Min(c => At(pane, 160, x, y, c));
        Assert.Equal(0, Spread(80, 70));
        Assert.True(Enumerable.Range(40, 80).Max(x => Spread(x, 118)) > 20);
    }

    [Fact]
    public void Darkened_glass_takes_the_colour_behind_it()
    {
        var green = new GlassBackdrop(Enumerable.Range(0, 200 * 160).SelectMany(_ => new byte[] { 60, 220, 60, 255 }).ToArray(), 200, 160);

        var tint = LiquidGlass.DeepColour(green, 20, 20, 120, 100);

        Assert.True((tint >> 8 & 255) > 2 * (tint & 255), $"{tint:X6}");
        Assert.True((tint >> 8 & 255) < 100, $"{tint:X6}");
    }
}
