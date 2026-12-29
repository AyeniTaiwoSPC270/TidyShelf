namespace Tidyshelf.Core.Looks;

/// <param name="Radius">Corner radius, in pixels like every length here.</param>
/// <param name="Bevel">How far in from the edge the glass is curved, and so bends light.</param>
/// <param name="Margin">Room around the glass for its shadow. The pane is drawn inside it.</param>
/// <param name="Tint">0xRRGGBB, mixed in by <paramref name="TintAmount"/>.</param>
/// <param name="Lift">How much white is in the glass itself.</param>
/// <param name="Shine">Strength of the lit edges. 1 is normal.</param>
/// <param name="Iris">How much rainbow is in the lit edges and in the light that falls through the glass.</param>
public sealed record GlassLook(double Radius, double Bevel, double Margin, int Tint, double TintAmount, double Lift = 0.07, double Shine = 1, double Iris = 0.55);

/// <summary>What lies behind the glass, prepared once: nearly sharp for the edges and blurred for the middle.</summary>
public sealed class GlassBackdrop
{
    public int Width { get; }
    public int Height { get; }
    internal byte[] Sharp { get; }
    internal byte[] Soft { get; }

    /// <param name="bgra">Four bytes a pixel: blue, green, red and one that is ignored.</param>
    public GlassBackdrop(byte[] bgra, int width, int height, int blur = 9)
    {
        (Width, Height) = (width, height);
        Sharp = Blur(bgra, width, height, 1, 1);
        Soft = Blur(bgra, width, height, blur, 3);
    }

    /// <summary>A few box blurs in a row, which together look like a smooth one.</summary>
    private static byte[] Blur(byte[] source, int width, int height, int radius, int passes)
    {
        var from = (byte[])source.Clone();
        var to = new byte[source.Length];
        for (var pass = 0; pass < passes; pass++)
        {
            Lines(from, to, height, width, width * 4, 4, radius);
            Lines(to, from, width, height, 4, width * 4, radius);
        }
        return from;
    }

    private static void Lines(byte[] from, byte[] to, int lines, int length, int lineStep, int step, int radius) => Parallel.For(0, lines, line =>
    {
        var start = line * lineStep;
        for (var c = 0; c < 3; c++)
        {
            int At(int i) => from[start + Math.Clamp(i, 0, length - 1) * step + c];
            var sum = 0;
            for (var i = -radius; i <= radius; i++) sum += At(i);
            for (var i = 0; i < length; i++)
            {
                to[start + i * step + c] = (byte)(sum / (2 * radius + 1));
                sum += At(i + radius + 1) - At(i - radius);
            }
        }
    });
}

/// <summary>
/// Draws a pane of liquid glass: blurred in the middle, bending what is behind it at the curved
/// edge with a little colour fringe, lit from the top left, and casting a soft shadow.
/// </summary>
public static class LiquidGlass
{
    private const double LightX = -0.5, LightY = -0.866;

    /// <summary>Blue, green, red and alpha, already multiplied, for the pane's whole rectangle including its margin.</summary>
    /// <param name="x">Where the rectangle's left edge is on the backdrop. It may lie partly outside.</param>
    public static byte[] Render(GlassBackdrop? behind, int x, int y, int width, int height, GlassLook look)
    {
        var bits = new byte[width * height * 4];
        double left = look.Margin, top = look.Margin, w = width - 2 * look.Margin, h = height - 2 * look.Margin;
        if (w <= 2 || h <= 2) return bits;
        var radius = Math.Min(look.Radius, Math.Min(w, h) / 2);
        var bevel = Math.Min(look.Bevel, Math.Min(w, h) / 2);
        double tintR = look.Tint >> 16 & 255, tintG = look.Tint >> 8 & 255, tintB = look.Tint & 255;

        Parallel.For(0, height, row =>
        {
            Span<double> colour = stackalloc double[3], light = stackalloc double[3];
            for (var column = 0; column < width; column++)
            {
                double px = column + 0.5 - left, py = row + 0.5 - top;
                var depth = Depth(px, py, w, h, radius, out var nx, out var ny);
                var cover = Math.Clamp(depth + 0.5, 0, 1);
                var i = (row * width + column) * 4;

                // The shadow falls to the lower right. Next to that edge some light comes through the glass.
                double shade = 0, spill = 0;
                if (cover < 1 && look.Margin > 0)
                {
                    var away = -Depth(px - look.Margin * 0.3, py - look.Margin * 0.4, w, h, radius, out _, out _) / (look.Margin * 0.6);
                    shade = away >= 1 ? 0 : 0.32 * Math.Pow(1 - Math.Max(0, away), 1.6);
                    var through = Math.Max(0, 0.6 * nx + 0.8 * ny);
                    spill = look.Shine * look.Iris * 1.25 * through * through * through * Math.Pow(Math.Clamp(1 + depth / (look.Margin * 0.6), 0, 1), 2);
                }
                Rainbow((px / w + py / h) * 0.5, look.Iris, light);
                if (cover <= 0)
                {
                    for (var c = 0; c < 3; c++) bits[i + c] = (byte)(light[c] * spill);
                    bits[i + 3] = (byte)(255 * (spill + shade * (1 - spill)));
                    continue;
                }

                // 1 at the very edge, 0 where the glass becomes flat; the curve is part of a circle.
                var edge = Math.Clamp(1 - Math.Max(0, depth) / bevel, 0, 1);
                var bend = 1 - Math.Sqrt(1 - edge * edge);
                double body = 1;
                if (behind != null)
                {
                    var crisp = edge * edge * (3 - 2 * edge) * 0.85;
                    for (var c = 0; c < 3; c++)
                    {
                        // Each colour bends by its own amount, which gives the thin rainbow of real glass.
                        var shift = bend * bevel * 2.0 * (1 + (1 - c) * 0.10);
                        double sx = x + column - nx * shift, sy = y + row - ny * shift;
                        colour[c] = Sample(behind.Soft, behind, sx, sy, c) * (1 - crisp) + (crisp > 0 ? Sample(behind.Sharp, behind, sx, sy, c) * crisp : 0);
                    }
                    var grey = 0.114 * colour[0] + 0.587 * colour[1] + 0.299 * colour[2];
                    for (var c = 0; c < 3; c++) colour[c] = grey + (colour[c] - grey) * 1.18;
                    Mix(colour, tintB, tintG, tintR, look.TintAmount);
                    Mix(colour, 255, 255, 255, look.Lift);
                }
                else
                {
                    body = 1 - (1 - look.TintAmount) * (1 - look.Lift);
                    var white = body == 0 ? 0 : look.Lift / body;
                    (colour[0], colour[1], colour[2]) = (tintB + (255 - tintB) * white, tintG + (255 - tintG) * white, tintR + (255 - tintR) * white);
                }

                // Light runs along the edges that face it, and again where it leaves on the far side.
                var facing = nx * LightX + ny * LightY;
                var lit = Math.Pow(Math.Abs(facing), 1.6) * (facing > 0 ? 1 : 0.8);
                var line = Math.Clamp(1.9 - depth, 0, 1) * (0.30 + 0.65 * lit);
                var glow = edge * edge * 0.46 * lit;
                var sheen = 0.10 * Math.Pow(Math.Clamp(1 - py / Math.Min(h, 120), 0, 1), 2);
                var lift = Math.Clamp(look.Shine * (1 - (1 - line) * (1 - glow)), 0, 1);
                sheen *= look.Shine;
                // A thin darker band inside the rim makes the edge read as thick.
                var dark = look.Shine * 0.16 * Math.Exp(-Math.Pow((depth - bevel * 0.55) / (bevel * 0.22), 2)) * (0.4 + 0.6 * (1 - lit));
                Mix(colour, 0, 0, 0, dark);
                Mix(colour, 255, 255, 255, sheen);
                Mix(colour, light[0], light[1], light[2], lift);
                var alpha = 1 - (1 - body) * (1 - lift) * (1 - sheen) * (1 - dark);

                var solid = alpha * cover;
                var rest = (1 - cover) * spill;
                bits[i + 3] = (byte)(255 * (solid + rest + shade * (1 - cover) * (1 - spill)));
                for (var c = 0; c < 3; c++) bits[i + c] = (byte)Math.Clamp(colour[c] * solid + light[c] * rest, 0, bits[i + 3]);
            }
        });
        return bits;
    }

    /// <summary>How bright the backdrop is behind a pane, from 0 to 255.</summary>
    public static double Brightness(GlassBackdrop? behind, int x, int y, int width, int height)
    {
        // Unknown. Most wallpapers are darker than they are bright, and white text has a shadow.
        if (behind == null) return 90;
        double sum = 0, count = 0;
        for (var row = height / 8; row < height; row += Math.Max(1, height / 12))
            for (var column = width / 8; column < width; column += Math.Max(1, width / 12))
            {
                sum += Grey(Sample(behind.Soft, behind, x + column, y + row, 2), Sample(behind.Soft, behind, x + column, y + row, 1), Sample(behind.Soft, behind, x + column, y + row, 0));
                count++;
            }
        return count == 0 ? 90 : sum / count;
    }

    private static double Grey(double r, double g, double b) => 0.299 * r + 0.587 * g + 0.114 * b;
    private static double Grey(int colour) => Grey(colour >> 16 & 255, colour >> 8 & 255, colour & 255);

    /// <summary>The brightness of the glass itself, once its tint is mixed with what is behind it.</summary>
    public static double Under(double brightness, GlassLook look)
    {
        var light = brightness + (Grey(look.Tint) - brightness) * look.TintAmount;
        return light + (255 - light) * look.Lift;
    }

    /// <summary>Whether white text reads better than dark text on this glass.</summary>
    public static bool WantsWhiteText(double brightness, GlassLook look) => Under(brightness, look) < 165;

    /// <summary>A deep version of the average colour behind a pane, to darken glass without turning it grey.</summary>
    public static int DeepColour(GlassBackdrop behind, int x, int y, int width, int height)
    {
        var tint = 0;
        for (var c = 0; c < 3; c++)
        {
            double sum = 0;
            for (var n = 0; n < 64; n++) sum += Sample(behind.Soft, behind, x + width * (n % 8 + 0.5) / 8, y + height * (n / 8 + 0.5) / 8, c);
            tint |= (int)(sum / 64 * 0.3) << 8 * c;
        }
        return tint;
    }

    /// <summary>The same glass with just enough more of its (dark) tint for white text to read well.</summary>
    public static GlassLook ForWhiteText(GlassLook look, double brightness)
    {
        const double wanted = 115;
        var tint = Grey(look.Tint);
        return brightness <= wanted || tint >= wanted ? look
            : look with { TintAmount = Math.Max(look.TintAmount, (brightness - wanted) / (brightness - tint)) };
    }

    /// <summary>White that drifts through cyan, violet, pink and peach along the glass (as blue, green, red).</summary>
    private static void Rainbow(double along, double amount, Span<double> light)
    {
        var at = Math.Clamp(along, 0, 0.9999) * (Colours.Length - 1);
        var (a, b) = (Colours[(int)at], Colours[(int)at + 1]);
        for (var c = 0; c < 3; c++)
        {
            double from = a >> 8 * c & 255, to = b >> 8 * c & 255;
            light[c] = 255 + (from + (to - from) * (at - (int)at) - 255) * amount;
        }
    }

    private static readonly int[] Colours = [0xFFFFFF, 0xE9D5FF, 0xFFFFFF, 0x7DF3EA, 0xB69CFF, 0xFF9BE6, 0xFFC79A];

    private static void Mix(Span<double> colour, double b, double g, double r, double by)
    {
        colour[0] += (b - colour[0]) * by;
        colour[1] += (g - colour[1]) * by;
        colour[2] += (r - colour[2]) * by;
    }

    /// <summary>Distance in from the edge of a rounded rectangle (negative outside), and the direction out of it.</summary>
    private static double Depth(double x, double y, double w, double h, double radius, out double nx, out double ny)
    {
        double cx = x - w / 2, cy = y - h / 2;
        double qx = Math.Abs(cx) - (w / 2 - radius), qy = Math.Abs(cy) - (h / 2 - radius);
        double sideX = cx < 0 ? -1 : 1, sideY = cy < 0 ? -1 : 1;
        if (qx > 0 && qy > 0)
        {
            var length = Math.Sqrt(qx * qx + qy * qy);
            (nx, ny) = (sideX * qx / length, sideY * qy / length);
            return radius - length;
        }
        if (qx > qy) (nx, ny) = (sideX, 0);
        else (nx, ny) = (0, sideY);
        return radius - Math.Max(qx, qy);
    }

    private static double Sample(byte[] bits, GlassBackdrop size, double x, double y, int channel)
    {
        x = Math.Clamp(x, 0, size.Width - 1);
        y = Math.Clamp(y, 0, size.Height - 1);
        int x0 = (int)x, y0 = (int)y, x1 = Math.Min(x0 + 1, size.Width - 1), y1 = Math.Min(y0 + 1, size.Height - 1);
        double fx = x - x0, fy = y - y0;
        double At(int px, int py) => bits[(py * size.Width + px) * 4 + channel];
        return (At(x0, y0) * (1 - fx) + At(x1, y0) * fx) * (1 - fy) + (At(x0, y1) * (1 - fx) + At(x1, y1) * fx) * fy;
    }
}
