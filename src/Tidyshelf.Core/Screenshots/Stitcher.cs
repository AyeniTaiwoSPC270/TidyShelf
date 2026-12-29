namespace Tidyshelf.Core.Screenshots;

/// <summary>A captured picture, row by row.</summary>
public record Frame(int Width, int[] Pixels)
{
    public int Height => Width == 0 ? 0 : Pixels.Length / Width;

    public ReadOnlySpan<int> Row(int y) => Pixels.AsSpan(y * Width, Width);
}

public static class Stitcher
{
    /// <summary>How many rows at the top of <paramref name="next"/> repeat the bottom of <paramref name="previous"/>.</summary>
    public static int FindOverlap(Frame previous, Frame next)
    {
        if (previous.Width != next.Width) return 0;
        for (var rows = Math.Min(previous.Height, next.Height); rows > 0; rows--)
        {
            var start = previous.Height - rows;
            var y = 0;
            while (y < rows && previous.Row(start + y).SequenceEqual(next.Row(y))) y++;
            if (y == rows) return rows;
        }
        return 0;
    }

    public static Frame Append(Frame page, Frame next, int overlap) =>
        page with { Pixels = [.. page.Pixels, .. next.Pixels.AsSpan(overlap * next.Width)] };
}
