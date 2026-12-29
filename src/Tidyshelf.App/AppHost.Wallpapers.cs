using System.Windows.Media;
using System.Windows.Media.Imaging;
using Tidyshelf.App.Wallpapers;
using Tidyshelf.Core.Wallpapers;

namespace Tidyshelf.App;

internal partial class AppHost
{
    private LiveWallpaper? _live;

    /// <summary>The live wallpaper that is really on the desktop now.</summary>
    public WallpaperEntry? Playing => _live == null ? null : Boxes.State.LiveWallpaper;

    /// <summary>Remembers each monitor's wallpaper the first time Tidyshelf changes anything.</summary>
    private void BackUpWallpaper()
    {
        if (Boxes.State.PreviousWallpapers.Count > 0) return;
        Boxes.State.PreviousWallpapers = DesktopWallpaper.Current();
        Boxes.SaveNow();
    }

    public void ApplyWallpaper(WallpaperEntry entry, string? monitor)
    {
        if (!File.Exists(entry.Path)) { Ui.Error(L.F("Missing: {0}", entry.Path)); return; }
        // No longer the look of a scene.
        Boxes.State.SceneName = "";
        if (entry.IsLive)
        {
            Boxes.State.LiveWallpaper = entry;
            Boxes.Changed();
            StartLiveWallpaper();
            // Not kept when it cannot play, or every start would try it again.
            if (_live != null) return;
            StopLiveWallpaper();
            Ui.Error(L.T("Live wallpapers are not supported on this version of Windows."));
            return;
        }
        StopLiveWallpaper();
        BackUpWallpaper();
        DesktopWallpaper.Set(monitor, entry.Path);
    }

    public void StartLiveWallpaper()
    {
        _live?.Dispose();
        _live = null;
        DesktopBackdrop.Moving = false;
        if (Boxes.State.LiveWallpaper is not { } entry || !File.Exists(entry.Path)) return;
        Ui.Safe(() =>
        {
            _live = LiveWallpaper.Start(entry, () => Boxes.Settings.PauseToSaveBattery, reason =>
            {
                // A video that cannot play would leave a black screen over the normal wallpaper.
                StopLiveWallpaper();
                Ui.Error(L.F("This video cannot be played: {0}", reason));
            });
            DesktopBackdrop.Moving = _live != null;
        });
    }

    public void StopLiveWallpaper()
    {
        _live?.Dispose();
        _live = null;
        DesktopBackdrop.Moving = false;
        if (Boxes.State.LiveWallpaper == null) return;
        Boxes.State.LiveWallpaper = null;
        Boxes.Changed();
    }

    public void RestoreWallpaper()
    {
        StopLiveWallpaper();
        foreach (var (monitor, path) in Boxes.State.PreviousWallpapers)
            Ui.Safe(() => DesktopWallpaper.Set(monitor, path));
        Boxes.State.PreviousWallpapers = [];
        Boxes.Changed();
    }

    /// <summary>Saves the chosen part of a picture as a new wallpaper file, leaving the original alone.</summary>
    public WallpaperEntry CreateWallpaper(string source, double focusX, double focusY, bool loop)
    {
        var entry = new WallpaperEntry { Path = source, Category = L.T("Mine"), Added = DateTime.UtcNow, Loop = loop, FocusX = focusX, FocusY = focusY };
        if (!entry.IsLive)
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(source);
            image.EndInit();
            var screen = System.Windows.Forms.Screen.PrimaryScreen!.Bounds;
            var crop = Cropping.For(image.PixelWidth, image.PixelHeight, screen.Width, screen.Height, focusX, focusY);
            var part = new CroppedBitmap(image, new System.Windows.Int32Rect((int)crop.X, (int)crop.Y, (int)crop.W, (int)crop.H));
            var folder = Path.Combine(App.DataFolder, "wallpapers");
            Directory.CreateDirectory(folder);
            entry.Path = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(source)} {DateTime.Now:yyyyMMdd-HHmmss}.png");
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(part));
            using var stream = File.Create(entry.Path);
            encoder.Save(stream);
        }
        Boxes.State.Wallpapers.RemoveAll(e => e.Path == entry.Path);
        Boxes.State.Wallpapers.Add(entry);
        Boxes.Changed();
        return entry;
    }
}
