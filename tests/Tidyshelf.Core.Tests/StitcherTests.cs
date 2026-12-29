using Tidyshelf.Core.Screenshots;

namespace Tidyshelf.Core.Tests;

public class StitcherTests
{
    // A 2-pixel-wide "page" whose row n has the value n.
    private static Frame Rows(params int[] values) => new(2, values.SelectMany(v => new[] { v, v }).ToArray());

    [Fact]
    public void Finds_known_overlap() => Assert.Equal(2, Stitcher.FindOverlap(Rows(1, 2, 3, 4), Rows(3, 4, 5, 6)));

    [Fact]
    public void No_overlap_returns_zero() => Assert.Equal(0, Stitcher.FindOverlap(Rows(1, 2, 3), Rows(7, 8, 9)));

    [Fact]
    public void Identical_frames_mean_end_of_page() => Assert.Equal(3, Stitcher.FindOverlap(Rows(1, 2, 3), Rows(1, 2, 3)));

    [Fact]
    public void Append_adds_only_new_rows() =>
        Assert.Equal(Rows(1, 2, 3, 4, 5).Pixels, Stitcher.Append(Rows(1, 2, 3, 4), Rows(3, 4, 5), 2).Pixels);
}
