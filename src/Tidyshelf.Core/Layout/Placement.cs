using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Geometry;

public static class Placement
{
    public static bool Overlaps(Rect a, Rect b) =>
        a.X < b.X + b.W && b.X < a.X + a.W && a.Y < b.Y + b.H && b.Y < a.Y + a.H;

    private static double Area(Rect a, Rect b) =>
        Math.Max(0, Math.Min(a.X + a.W, b.X + b.W) - Math.Max(a.X, b.X)) *
        Math.Max(0, Math.Min(a.Y + a.H, b.Y + b.H) - Math.Max(a.Y, b.Y));

    private static double Distance(Rect a, Rect b) =>
        Math.Pow(a.X + a.W / 2 - b.X - b.W / 2, 2) + Math.Pow(a.Y + a.H / 2 - b.Y - b.H / 2, 2);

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
