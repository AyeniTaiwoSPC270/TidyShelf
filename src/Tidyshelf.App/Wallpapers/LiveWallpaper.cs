using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Wallpapers;

namespace Tidyshelf.App.Wallpapers;

/// <summary>Plays a video or GIF behind the desktop icons, on the primary monitor.</summary>
internal sealed class LiveWallpaper : IDisposable
{
    [DllImport("user32.dll")] private static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint msg, IntPtr w, IntPtr l, uint flags, uint timeout, out IntPtr result);
    [DllImport("user32.dll")] private static extern IntPtr SetParent(IntPtr child, IntPtr parent);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder name, int max);
    [StructLayout(LayoutKind.Sequential)] private struct PowerStatus { public byte AcLine, Battery, Percent, SaverFlag; public int Life, FullLife; }
    [DllImport("kernel32.dll")] private static extern bool GetSystemPowerStatus(out PowerStatus status);

    private readonly Window _window;
    private readonly DispatcherTimer _check = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly StallWatch _stall = new();
    private readonly WallpaperEntry _entry;
    private readonly Func<bool> _saveBattery;
    private MediaElement? _video;
    private DispatcherTimer? _gif;
    private bool _locked;

    private LiveWallpaper(IntPtr host, WallpaperEntry entry, Func<bool> saveBattery, Action<string> failed)
    {
        (_entry, _saveBattery) = (entry, saveBattery);
        var screen = System.Windows.Forms.Screen.PrimaryScreen!.Bounds;
        var scale = Shell.Scale;
        var virtualScreen = System.Windows.Forms.SystemInformation.VirtualScreen;
        _window = new Window
        {
            WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false,
            Background = Brushes.Black, Width = screen.Width / scale, Height = screen.Height / scale,
            Left = screen.X / scale, Top = screen.Y / scale, Title = "Tidyshelf live wallpaper",
        };
        _window.Content = entry.Path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase) ? Gif(entry) : Video(entry, failed);
        _window.Show();
        var handle = new WindowInteropHelper(_window).Handle;
        SetParent(handle, host);
        // Inside the desktop, positions count from the corner of all monitors together.
        Native.SetWindowPos(handle, Native.HwndTop, screen.X - virtualScreen.X, screen.Y - virtualScreen.Y, screen.Width, screen.Height, Native.SwpNoActivate | Native.SwpNoZOrder);

        SystemEvents.SessionSwitch += OnSession;
        _check.Tick += (_, _) => Check();
        _check.Start();
    }

    /// <returns>Null when this version of Windows offers no layer behind the icons.</returns>
    public static LiveWallpaper? Start(WallpaperEntry entry, Func<bool> saveBattery, Action<string> failed)
    {
        var host = FindLayer();
        return host == IntPtr.Zero ? null : new LiveWallpaper(host, entry, saveBattery, failed);
    }

    private static IntPtr FindLayer()
    {
        var progman = Native.FindWindow("Progman", null);
        // Asks Explorer to create the layer it uses for wallpaper transitions.
        SendMessageTimeout(progman, 0x052C, IntPtr.Zero, IntPtr.Zero, 0, 1000, out _);

        // Windows 11 24H2 and later keep the layer inside Progman.
        var inside = Native.FindWindowEx(progman, IntPtr.Zero, "WorkerW", null);
        if (inside != IntPtr.Zero) return inside;

        // Earlier versions: the WorkerW that follows the one holding the icons.
        var layer = IntPtr.Zero;
        Native.EnumWindows((top, _) =>
        {
            if (Native.FindWindowEx(top, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
                layer = Native.FindWindowEx(IntPtr.Zero, top, "WorkerW", null);
            return layer == IntPtr.Zero;
        }, IntPtr.Zero);
        return layer;
    }

    private UIElement Video(WallpaperEntry entry, Action<string> failed)
    {
        _video = new MediaElement
        {
            Source = new Uri(entry.Path), LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual,
            IsMuted = true, Stretch = Stretch.UniformToFill,
            HorizontalAlignment = Align(entry.FocusX), VerticalAlignment = (VerticalAlignment)(int)Align(entry.FocusY),
        };
        _video.MediaEnded += (_, _) =>
        {
            if (entry.Loop) Again();
        };
        _video.MediaFailed += (_, e) => _window.Dispatcher.BeginInvoke(() => failed(e.ErrorException.Message));
        _video.Play();
        return new Grid { ClipToBounds = true, Children = { _video } };
    }

    private void Again()
    {
        _video!.Stop();
        _video.Play();
    }

    private static HorizontalAlignment Align(double focus) =>
        focus < 0.34 ? HorizontalAlignment.Left : focus > 0.66 ? HorizontalAlignment.Right : HorizontalAlignment.Center;

    private UIElement Gif(WallpaperEntry entry)
    {
        var decoder = new GifBitmapDecoder(new Uri(entry.Path), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var image = new Image { Stretch = Stretch.UniformToFill, HorizontalAlignment = Align(entry.FocusX) };
        var frames = Compose(decoder);
        var index = 0;
        image.Source = frames[0].Picture;
        _gif = new DispatcherTimer { Interval = frames[0].Delay };
        _gif.Tick += (_, _) =>
        {
            index++;
            if (index >= frames.Count)
            {
                if (!entry.Loop) { _gif.Stop(); return; }
                index = 0;
            }
            image.Source = frames[index].Picture;
            _gif.Interval = frames[index].Delay;
        };
        _gif.Start();
        return new Grid { ClipToBounds = true, Children = { image } };
    }

    /// <summary>GIF frames are often only the changed part, so each is drawn over the ones before.</summary>
    private static List<(BitmapSource Picture, TimeSpan Delay)> Compose(GifBitmapDecoder decoder)
    {
        int Meta(BitmapFrame frame, string query, int fallback) =>
            (frame.Metadata as BitmapMetadata)?.GetQuery(query) is ushort value ? value : fallback;

        var width = Math.Max(Meta(decoder.Frames[0], "/imgdesc/Width", decoder.Frames[0].PixelWidth), decoder.Frames[0].PixelWidth);
        var height = Math.Max(Meta(decoder.Frames[0], "/imgdesc/Height", decoder.Frames[0].PixelHeight), decoder.Frames[0].PixelHeight);
        var result = new List<(BitmapSource, TimeSpan)>();
        BitmapSource? previous = null;
        foreach (var frame in decoder.Frames.Take(300))
        {
            var visual = new DrawingVisual();
            using (var draw = visual.RenderOpen())
            {
                if (previous != null) draw.DrawImage(previous, new Rect(0, 0, width, height));
                draw.DrawImage(frame, new Rect(Meta(frame, "/imgdesc/Left", 0), Meta(frame, "/imgdesc/Top", 0), frame.PixelWidth, frame.PixelHeight));
            }
            var picture = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            picture.Render(visual);
            picture.Freeze();
            previous = picture;
            result.Add((picture, TimeSpan.FromMilliseconds(Math.Max(20, Meta(frame, "/grctlext/Delay", 10) * 10))));
        }
        return result;
    }

    private void OnSession(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionLock) _locked = true;
        else if (e.Reason == SessionSwitchReason.SessionUnlock) _locked = false;
        _window.Dispatcher.BeginInvoke(Check);
    }

    private void Check()
    {
        GetSystemPowerStatus(out var status);
        var play = PlaybackPolicy.ShouldPlay(new PowerState(status.AcLine == 0, status.SaverFlag == 1), FullscreenApp(), _locked, _saveBattery());
        if (!play)
        {
            _video?.Pause();
            _gif?.Stop();
            _stall.Reset();
            return;
        }
        _gif?.Start();
        _video?.Play();
        if (_video != null && _entry.Loop && _stall.Stuck(_video.Position)) Again();
    }

    private static bool FullscreenApp()
    {
        var front = GetForegroundWindow();
        var name = new System.Text.StringBuilder(64);
        GetClassName(front, name, name.Capacity);
        if (name.ToString() is "Progman" or "WorkerW" || !GetWindowRect(front, out var r)) return false;
        var screen = System.Windows.Forms.Screen.PrimaryScreen!.Bounds;
        return r.Left <= screen.Left && r.Top <= screen.Top && r.Right >= screen.Right && r.Bottom >= screen.Bottom;
    }

    public void Dispose()
    {
        SystemEvents.SessionSwitch -= OnSession;
        _check.Stop();
        _gif?.Stop();
        _video?.Close();
        _window.Close();
    }
}
