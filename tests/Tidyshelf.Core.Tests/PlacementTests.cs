using Tidyshelf.Core.Geometry;
using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Tests;

public class PlacementTests
{
    private static readonly Rect Screen = new(0, 0, 1920, 1080);

    private static bool Inside(Rect r, Rect s) => r.X >= s.X && r.Y >= s.Y && r.X + r.W <= s.X + s.W && r.Y + r.H <= s.Y + s.H;

    [Fact]
    public void Offscreen_box_is_brought_onscreen()
    {
        var result = Placement.Clamp(new Rect(3000, -500, 300, 200), [Screen]);
        Assert.True(Inside(result, Screen));
        Assert.Equal((300, 200), (result.W, result.H));
    }

    [Fact]
    public void Oversized_box_is_shrunk_to_the_screen() =>
        Assert.Equal(Screen, Placement.Clamp(new Rect(-10, -10, 4000, 4000), [Screen]));

    [Fact]
    public void Snap_aligns_edges_within_8px()
    {
        var result = Placement.Snap(new Rect(308, 5, 100, 100), [new Rect(100, 0, 200, 100)]);
        Assert.Equal((300, 0), (result.X, result.Y));
    }

    [Fact]
    public void Snap_ignores_9px()
    {
        var moving = new Rect(309, 500, 100, 100);
        Assert.Equal(moving, Placement.Snap(moving, [new Rect(100, 0, 200, 100)]));
    }

    [Fact]
    public void SizeToCells_rounds_to_nearest_at_least_one() =>
        Assert.Equal(new Rect(5, 5, 160, 90), Placement.SizeToCells(new Rect(5, 5, 190, 10), 80, 90));

    [Fact]
    public void Avoid_returns_non_overlapping_rect()
    {
        Rect[] occupied = [new(0, 0, 200, 200), new(200, 0, 100, 100)];
        var result = Placement.Avoid(new Rect(50, 50, 300, 200), occupied, Screen);
        Assert.True(Inside(result, Screen));
        Assert.All(occupied, o => Assert.False(Placement.Overlaps(result, o)));
    }

    [Fact]
    public void ResolutionKey_differs_between_1080p_and_768p() =>
        Assert.NotEqual(Placement.ResolutionKey([Screen]), Placement.ResolutionKey([new Rect(0, 0, 1366, 768)]));

    [Theory]
    [InlineData(Side.Right | Side.Bottom, 40, 30, 100, 100, 340, 230)]
    [InlineData(Side.Right, 40, 30, 100, 100, 340, 200)]
    // The opposite edge stays where it is.
    [InlineData(Side.Left | Side.Top, 40, 30, 140, 130, 260, 170)]
    [InlineData(Side.Left, 40, 30, 140, 100, 260, 200)]
    // Never smaller than allowed, and then the box does not slide along.
    [InlineData(Side.Left | Side.Top, 900, 900, 220, 220, 180, 80)]
    [InlineData(Side.Right | Side.Bottom, -900, -900, 100, 100, 180, 80)]
    public void Resizing_moves_only_the_dragged_sides(Side side, double dx, double dy, double x, double y, double w, double h) =>
        Assert.Equal(new Rect(x, y, w, h), Placement.Resize(new Rect(100, 100, 300, 200), side, dx, dy, 180, 80));
}
