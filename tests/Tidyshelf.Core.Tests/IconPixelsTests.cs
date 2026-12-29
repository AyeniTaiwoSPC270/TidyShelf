using Tidyshelf.Core.Desktop;

namespace Tidyshelf.Core.Tests;

public class IconPixelsTests
{
    private static byte[] Pixels(params (byte B, byte G, byte R, byte A)[] p) => [.. p.SelectMany(x => new[] { x.B, x.G, x.R, x.A })];

    [Fact]
    public void Colour_stronger_than_its_alpha_means_the_colour_was_not_multiplied()
    {
        Assert.True(IconPixels.IsStraightAlpha(Pixels((255, 0, 0, 255), (200, 0, 0, 90))));
        Assert.False(IconPixels.IsStraightAlpha(Pixels((255, 0, 0, 255), (90, 0, 0, 90), (0, 0, 0, 0))));
    }

    [Fact]
    public void Colour_left_under_fully_clear_pixels_is_ignored()
        => Assert.False(IconPixels.IsStraightAlpha(Pixels((255, 255, 255, 0), (90, 0, 0, 90))));

    [Theory]
    [InlineData(48, false)]
    [InlineData(200, true)]
    public void A_small_icon_lost_in_a_large_picture_is_noticed(int drawn, bool fills)
    {
        const int size = 256;
        var bits = new byte[size * size * 4];
        for (var y = 0; y < drawn; y++)
            for (var x = 0; x < drawn; x++) bits[(y * size + x) * 4 + 3] = 255;

        Assert.Equal(fills, IconPixels.Fills(bits, size, size));
    }
}
