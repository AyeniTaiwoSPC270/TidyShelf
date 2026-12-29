namespace Tidyshelf.Core.Desktop;

/// <summary>Questions about 32-bit pixels (blue, green, red, alpha) that Windows answers differently per icon.</summary>
public static class IconPixels
{
    /// <summary>
    /// Whether colours are stored as they are, rather than already multiplied by alpha. Reading one as
    /// the other makes soft edges hard and jagged. Multiplied colours can never be above their alpha.
    /// </summary>
    public static bool IsStraightAlpha(byte[] bits)
    {
        for (var i = 0; i + 3 < bits.Length; i += 4)
        {
            var alpha = bits[i + 3];
            if (alpha != 0 && (bits[i] > alpha || bits[i + 1] > alpha || bits[i + 2] > alpha)) return true;
        }
        return false;
    }

    /// <summary>False when a small icon sits alone in a large empty picture, as old icons do.</summary>
    public static bool Fills(byte[] bits, int width, int height)
    {
        int left = width, top = height, right = -1, bottom = -1;
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                if (bits[(y * width + x) * 4 + 3] == 0) continue;
                (left, right, top, bottom) = (Math.Min(left, x), Math.Max(right, x), Math.Min(top, y), Math.Max(bottom, y));
            }
        return Math.Max((right - left + 1) / (double)width, (bottom - top + 1) / (double)height) > 0.6;
    }
}
