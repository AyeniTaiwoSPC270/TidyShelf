using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Geometry;

[Flags]
public enum Side { Left = 1, Top = 2, Right = 4, Bottom = 8 }

public static class Placement
{
    /// <summary>Drags one or two sides of a box. The other sides stay where they are.</summary>
    public static Rect Resize(Rect start, Side side, double dx, double dy, double minW, double minH)
    {
        var w = Math.Max(minW, start.W + (side.HasFlag(Side.Right) ? dx : side.HasFlag(Side.Left) ? -dx : 0));
        var h = Math.Max(minH, start.H + (side.HasFlag(Side.Bottom) ? dy : side.HasFlag(Side.Top) ? -dy : 0));
        return new(side.HasFlag(Side.Left) ? start.X + start.W - w : start.X, side.HasFlag(Side.Top) ? start.Y + start.H - h : start.Y, w, h);
    }

    public static bool Overlaps(Rect a, Rect b) =>
        a.X < b.X + b.W && b.X < a.X + a.W && a.Y < b.Y + b.H && b.Y < a.Y + a.H;

    private static double Area(Rect a, Rect b) =>
        Math.Max(0, Math.Min(a.X + a.W, b.X + b.W) - Math.Max(a.X, b.X)) *
        Math.Max(0, Math.Min(a.Y + a.H, b.Y + b.H) - Math.Max(a.Y, b.Y));

    private static double Distance(Rect a, Rect b) =>
        Math.Pow(a.X + a.W / 2 - b.X - b.W / 2, 2) + Math.Pow(a.Y + a.H / 2 - b.Y - b.H / 2, 2);

    /// <summary>
    /// A place for a new window that covers none of the taken ones: down the right edge first,
    /// then the next column to the left. When there is no room it returns the top right.
    /// </summary>
    public static Rect FreeSpot(double w, double h, IReadOnlyList<Rect> screens, IReadOnlyList<Rect> taken)
    {
        const double Margin = 30, Step = 10;
        foreach (var screen in screens)
            for (var x = screen.X + screen.W - w - Margin; x >= screen.X; x -= Step)
                for (var y = screen.Y + Margin; y + h <= screen.Y + screen.H; y += Step)
                {
                    var spot = new Rect(x, y, w, h);
                    if (!taken.Any(t => Overlaps(spot, t))) return spot;
                }
        var first = screens[0];
        return new(first.X + first.W - w - Margin, first.Y + Margin, w, h);
    }

    /// <summary>Moves (and if necessary shrinks) a box so that all of it is on one screen.</summary>
    public static Rect Clamp(Rect box, IReadOnlyList<Rect> screens)
    {
        if (screens.Count == 0) return box;
        var screen = screens.OrderByDescending(s => Area(box, s)).ThenBy(s => Distance(box, s)).First();
        var w = Math.Min(box.W, screen.W);
        var h = Math.Min(box.H, screen.H);
        return new(Math.Clamp(box.X, screen.X, screen.X + screen.W - w), Math.Clamp(box.Y, screen.Y, screen.Y + screen.H - h), w, h);
    }

    /// <summary>Lines the edges of a moving box up with nearby boxes.</summary>
    public static Rect Snap(Rect moving, IReadOnlyList<Rect> others, double threshold = 8)
    {
        double Best(IEnumerable<double> deltas) =>
            deltas.Where(d => Math.Abs(d) <= threshold).OrderBy(Math.Abs).FirstOrDefault();

        var dx = Best(others.SelectMany(o => new[]
        {
            o.X - moving.X, o.X + o.W - moving.X, o.X - (moving.X + moving.W), o.X + o.W - (moving.X + moving.W),
        }));
        var dy = Best(others.SelectMany(o => new[]
        {
            o.Y - moving.Y, o.Y + o.H - moving.Y, o.Y - (moving.Y + moving.H), o.Y + o.H - (moving.Y + moving.H),
        }));
        return moving with { X = moving.X + dx, Y = moving.Y + dy };
    }

    public static Rect SizeToCells(Rect r, double cellW, double cellH)
    {
        double Round(double size, double cell) => Math.Max(1, Math.Round(size / cell, MidpointRounding.AwayFromZero)) * cell;
        return r with { W = Round(r.W, cellW), H = Round(r.H, cellH) };
    }

    /// <summary>The position nearest to the wanted one that covers nothing, or the wanted one if none exists.</summary>
    public static Rect Avoid(Rect box, IReadOnlyList<Rect> occupied, Rect screen)
    {
        var start = Clamp(box, [screen]);
        var xs = occupied.SelectMany(o => new[] { o.X - start.W, o.X + o.W }).Append(start.X).Append(screen.X).Distinct().ToList();
        var ys = occupied.SelectMany(o => new[] { o.Y - start.H, o.Y + o.H }).Append(start.Y).Append(screen.Y).Distinct().ToList();
        return xs.SelectMany(x => ys.Select(y => start with { X = x, Y = y }))
            .Where(c => Clamp(c, [screen]) == c && !occupied.Any(o => Overlaps(c, o)))
            .OrderBy(c => Distance(c, start))
            .FirstOrDefault() ?? start;
    }

    public static string ResolutionKey(IReadOnlyList<Rect> screens) =>
        string.Join("|", screens.OrderBy(s => s.X).ThenBy(s => s.Y)
            .Select(s => FormattableString.Invariant($"{s.W:0}x{s.H:0}@{s.X:0},{s.Y:0}")));
}
