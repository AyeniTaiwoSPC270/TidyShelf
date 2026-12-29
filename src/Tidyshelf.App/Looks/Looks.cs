using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Tidyshelf.App.Wallpapers;
using Tidyshelf.Core.Looks;

namespace Tidyshelf.App.Looks;

internal sealed class WallpaperSetter : IWallpaperSetter
{
    public Dictionary<string, string> Current() => DesktopWallpaper.Current();
    public void Set(string monitor, string path) => DesktopWallpaper.Set(monitor, path);

    /// <summary>Draws a scene's own gradient wallpaper to a file.</summary>
    public static string Render(Scene scene)
    {
        if (scene.Picture is { } picture) return BuiltIn.PathOf(picture);
        var colours = scene.Wallpaper!.Split(':');
        var screen = System.Windows.Forms.Screen.PrimaryScreen!.Bounds;
        var folder = Path.Combine(App.DataFolder, "wallpapers");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"scene-{scene.Name}.png");

        var visual = new DrawingVisual();
        using (var draw = visual.RenderOpen())
        {
            var brush = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(colours[1]), (Color)ColorConverter.ConvertFromString(colours[2]), 45);
            draw.DrawRectangle(brush, null, new System.Windows.Rect(0, 0, screen.Width, screen.Height));
        }
        var bitmap = new RenderTargetBitmap(screen.Width, screen.Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(path);
        encoder.Save(stream);
        return path;
    }
}

internal sealed class CursorRegistry : ICursorRegistry
{
    private const string Key = @"Control Panel\Cursors";

    [DllImport("user32.dll")] private static extern bool SystemParametersInfo(uint action, uint param, IntPtr data, uint flags);

    public RegistryValue? Get(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(Key);
        if (key?.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames) is not { } value) return null;
        return new RegistryValue(value.ToString() ?? "", key.GetValueKind(name) == RegistryValueKind.ExpandString);
    }

    public void Set(string name, RegistryValue? value)
    {
        using var key = Registry.CurrentUser.CreateSubKey(Key);
        if (value == null) key.DeleteValue(name, false);
        else key.SetValue(name, value.Data, value.Expandable ? RegistryValueKind.ExpandString : RegistryValueKind.String);
    }

    /// <summary>Makes Windows re-read the cursors.</summary>
    public static void Reload() => SystemParametersInfo(0x57 /* SPI_SETCURSORS */, 0, IntPtr.Zero, 0);

    public static IReadOnlyDictionary<string, string> Files(string set)
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Cursors", set);
        return new Dictionary<string, string>
        {
            ["Arrow"] = Path.Combine(folder, "arrow.cur"),
            ["Hand"] = Path.Combine(folder, "hand.cur"),
            ["IBeam"] = Path.Combine(folder, "ibeam.cur"),
        };
    }
}
