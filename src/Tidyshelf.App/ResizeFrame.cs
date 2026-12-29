using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Geometry;
using Rect = Tidyshelf.Core.Model.Rect;

namespace Tidyshelf.App;

/// <summary>Lets a box or widget be resized by any edge or corner, like an ordinary window. A small mark shows where.</summary>
internal static class ResizeFrame
{
    private const double Strip = 8, TopCorner = 14, BottomCorner = 24;

    /// <param name="root">The whole window's content, with room for the shadow around the glass.</param>
    /// <param name="bounds">Where the glass is now.</param>
    /// <param name="widthOnly">True while a box is rolled up.</param>
    public static void Add(Grid root, Size smallest, Func<Rect> bounds, Func<bool> widthOnly, Action<Rect> apply, Action done)
    {
        var area = new Grid { Margin = new Thickness(LiquidPane.Shadow) };
        void Handle(Side side, double width, double height, HorizontalAlignment across, VerticalAlignment down, Cursor cursor)
        {
            // Invisible, but the glass below it is not, so the mouse finds it.
            var handle = new Thumb { Width = width, Height = height, HorizontalAlignment = across, VerticalAlignment = down, Cursor = cursor, Opacity = 0, Focusable = false };
            var (start, from) = (bounds(), Pointer());
            // The pointer's place on the screen is used, because the handle itself moves along with the window.
            handle.DragStarted += (_, _) => (start, from) = (bounds(), Pointer());
            handle.DragDelta += (_, _) =>
            {
                var moved = Pointer() - from;
                apply(Placement.Resize(start, widthOnly() ? side & ~(Side.Top | Side.Bottom) : side, moved.X, moved.Y, smallest.Width, smallest.Height));
            };
            handle.DragCompleted += (_, _) => done();
            area.Children.Add(handle);
        }

        const HorizontalAlignment left = HorizontalAlignment.Left, right = HorizontalAlignment.Right, wide = HorizontalAlignment.Stretch;
        const VerticalAlignment top = VerticalAlignment.Top, bottom = VerticalAlignment.Bottom, tall = VerticalAlignment.Stretch;
        Handle(Side.Left, Strip, double.NaN, left, tall, Cursors.SizeWE);
        Handle(Side.Right, Strip, double.NaN, right, tall, Cursors.SizeWE);
        Handle(Side.Top, double.NaN, Strip, wide, top, Cursors.SizeNS);
        Handle(Side.Bottom, double.NaN, Strip, wide, bottom, Cursors.SizeNS);
        Handle(Side.Left | Side.Top, TopCorner, TopCorner, left, top, Cursors.SizeNWSE);
        Handle(Side.Right | Side.Top, TopCorner, TopCorner, right, top, Cursors.SizeNESW);
        Handle(Side.Left | Side.Bottom, BottomCorner, BottomCorner, left, bottom, Cursors.SizeNESW);
        Handle(Side.Right | Side.Bottom, BottomCorner, BottomCorner, right, bottom, Cursors.SizeNWSE);

        var mark = new System.Windows.Shapes.Path
        {
            // Follows the round corner of the glass.
            Data = Geometry.Parse("M 17,0 A 17,17 0 0 1 0,17"), StrokeThickness = 3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            Stroke = new SolidColorBrush(Color.FromRgb(0x5B, 0x45, 0xE0)), HorizontalAlignment = right, VerticalAlignment = bottom, Margin = new Thickness(0, 0, 8, 8), IsHitTestVisible = false, Opacity = 0,
            Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.White, BlurRadius = 5, ShadowDepth = 0, Opacity = 1 },
        };
        area.Children.Add(mark);
        root.MouseEnter += (_, _) => mark.Opacity = 1;
        root.MouseLeave += (_, _) => mark.Opacity = 0;
        root.Children.Add(area);
    }

    private static Point Pointer()
    {
        var at = System.Windows.Forms.Cursor.Position;
        return new(at.X / Shell.Scale, at.Y / Shell.Scale);
    }
}
