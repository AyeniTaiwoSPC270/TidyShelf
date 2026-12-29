using Tidyshelf.Core.Geometry;
using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Tests;

public class FreeSpotTests
{
    private static readonly Rect[] Screen = [new(0, 0, 1000, 600)];

    [Fact]
    public void Starts_at_the_top_right()
    {
        var spot = Placement.FreeSpot(200, 100, Screen, []);

        Assert.Equal(new Rect(770, 30, 200, 100), spot);
    }

    [Fact]
    public void Ten_in_a_row_never_cover_each_other()
    {
        var taken = new List<Rect>();
        for (var i = 0; i < 10; i++) taken.Add(Placement.FreeSpot(200, 150, Screen, taken));

        foreach (var a in taken)
            Assert.Equal(1, taken.Count(b => Placement.Overlaps(a, b)));
    }

    [Fact]
    public void A_full_screen_still_gives_a_spot_on_it()
    {
        var spot = Placement.FreeSpot(200, 100, Screen, [new Rect(0, 0, 1000, 600)]);

        Assert.Equal(new Rect(770, 30, 200, 100), spot);
    }
}
