using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tidyshelf.App.Interop;
using Tidyshelf.App.Makeover;
using Tidyshelf.App.SettingsUi;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Snapshots;
using Tidyshelf.Core.Storage;
using Tidyshelf.Core.Wallpapers;

namespace Tidyshelf.App;

/// <summary>
/// Run with <c>--self-check</c>. It catches screens that fail to open. It cannot tell whether
/// they look or behave right: that is what docs/PC-CHECKS.md is for.
/// </summary>
internal static class SelfCheck
{
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern void keybd_event(byte key, byte scan, uint flags, IntPtr extra);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern void mouse_event(uint flags, int x, int y, uint data, IntPtr extra);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(System.Drawing.Point at);

    public static async Task Run(Application app, string reportPath, bool real)
    {
        var report = new StringBuilder($"Tidyshelf self-check, {DateTime.Now:s}, {Environment.OSVersion}\n");
        var failures = 0;
        app.DispatcherUnhandledException += (_, e) =>
        {
            failures++;
            report.AppendLine($"FAIL (while drawing): {e.Exception}");
            e.Handled = true;
        };

        Ui.ErrorSink = message => report.AppendLine("note (error message shown): " + message);

        async Task Step(string name, Action action)
        {
            try
            {
                action();
                // Let windows lay out and draw before judging.
                await app.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
                await Task.Delay(300);
                report.AppendLine("ok   " + name);
            }
            catch (Exception e)
            {
                // Everything is caught on purpose: the report is the point.
                failures++;
                report.AppendLine($"FAIL {name}: {e}");
            }
            File.WriteAllText(reportPath, report.ToString());
        }

        // Waits for something Windows does in its own time.
        async Task Expect(string name, Func<bool> happened, int seconds = 10)
        {
            for (var i = 0; i < seconds * 10 && !happened(); i++) await Task.Delay(100);
            await Step(name, () => { if (!happened()) throw new TimeoutException("This did not happen."); });
        }

        void Picture(string name)
        {
            var screen = System.Windows.Forms.Screen.PrimaryScreen!.Bounds;
            using var picture = new System.Drawing.Bitmap(screen.Width, screen.Height);
            using (var graphics = System.Drawing.Graphics.FromImage(picture)) graphics.CopyFromScreen(screen.Location, default, screen.Size);
            picture.Save(Path.ChangeExtension(reportPath, name + ".png"));
        }

        AppHost? host = null;
        var sample = Path.Combine(App.DataFolder, "sample");
        await Step("start", () =>
        {
            Directory.CreateDirectory(sample);
            File.WriteAllText(Path.Combine(sample, "notes.txt"), "x");
            var state = AppState.CreateDefault();
            var files = new Box { Title = "Files", Items = [new ItemRef(Path.Combine(sample, "notes.txt"), ItemKind.File), new ItemRef(Path.Combine(sample, "gone.pdf"), ItemKind.File)] };
            var tab = new Box { Title = "Tab", TabGroup = Guid.NewGuid() };
            var other = new Box { Title = "Other tab", TabGroup = tab.TabGroup };
            var portal = new Box { Title = "Portal", PortalPath = sample };
            state.Layout.Pages[0].Boxes.AddRange([files, tab, other, portal]);
            var x = 40;
            var key = Boxes.BoxManager.ResolutionKey;
            foreach (var box in new[] { files, tab, portal })
            {
                box.BoundsByResolution[key] = new Core.Model.Rect(x, 60, 300, 200);
                x += 320;
            }
            other.BoundsByResolution[key] = tab.BoundsByResolution[key];
            new Store(App.DataFolder).Save(state);
            host = new AppHost(new Store(App.DataFolder));
        });

        if (host != null)
        {
            var boxes = host.Boxes;
            await Step("roll up and out", () => { boxes.SetAllRolledUp(true); boxes.SetAllRolledUp(false); });
            await Step("hide and show", () => { boxes.SetQuickHidden(true); boxes.SetQuickHidden(false); });
            await Step("appearance options", () =>
            {
                var style = boxes.Settings.Style;
                (style.FadeWhenAway, style.Titles, style.Icons) = (true, TitleMode.Hover, IconStyle.Circle);
                boxes.Refresh();
            });
            await Step("pages", () => { boxes.AddPage(); boxes.NextPage(); });
            await Step("snapshot and restore", () =>
            {
                host.TakeSnapshot("check", SnapshotType.Manual);
                host.RestoreSnapshot(host.Snapshots.List().First(s => s.Name == "check").Id);
            });
            foreach (var widget in host.Widgets.Select(w => w.Id).ToList())
                await Step("widget " + widget, () => host.SetWidget(widget, true));

            SettingsWindow? settings = null;
            await Step("settings window", () => { settings = new SettingsWindow(host); settings.Show(); });
            var index = 0;
            foreach (var title in settings?.Tabs.ToList() ?? [])
            {
                var tab = index++;
                await Step("settings tab " + title, () => settings!.Show(tab));
            }
            await Step("close settings", () => settings?.Close());

            await Step("main window", host.ShowHome);
            await Step("search", host.ShowSearch);
            await Step("dock", () => host.ShowDock(replaces: false));
            await Expect("installed apps are read", () => InstalledApps.Ready, 30);
            report.AppendLine($"note: {InstalledApps.All.Count} apps, {InstalledApps.All.Count(a => a.Id.StartsWith(Core.Desktop.AppEntry.Folder))} from the apps folder, {host.Boxes.Settings.DockPins.Count} pinned to the dock");
            await Step("app icons", () => { foreach (var app in InstalledApps.All) InstalledApps.Icon(app, 28); });
            await Step("start menu", host.ToggleStart);
            await Step("start menu closes", host.ToggleStart);
            if (real) await Real(host);
            await Step("private box", host.ShowPrivateBox);
            await Step("quit", host.Shutdown);
        }

        static IEnumerable<T> Inside<T>(DependencyObject parent) where T : DependencyObject =>
            Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(parent)).Select(i => VisualTreeHelper.GetChild(parent, i))
                .SelectMany(child => Inside<T>(child).Concat(child is T hit ? [hit] : []));

        async Task Real(AppHost host)
        {
            static bool Bar() => Native.IsWindowVisible(Native.FindWindow("Shell_TrayWnd", null));
            bool Start() => app.Windows.OfType<StartMenu>().Any(w => w.IsVisible);
            void WindowsKey() { keybd_event(0x5B, 0, 1, 0); keybd_event(0x5B, 0, 1 | 2, 0); }

            await Step("dock closes", () => host.SetMakeover(false));
            foreach (var window in app.Windows.OfType<SettingsWindow>().ToList()) window.Close();
            await Expect("REAL Windows taskbar is there", Bar);
            await Step("REAL turn it on", () => host.SetMakeover(true));
            await Expect("REAL Windows taskbar is hidden", () => !Bar());
            await Expect("REAL dock is there", () => app.Windows.OfType<DockWindow>().Any(w => w.IsVisible));
            await Task.Delay(3000);
            var icons = app.Windows.OfType<DockWindow>().SelectMany(w => Inside<System.Windows.Controls.Image>(w)).ToList();
            report.AppendLine($"note: {icons.Count} apps on the dock, {icons.Count(i => i.Source != null)} with a picture");
            await Step("REAL dock pictures", () => { if (icons.Count == 0 || icons.Any(i => i.Source == null)) throw new InvalidDataException("An app has no picture."); });
            await Step("REAL picture of the dock", () => Picture("dock"));
            await Step("REAL Windows key", WindowsKey);
            await Expect("REAL Start is open", Start);
            await Task.Delay(1500);
            await Step("REAL picture of Start", () => Picture("start"));
            await Step("REAL Windows key again", WindowsKey);
            await Expect("REAL Start is closed", () => !Start());
            await Expect("REAL taskbar stays hidden", () => !Bar());

            await Step("REAL live wallpaper", () =>
            {
                var gif = new GifBitmapEncoder();
                foreach (var colour in new[] { Colors.OrangeRed, Colors.Gold })
                {
                    var pixels = Enumerable.Repeat(new[] { colour.B, colour.G, colour.R, (byte)255 }, 64 * 64).SelectMany(p => p).ToArray();
                    gif.Frames.Add(BitmapFrame.Create(BitmapSource.Create(64, 64, 96, 96, PixelFormats.Bgra32, null, pixels, 256)));
                }
                var file = Path.Combine(sample, "live.gif");
                using (var stream = File.Create(file)) gif.Save(stream);
                host.ApplyWallpaper(new WallpaperEntry { Path = file }, null);
            });
            await Task.Delay(1500);
            await Step("REAL picture of the live wallpaper", () => Picture("live"));
            // The build server's Windows may not have the layer behind the icons. The app then says so.
            report.AppendLine("note: live wallpaper " + (host.Playing != null ? "plays" : "is not possible here"));
            await Step("REAL live wallpaper stops", host.StopLiveWallpaper);

            await Step("REAL go back", () => host.SetMakeover(false));
            await Expect("REAL Windows taskbar is back", Bar);
            // After the question is gone, which can lie over a box, and after the boxes were placed again.
            await Task.Delay(2500);
            foreach (var window in app.Windows.OfType<GlassWindow>().ToList()) window.Close();
            var box = app.Windows.OfType<Boxes.BoxWindow>().First();
            var before = box.Bounds;
            var handle = new System.Windows.Interop.WindowInteropHelper(box).Handle;
            IntPtr Over() => WindowFromPoint(new((int)((before.X + 150) * Shell.Scale), (int)((before.Y + 100) * Shell.Scale)));
            string Order() => $"{(Over() == handle ? "in front" : "behind " + Native.ClassOf(Over()))}, always on top: {(Native.GetWindowLongPtr(handle, Native.GwlExStyle).ToInt64() & 8) != 0}, owner: {Native.ClassOf(Native.GetWindowLongPtr(handle, Native.GwlpHwndParent))}";
            report.AppendLine("note: box on the desktop is " + Order());
            await Step("REAL raise a box", () => DesktopHost.Raise(box, true));
            report.AppendLine("note: raised box is " + Order());
            if (Over() != handle)
            {
                Native.SetWindowLongPtr(handle, Native.GwlpHwndParent, IntPtr.Zero);
                Native.SetWindowPos(handle, Native.HwndTopmost, 0, 0, 0, 0, Native.SwpNoMove | Native.SwpNoSize | Native.SwpNoActivate);
                await Task.Delay(300);
                report.AppendLine("note: without its owner it is " + Order());
            }
            for (var i = 0; i < 5 && Over() != handle; i++) { Native.ShowWindow(Native.GetAncestor(Over(), 2), 6 /* minimise */); await Task.Delay(500); }
            report.AppendLine("note: with the others minimised it is " + Order());
            void Mouse(double x, double y, uint flags)
            {
                System.Windows.Forms.Cursor.Position = new((int)(x * Shell.Scale), (int)(y * Shell.Scale));
                mouse_event(flags | 1, 0, 0, 0, 0);
            }
            foreach (var (by, flags) in new[] { (0, 0u), (0, 2u), (30, 0u), (60, 0u), (60, 4u) })
            {
                Mouse(before.X + before.W - 11 + by, before.Y + before.H - 11 + by, flags);
                await Task.Delay(200);
                var at = System.Windows.Forms.Cursor.Position;
                var under = WindowFromPoint(at);
                var top = System.Windows.Interop.HwndSource.FromHwnd(under)?.RootVisual;
                report.AppendLine($"note: mouse at {at.X},{at.Y} over {(top == box ? "the box" : $"{top?.GetType().Name ?? Native.ClassOf(under)} \"{(top as Window)?.Title}\"")}, part {System.Windows.Input.Mouse.DirectlyOver?.GetType().Name ?? "none"}, box {box.Bounds}");
            }
            await Expect("REAL box is larger", () => box.Bounds.W > before.W + 30 && box.Bounds.H > before.H + 30, 2);
            report.AppendLine($"note: box was {before.W:0} x {before.H:0}, now {box.Bounds.W:0} x {box.Bounds.H:0}");
            await Step("REAL picture afterwards", () => Picture("after"));
        }

        report.AppendLine(failures == 0 ? "RESULT: every screen opened" : $"RESULT: {failures} failure(s)");
        File.WriteAllText(reportPath, report.ToString());
        app.Shutdown(failures == 0 ? 0 : 1);
    }
}
