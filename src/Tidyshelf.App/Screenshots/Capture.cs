using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Tidyshelf.Core.Screenshots;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace Tidyshelf.App.Screenshots;

public enum ShotKind { Region, Window, FullScreen, Scrolling }

/// <summary>Screen capture in physical pixels, so scaled and mixed monitors come out sharp.</summary>
internal static class Capture
{
    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] private static extern void mouse_event(uint flags, int x, int y, int data, IntPtr extra);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out NativeRect rect, int size);

    public static async Task Run(ShotKind kind)
    {
        // Give menus and our own windows time to disappear (and, for a window shot, to pick the window).
        await Task.Delay(kind == ShotKind.Window ? 3000 : 400);
        var old = SetThreadDpiAwarenessContext(new IntPtr(-4) /* per monitor v2 */);
        Drawing.Bitmap? picture = null;
        try
        {
            switch (kind)
            {
                case ShotKind.FullScreen:
                    picture = Grab(Forms.SystemInformation.VirtualScreen);
                    break;
                case ShotKind.Window:
                    if (DwmGetWindowAttribute(GetForegroundWindow(), 9 /* extended frame bounds */, out var r, Marshal.SizeOf<NativeRect>()) == 0)
                        picture = Grab(Drawing.Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom));
                    break;
                case ShotKind.Region:
                    if (PickRegion() is { } region) picture = Grab(region);
                    break;
                case ShotKind.Scrolling:
                    if (PickRegion() is { } area) picture = await Scroll(area);
                    break;
            }
        }
        finally { SetThreadDpiAwarenessContext(old); }
        if (picture != null) using (picture) Deliver(picture);
    }

    private static Drawing.Bitmap Grab(Drawing.Rectangle area)
    {
        var bitmap = new Drawing.Bitmap(Math.Max(1, area.Width), Math.Max(1, area.Height), Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var graphics = Drawing.Graphics.FromImage(bitmap);
        graphics.CopyFromScreen(area.Location, Drawing.Point.Empty, area.Size);
        return bitmap;
    }

    /// <summary>Shows a still copy of the screen to drag a rectangle on. Escape cancels.</summary>
    private static Drawing.Rectangle? PickRegion()
    {
        var all = Forms.SystemInformation.VirtualScreen;
        using var still = Grab(all);
        using var form = new Forms.Form
        {
            FormBorderStyle = Forms.FormBorderStyle.None, StartPosition = Forms.FormStartPosition.Manual, Bounds = all,
            TopMost = true, ShowInTaskbar = false, Cursor = Forms.Cursors.Cross, KeyPreview = true,
            BackgroundImage = still, AutoScaleMode = Forms.AutoScaleMode.None,
        };
        Drawing.Point? start = null;
        var chosen = Drawing.Rectangle.Empty;
        form.KeyDown += (_, e) => { if (e.KeyCode == Forms.Keys.Escape) form.Close(); };
        form.MouseDown += (_, e) => start = e.Location;
        form.MouseMove += (_, e) =>
        {
            if (start is not { } s) return;
            chosen = Drawing.Rectangle.FromLTRB(Math.Min(s.X, e.X), Math.Min(s.Y, e.Y), Math.Max(s.X, e.X), Math.Max(s.Y, e.Y));
            form.Invalidate();
        };
        form.MouseUp += (_, _) => form.Close();
        form.Paint += (_, e) => { using var pen = new Drawing.Pen(Drawing.Color.Red, 2); e.Graphics.DrawRectangle(pen, chosen); };
        form.ShowDialog();
        return chosen.Width < 3 || chosen.Height < 3 ? null : new Drawing.Rectangle(chosen.X + all.X, chosen.Y + all.Y, chosen.Width, chosen.Height);
    }

    private static Frame ToFrame(Drawing.Bitmap bitmap)
    {
        var data = bitmap.LockBits(new Drawing.Rectangle(0, 0, bitmap.Width, bitmap.Height),
            Drawing.Imaging.ImageLockMode.ReadOnly, Drawing.Imaging.PixelFormat.Format32bppArgb);
        var pixels = new int[bitmap.Width * bitmap.Height];
        Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
        bitmap.UnlockBits(data);
        return new Frame(bitmap.Width, pixels);
    }

    private static async Task<Drawing.Bitmap> Scroll(Drawing.Rectangle area)
    {
        SetCursorPos(area.X + area.Width / 2, area.Y + area.Height / 2);
        Frame page, last;
        using (var first = Grab(area)) page = last = ToFrame(first);
        for (var step = 0; step < 40 && !System.Windows.Input.Keyboard.IsKeyDown(System.Windows.Input.Key.Escape); step++)
        {
            mouse_event(0x800 /* wheel */, 0, 0, -240, IntPtr.Zero);
            await Task.Delay(350);
            SetThreadDpiAwarenessContext(new IntPtr(-4));
            Frame next;
            using (var shot = Grab(area)) next = ToFrame(shot);
            var overlap = Stitcher.FindOverlap(last, next);
            if (overlap == next.Height) break; // nothing moved: end of the page
            page = Stitcher.Append(page, next, overlap);
            last = next;
        }

        var result = new Drawing.Bitmap(page.Width, page.Height, Drawing.Imaging.PixelFormat.Format32bppArgb);
        var data = result.LockBits(new Drawing.Rectangle(0, 0, page.Width, page.Height),
            Drawing.Imaging.ImageLockMode.WriteOnly, Drawing.Imaging.PixelFormat.Format32bppArgb);
        Marshal.Copy(page.Pixels, 0, data.Scan0, page.Pixels.Length);
        result.UnlockBits(data);
        return result;
    }

    private static void Deliver(Drawing.Bitmap picture)
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Tidyshelf");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"Screenshot {DateTime.Now:yyyy-MM-dd HH-mm-ss-fff}.png");
        picture.Save(path, Drawing.Imaging.ImageFormat.Png);

        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.UriSource = new Uri(path);
        image.EndInit();
        Clipboard.SetImage(image);
        MessageBox.Show(L.F("Copied to the clipboard and saved to {0}", path), "Tidyshelf");
    }
}
