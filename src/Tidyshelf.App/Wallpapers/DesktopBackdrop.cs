using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tidyshelf.Core.Looks;
using Forms = System.Windows.Forms;

namespace Tidyshelf.App.Wallpapers;

/// <summary>
/// The wallpaper as it looks on screen, for glass to bend and blur. It is worked out from the wallpaper
/// file and compared with the visible desktop, because other programs can draw a different one on top.
/// When it is not known the glass is plain see-through, never a wrong picture.
/// </summary>
internal static class DesktopBackdrop
{
    [StructLayout(LayoutKind.Sequential)] private struct Spot { public int X, Y; }
    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Spot at);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, StringBuilder name, int size);
    [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr window, IntPtr dc, uint flags);

    private sealed record Shot(byte[] Bits, int Width, int Height);

    private static DispatcherTimer? _timer;
    private static string _made = "";
    private static bool _busy;
    private static int _ticks;
    private static Shot? _shot;

    public static GlassBackdrop? Current { get; private set; }

    /// <summary>The top left corner of all monitors together, in pixels.</summary>
    public static System.Drawing.Point Origin => Forms.SystemInformation.VirtualScreen.Location;

    public static event Action? Changed;

    /// <summary>True while a video or GIF plays as the wallpaper: a still picture would not match it.</summary>
    public static bool Moving { get; set; }

    public static void Start()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _timer.Tick += (_, _) => Look();
        _timer.Start();
        Look();
    }

    public static void Stop() => _timer?.Stop();

    private static async void Look()
    {
        if (_busy) return;
        _busy = true;
        try
        {
            var now = Moving ? "moving" : Describe();
            // Every fifth look also checks that the screen still agrees with the picture.
            if (now == _made && ++_ticks % 5 != 0) return;
            if (Moving) { _made = now; Use(null, null); return; }
            // Comparing copies the whole screen, so it happens away from the thread that draws.
            if (now == _made && (_shot == null || await Matches(_shot) != false)) return;

            var shot = Compose();
            if (shot != null && await Matches(shot) == false) shot = Photograph() is { } photo && await Matches(photo) == true ? photo : null;
            var same = now == _made && shot == null && Current == null;
            _made = now;
            if (same) return;
            var ready = shot == null ? null : await Task.Run(() => new GlassBackdrop(shot.Bits, shot.Width, shot.Height));
            Use(shot, ready);
        }
        // The desktop cannot be read now, for example on the lock screen. The next look tries again.
        catch (Exception e) when (e is COMException or IOException or UnauthorizedAccessException or NotSupportedException or InvalidCastException or ArgumentException
            or InvalidOperationException or System.ComponentModel.Win32Exception or NotImplementedException or OutOfMemoryException) { }
        finally { _busy = false; }
    }

    private static Task<bool?> Matches(Shot shot) => Task.Run(() => Agrees(shot));

    private static void Use(Shot? shot, GlassBackdrop? ready)
    {
        (_shot, Current) = (shot, ready);
        Changed?.Invoke();
    }

    /// <summary>Set by tests and screenshots on systems without the wallpaper service.</summary>
    private static string? Given => Environment.GetEnvironmentVariable("TIDYSHELF_WALLPAPER");

    private static string Describe()
    {
        var text = new StringBuilder(Forms.SystemInformation.VirtualScreen.ToString());
        foreach (var (path, area, position) in Pictures())
            text.Append('|').Append(path).Append(area).Append(position).Append(File.Exists(path) ? File.GetLastWriteTimeUtc(path).Ticks : 0);
        return text.ToString();
    }

    private static List<(string Path, System.Drawing.Rectangle Area, int Position)> Pictures()
    {
        if (Given is { } file) return [(file, Forms.Screen.PrimaryScreen!.Bounds, 4)];
        try { return DesktopWallpaper.Shown(); }
        catch (Exception e) when (e is COMException or InvalidCastException) { return []; }
    }

    /// <summary>Lays the wallpaper files out the way Windows does.</summary>
    private static Shot? Compose()
    {
        var pictures = Pictures();
        if (pictures.Count == 0 || pictures.Any(p => !File.Exists(p.Path))) return null;
        var all = Forms.SystemInformation.VirtualScreen;
        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var draw = visual.RenderOpen())
        {
            draw.DrawRectangle(Brushes.Black, null, new Rect(0, 0, all.Width, all.Height));
            foreach (var (path, place, position) in pictures)
            {
                // Position 5 spreads one picture over all monitors; 0 is centred and 1 is tiled.
                var area = position == 5 ? all : place;
                var picture = new BitmapImage();
                picture.BeginInit();
                picture.CacheOption = BitmapCacheOption.OnLoad;
                picture.UriSource = new Uri(path);
                picture.EndInit();
                double w = picture.PixelWidth, h = picture.PixelHeight, x = area.X - all.X, y = area.Y - all.Y;
                var fill = Math.Max(area.Width / w, area.Height / h);
                var fit = Math.Min(area.Width / w, area.Height / h);
                var size = position switch { 0 or 1 => new Size(w, h), 2 => new Size(area.Width, area.Height), 3 => new Size(w * fit, h * fit), _ => new Size(w * fill, h * fill) };
                draw.PushClip(new RectangleGeometry(new Rect(x, y, area.Width, area.Height)));
                if (position == 1)
                    draw.DrawRectangle(new ImageBrush(picture) { TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(x, y, w, h) }, null, new Rect(x, y, area.Width, area.Height));
                else
                    draw.DrawImage(picture, new Rect(x + (area.Width - size.Width) / 2, y + (area.Height - size.Height) / 2, size.Width, size.Height));
                draw.Pop();
            }
        }
        var bitmap = new RenderTargetBitmap(all.Width, all.Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        return Read(bitmap);
    }

    private static Shot Read(BitmapSource bitmap)
    {
        var bits = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
        bitmap.CopyPixels(bits, bitmap.PixelWidth * 4, 0);
        return new(bits, bitmap.PixelWidth, bitmap.PixelHeight);
    }

    private static Shot Read(System.Drawing.Bitmap bitmap)
    {
        var data = bitmap.LockBits(new(0, 0, bitmap.Width, bitmap.Height), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
        try
        {
            var bits = new byte[bitmap.Width * bitmap.Height * 4];
            Marshal.Copy(data.Scan0, bits, 0, bits.Length);
            return new(bits, bitmap.Width, bitmap.Height);
        }
        finally { bitmap.UnlockBits(data); }
    }

    /// <summary>Asks the desktop window to draw itself, which includes what other programs put there.</summary>
    private static Shot? Photograph()
    {
        var all = Forms.SystemInformation.VirtualScreen;
        using var bitmap = new System.Drawing.Bitmap(all.Width, all.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
        using (var graphics = System.Drawing.Graphics.FromImage(bitmap))
        {
            var dc = graphics.GetHdc();
            var drawn = PrintWindow(Interop.DesktopHost.FindDesktop(), dc, 2);
            graphics.ReleaseHdc(dc);
            if (!drawn) return null;
        }
        return Read(bitmap);
    }

    /// <summary>Compares with the parts of the desktop nothing covers. Null when too little of it is visible.</summary>
    private static bool? Agrees(Shot shot)
    {
        var all = Forms.SystemInformation.VirtualScreen;
        if (shot.Width != all.Width || shot.Height != all.Height) return false;
        var name = new StringBuilder(64);
        var visible = new List<(int X, int Y)>();
        for (var row = 1; row < 20; row++)
            for (var column = 1; column < 32; column++)
            {
                int x = all.Width * column / 32, y = all.Height * row / 20;
                GetClassName(WindowFromPoint(new Spot { X = x + all.X, Y = y + all.Y }), name, name.Capacity);
                if (name.ToString() is "Progman" or "WorkerW" or "SHELLDLL_DefView" or "SysListView32") visible.Add((x, y));
            }
        if (visible.Count < 12) return null;

        using var screen = new System.Drawing.Bitmap(all.Width, all.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
        using (var graphics = System.Drawing.Graphics.FromImage(screen)) graphics.CopyFromScreen(all.Location, System.Drawing.Point.Empty, all.Size);
        var now = Read(screen);
        // Icons and box shadows cover some points, so most of them agreeing is enough.
        var alike = visible.Count(p =>
        {
            var i = (p.Y * shot.Width + p.X) * 4;
            return Enumerable.Range(0, 3).All(c => Math.Abs(shot.Bits[i + c] - now.Bits[i + c]) < 30);
        });
        return alike >= visible.Count * 0.6;
    }
}
