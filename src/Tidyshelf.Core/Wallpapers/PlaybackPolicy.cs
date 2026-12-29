using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Wallpapers;

public record PowerState(bool OnBattery, bool BatterySaver);

public static class PlaybackPolicy
{
    public static bool ShouldPlay(PowerState p, bool fullscreenApp, bool locked) => !p.BatterySaver && !fullscreenApp && !locked;
}

public static class Cropping
{
    /// <summary>The largest part of a picture with the screen's shape, positioned by a 0 to 1 focus point.</summary>
    public static Rect For(double width, double height, double screenWidth, double screenHeight, double focusX, double focusY)
    {
        var shape = screenWidth / screenHeight;
        var w = Math.Min(width, height * shape);
        var h = Math.Min(height, width / shape);
        return new((width - w) * Math.Clamp(focusX, 0, 1), (height - h) * Math.Clamp(focusY, 0, 1), w, h);
    }
}
