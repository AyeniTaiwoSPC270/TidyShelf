using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Tidyshelf.App;

/// <summary>Tidyshelf's own line icons on a 24 by 24 grid. Shapes, so they need no icon font.</summary>
internal static class Icons
{
    public const string
        Home = "M4,11 L12,4 L20,11 V20 H14.5 V14 H9.5 V20 H4 Z",
        Box = "M4,5 H20 V19 H4 Z M4,10 H20 M8,14.5 H11 M14,14.5 H16",
        NewBox = "M4,4 H20 V20 H4 Z M4,9 H20 M12,12 V17 M9.5,14.5 H14.5",
        Folder = "M3,6 H9 L11,8 H21 V19 H3 Z",
        NewFolder = "M3,6 H9 L11,8 H21 V19 H3 Z M12,11 V16 M9.5,13.5 H14.5",
        File = "M6,3 H14 L19,8 V21 H6 Z M14,3 V8 H19 M9,13 H16 M9,17 H14",
        Picture = "M4,5 H20 V19 H4 Z M4,16 L9,11 L13,15 L16,12.5 L20,16 M15.5,8 A1.2,1.2 0 1 1 15.49,8 Z",
        Brush = "M20,4 L11.5,12.5 M13,15 L9,11 M9,11.5 C6,12 6.5,15 6,16.5 C5.5,18 4,19 4,19 C8,20.5 12.5,19 12.5,15",
        Widgets = "M4,4 H10 V13 H4 Z M14,4 H20 V9 H14 Z M14,13 H20 V20 H14 Z M4,17 H10 V20 H4 Z",
        Spark = "M10,4 L12,10 L18,12 L12,14 L10,20 L8,14 L2,12 L8,10 Z M19,3 V8 M16.5,5.5 H21.5",
        Sliders = "M4,7 H20 M4,12 H20 M4,17 H20 M9,5 V9 M15,10 V14 M7,15 V19",
        Search = "M10,4 A6,6 0 1 1 9.99,4 Z M14.5,14.5 L20,20",
        Eye = "M2,12 C6,5 18,5 22,12 C18,19 6,19 2,12 Z M12,9 A3,3 0 1 1 11.99,9 Z",
        Lock = "M6,11 H18 V20 H6 Z M8.5,11 V8 A3.5,3.5 0 0 1 15.5,8 V11",
        Crop = "M7,3 V17 H21 M3,7 H17 V21",
        Note = "M5,4 H19 V14 L14,20 H5 Z M14,20 V14 H19 M8,8 H16 M8,12 H11",
        Translate = "M4,6 H13 M8.5,4 V6 M11,6 C10,10 7,12.5 4,14 M6,9 C7.5,11.5 9.5,13 12,14 M12,20 L16,11 L20,20 M13.4,17 H18.6",
        Pen = "M5,19 L6,15 L16,5 L19,8 L9,18 Z M14,7 L17,10",
        List = "M5,6 H19 M5,10 H19 M5,14 H15 M5,18 H12",
        Chat = "M4,5 H20 V16 H11 L7,20 V16 H4 Z",
        Play = "M8,5 L19,12 L8,19 Z",
        Pause = "M8,5 V19 M16,5 V19",
        Reset = "M19,12 A7,7 0 1 1 16.5,6.6 M17,3 V7 H13",
        Undo = "M8,5 L4,9 L8,13 M4,9 H14 A5,5 0 0 1 14,19 H9",
        Trash = "M5,7 H19 M9,7 V4 H15 V7 M7,7 L8,20 H16 L17,7",
        Up = "M6,15 L12,9 L18,15",
        Down = "M6,9 L12,15 L18,9",
        Left = "M15,6 L9,12 L15,18",
        Right = "M9,6 L15,12 L9,18",
        Plus = "M12,5 V19 M5,12 H19",
        Minus = "M5,12 H19",
        Maximise = "M6,6 H18 V18 H6 Z",
        Close = "M6,6 L18,18 M18,6 L6,18",
        Menu = "M4,7 H20 M4,12 H20 M4,17 H20",
        Check = "M5,12.5 L10,17.5 L19,7",
        Shortcut = "M6,18 L18,6 M9,6 H18 V15",
        Power = "M12,3 V12 M7,6.5 A7.5,7.5 0 1 0 17,6.5";

    public static FrameworkElement Get(string data, double size, Brush? stroke = null, double thickness = 1.8)
    {
        var canvas = new Canvas { Width = 24, Height = 24 };
        canvas.Children.Add(new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse(data), Stroke = stroke ?? Brushes.White, StrokeThickness = thickness,
            StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
        });
        return new Viewbox { Width = size, Height = size, Child = canvas, IsHitTestVisible = false };
    }
}
