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
            var began = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                action();
                // Let windows lay out and draw before judging.
                await app.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
                await Task.Delay(300);
                // Every step waits 0.3 seconds. One that takes much longer kept the interface waiting.
                var took = System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalSeconds;
                report.AppendLine("ok   " + name + (took > 1 ? $" (slow: {took:0.0} s)" : ""));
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
            await Step("modes", () =>
            {
                var there = boxes.State.Layout.Boxes.Count();
                host.AddMode("School", ["notes"], null);
                var (state, school) = (boxes.State, boxes.State.CurrentMode!.Value);
                if (state.Modes.Count != 2 || state.Layout.Boxes.Count() != there || !host.IsEnabled("notes")) throw new InvalidDataException("The new mode is not a copy with its own widgets.");
                foreach (var page in state.Layout.Pages) page.Boxes.Clear();
                host.SwitchMode(state.Modes[0].Id);
                if (state.Layout.Boxes.Count() != there || host.IsEnabled("notes")) throw new InvalidDataException("The first mode did not come back.");
                host.DeleteMode(school);
            });

            File.WriteAllText(Path.Combine(sample, "script.py"), "print('hello')\n");
            File.WriteAllText(Path.Combine(sample, "broken.png"), "this is not a picture");
            File.WriteAllBytes(Path.Combine(sample, "plan.pdf"), SamplePdf());
            var picture = Path.Combine(sample, "picture.png");
            Save(picture, new PngBitmapEncoder(), Colors.SeaGreen);
            ItemRef[] shown = [.. new[] { "notes.txt", "script.py", "picture.png", "broken.png", "plan.pdf" }.Select(n => new ItemRef(Path.Combine(sample, n), ItemKind.File)), new(sample, ItemKind.Folder), new(ItemRef.RecycleBin, ItemKind.File)];
            foreach (var (item, kind) in shown.Zip(new[] { "text", "text", "picture", "icon", real ? "pdf" : "", "icon", "icon" }))
            {
                Previews.PreviewWindow? preview = null;
                await Step("preview " + Path.GetFileName(item.Path), () => preview = Previews.PreviewWindow.Open(shown, Array.IndexOf(shown, item)));
                await Expect("preview shows " + (kind.Length > 0 ? kind : "something"), () => preview!.Showing.Length > 0 && (kind.Length == 0 || preview.Showing == kind));
                await Step("preview closes", () => preview!.Close());
            }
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

        // Plays a quiet tone with a title, as a music app would, and looks whether the widget would see it.
        async Task Music()
        {
            var seen = new NowPlaying();
            NowPlaying.Song? song = null;
            try
            {
                var file = Path.Combine(sample, "tone.wav");
                using (var wav = new BinaryWriter(File.Create(file)))
                {
                    const int samples = 8000 * 20;
                    wav.Write("RIFF"u8); wav.Write(36 + samples); wav.Write("WAVEfmt "u8); wav.Write(16); wav.Write((short)1); wav.Write((short)1);
                    wav.Write(8000); wav.Write(8000); wav.Write((short)1); wav.Write((short)8); wav.Write("data"u8); wav.Write(samples);
                    for (var i = 0; i < samples; i++) wav.Write((byte)(128 + 2 * Math.Sin(i * 0.3)));
                }
                using var player = new Windows.Media.Playback.MediaPlayer();
                var tone = new Windows.Media.Playback.MediaPlaybackItem(Windows.Media.Core.MediaSource.CreateFromUri(new Uri(file)));
                var about = tone.GetDisplayProperties();
                about.Type = Windows.Media.MediaPlaybackType.Music;
                (about.MusicProperties.Title, about.MusicProperties.Artist) = ("Self-check tone", "Tidyshelf");
                tone.ApplyDisplayProperties(about);
                player.Source = tone;
                player.Play();
                for (var i = 0; i < 20 && song?.Title != "Self-check tone"; i++) { await Task.Delay(300); song = await seen.Read(); }
                report.AppendLine($"note: now playing is {(seen.Available ? "available" : "not available")}, player {player.PlaybackSession.PlaybackState}, song {song}");
                if (song?.Title != "Self-check tone") return;
                await seen.Toggle();
                for (var i = 0; i < 10 && song is not { Runs: false }; i++) { await Task.Delay(300); song = await seen.Read(); }
                await Step("REAL now playing can pause", () => { if (song is not { Runs: false }) throw new InvalidDataException("It still plays."); });
            }
            // The build server has no sound card, and its Windows may lack the media parts.
            catch (Exception e) { report.AppendLine($"note: now playing could not be tried: {e.GetType().Name} {e.Message}"); }
        }

        static void Save(string file, BitmapEncoder encoder, params Color[] colours)
        {
            foreach (var colour in colours)
            {
                var pixels = Enumerable.Repeat(new[] { colour.B, colour.G, colour.R, (byte)255 }, 64 * 64).SelectMany(p => p).ToArray();
                encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(64, 64, 96, 96, PixelFormats.Bgra32, null, pixels, 256)));
            }
            using var stream = File.Create(file);
            encoder.Save(stream);
        }

        static byte[] SamplePdf()
        {
            var text = "BT /F1 40 Tf 60 700 Td (Quick preview) Tj ET";
            string[] parts =
            [
                "<</Type/Catalog/Pages 2 0 R>>", "<</Type/Pages/Kids[3 0 R]/Count 1>>",
                "<</Type/Page/Parent 2 0 R/MediaBox[0 0 612 792]/Contents 4 0 R/Resources<</Font<</F1 5 0 R>>>>>>",
                $"<</Length {text.Length}>>stream\n{text}\nendstream", "<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>",
            ];
            var file = new StringBuilder("%PDF-1.4\n");
            var places = new List<int>();
            for (var i = 0; i < parts.Length; i++)
            {
                places.Add(file.Length);
                file.Append($"{i + 1} 0 obj{parts[i]}endobj\n");
            }
            var table = file.Length;
            file.Append($"xref\n0 {parts.Length + 1}\n0000000000 65535 f \n");
            foreach (var place in places) file.Append($"{place:D10} 00000 n \n");
            file.Append($"trailer<</Size {parts.Length + 1}/Root 1 0 R>>\nstartxref\n{table}\n%%EOF");
            return Encoding.ASCII.GetBytes(file.ToString());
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
                var file = Path.Combine(sample, "live.gif");
                Save(file, new GifBitmapEncoder(), Colors.OrangeRed, Colors.Gold);
                host.ApplyWallpaper(new WallpaperEntry { Path = file }, null);
            });
            await Task.Delay(1500);
            await Step("REAL picture of the live wallpaper", () => Picture("live"));
            // The build server's Windows may not have the layer behind the icons. The app then says so.
            report.AppendLine("note: live wallpaper " + (host.Playing != null ? "plays" : "is not possible here"));
            await Step("REAL live wallpaper stops", host.StopLiveWallpaper);

            static string Pointer() => Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Cursors", "Arrow", "")?.ToString() ?? "";
            static string Behind() => string.Join("|", Wallpapers.DesktopWallpaper.Current().Values);
            var (wallpaper, pointer) = (Behind(), Pointer());
            var lilac = Core.Looks.Scene.BuiltIn.First(s => s.Name == "Lilac");
            await Step("REAL scene", () => host.ApplyScene(lilac));
            await Expect("REAL scene changed the wallpaper and pointer", () => Behind().Contains("Night Peaks") && Pointer().Contains("Midnight") && lilac.IsOn(host.Boxes.State), 3);
            await Task.Delay(1500);
            await Step("REAL picture of the scene", () => Picture("scene"));
            await Step("REAL undo scene", host.UndoScene);
            await Expect("REAL wallpaper and pointer are back", () => Behind() == wallpaper && Pointer() == pointer, 3);
            report.AppendLine($"note: wallpaper before \"{wallpaper}\", now \"{Behind()}\"; pointer before \"{pointer}\", now \"{Pointer()}\"");
            await Step("REAL gaming mode", () => host.AddMode("Gaming", ["clock", "music"], lilac));
            await Expect("REAL mode changed the look", () => Behind().Contains("Night Peaks") && host.IsEnabled("music") && !host.IsEnabled("notes"), 3);
            await Task.Delay(1500);
            await Step("REAL picture of the mode", () => Picture("mode"));
            await Step("REAL first mode again", () => host.SwitchMode(host.Boxes.State.Modes[0].Id));
            await Expect("REAL look is back", () => Behind() == wallpaper && Pointer() == pointer && host.IsEnabled("notes"), 3);

            await Music();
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
            await Expect("REAL raised box is above other programs", () => Over() == handle, 2);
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
            host.Boxes.Settings.ClickMode = ClickMode.Double;
            Mouse(before.X + 50, before.Y + 70, 0);
            await Task.Delay(300);
            Mouse(before.X + 50, before.Y + 70, 2);
            Mouse(before.X + 50, before.Y + 70, 4);
            await Task.Delay(700);
            report.AppendLine($"note: after the click the box is active: {box.IsActive}, has the keyboard: {box.IsKeyboardFocused}, in front: {Native.ClassOf(Native.GetForegroundWindow())}, focus on {System.Windows.Input.Keyboard.FocusedElement?.GetType().Name ?? "nothing"}, chosen: {Path.GetFileName(box.Selected ?? "nothing")}");
            keybd_event(0x20, 0, 0, 0);
            keybd_event(0x20, 0, 2, 0);
            await Expect("REAL click and Space preview the file", () => app.Windows.OfType<Previews.PreviewWindow>().Any(w => w.Showing == "text"), 5);
            await Step("REAL picture of the preview", () => Picture("preview"));
            keybd_event(0x20, 0, 0, 0);
            keybd_event(0x20, 0, 2, 0);
            await Expect("REAL Space closes the preview", () => !app.Windows.OfType<Previews.PreviewWindow>().Any(), 3);
            await Step("REAL lower the box", () => DesktopHost.Raise(box, false));
            report.AppendLine("note: lowered box is " + Order());
            await Step("REAL lowered box is back on the desktop", () => { if (Native.GetWindowLongPtr(handle, Native.GwlpHwndParent) == IntPtr.Zero || (Native.GetWindowLongPtr(handle, Native.GwlExStyle).ToInt64() & 8) != 0) throw new InvalidDataException(Order()); });
            await Step("REAL picture afterwards", () => Picture("after"));
        }

        report.AppendLine(failures == 0 ? "RESULT: every screen opened" : $"RESULT: {failures} failure(s)");
        File.WriteAllText(reportPath, report.ToString());
        app.Shutdown(failures == 0 ? 0 : 1);
    }
}
