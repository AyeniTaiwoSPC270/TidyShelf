namespace Tidyshelf.Core.Geometry;

/// <summary>Sizes shared by the box windows and by anything that plans where boxes go.</summary>
public static class BoxMetrics
{
    public const double CellWidth = 84, CellHeight = 98, TitleHeight = 34, Edge = 10, ScrollBar = 12, Rim = 4;

    public static double Width(int columns) => columns * CellWidth + 2 * Edge + ScrollBar + Rim;
    public static double Height(int rows) => rows * CellHeight + 2 * Edge + TitleHeight + Rim;
}
