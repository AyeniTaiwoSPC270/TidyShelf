using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Snapshots;

/// <summary>A drawn preview of box positions. It is not a screen capture, so nothing private is recorded.</summary>
internal static class Thumbnail
{
    public static void Save(AppState state, Func<Box, Core.Model.Rect> boundsFor, string path)
    {
        const double width = 320;
        var screens = Shell.Screens();
        var left = screens.Min(s => s.X);
        var top = screens.Min(s => s.Y);
        var scale = width / (screens.Max(s => s.X + s.W) - left);
        var height = (screens.Max(s => s.Y + s.H) - top) * scale;

        var visual = new DrawingVisual();
        using (var draw = visual.RenderOpen())
        {
            System.Windows.Rect Map(Core.Model.Rect r) => new((r.X - left) * scale, (r.Y - top) * scale, r.W * scale, r.H * scale);
            foreach (var screen in screens) draw.DrawRectangle(Brushes.SlateGray, new Pen(Brushes.Black, 1), Map(screen));
            var page = state.Layout.Pages[Math.Clamp(state.Layout.CurrentPage, 0, state.Layout.Pages.Count - 1)];
            foreach (var box in page.Boxes)
            {
                var area = Map(boundsFor(box));
                draw.DrawRectangle(new SolidColorBrush(Color.FromArgb(220, 30, 36, 48)), new Pen(Brushes.White, 0.5), area);
                var text = new FormattedText(box.Title, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                    new Typeface("Segoe UI"), 9, Brushes.White, 1.0) { MaxTextWidth = Math.Max(1, area.Width - 4), MaxLineCount = 1 };
                draw.DrawText(text, new Point(area.X + 2, area.Y + 1));
            }
        }
        var bitmap = new RenderTargetBitmap((int)width, Math.Max(1, (int)height), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }
}
