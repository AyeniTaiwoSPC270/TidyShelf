using System.Text;
using System.Windows;
using Tidyshelf.App.Interop;

namespace Tidyshelf.App;

/// <summary>Uses one part of Windows and quits. A part that Windows cannot take down again would crash the app on quitting.</summary>
internal static class ExitCheck
{
    public static async Task Run(Application app, string part)
    {
        var code = 0;
        var folder = Directory.CreateTempSubdirectory("tidyshelf-exit-").FullName;
        try
        {
            if (part == "pdf")
            {
                var file = Path.Combine(folder, "plan.pdf");
                File.WriteAllBytes(file, SamplePdf());
                var preview = Previews.PreviewWindow.Open([Core.Desktop.DesktopScanner.Describe(file)], 0);
                await Task.Delay(3000);
                preview.Close();
            }
            if (part is "tone" or "both")
            {
                using var player = Tone(folder);
                await Task.Delay(1500);
                if (part == "both") await Ask();
            }
            if (part == "playing") await Ask();
            if (part == "mouse") code = await Mouse();
            await Task.Delay(500);
        }
        finally { app.Shutdown(code); }

        static async Task Ask()
        {
            var playing = new NowPlaying();
            for (var i = 0; i < 5; i++) { await playing.Read(); await Task.Delay(300); }
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern void mouse_event(uint flags, int x, int y, uint data, IntPtr extra);

    /// <summary>The pointer must keep moving while the app is busy, or the whole PC seems to stutter.</summary>
    private static async Task<int> Mouse()
    {
        using var clicks = new DesktopClicks();
        await Task.Delay(500);
        var slowest = Task.Run(async () =>
        {
            await Task.Delay(300);
            var longest = 0L;
            for (var i = 0; i < 5; i++)
            {
                var before = System.Windows.Forms.Cursor.Position;
                var clock = System.Diagnostics.Stopwatch.StartNew();
                mouse_event(1 /* move */, i % 2 == 0 ? 20 : -20, 0, 0, IntPtr.Zero);
                while (System.Windows.Forms.Cursor.Position == before && clock.ElapsedMilliseconds < 3000) await Task.Delay(1);
                longest = Math.Max(longest, clock.ElapsedMilliseconds);
                await Task.Delay(50);
            }
            return longest;
        });
        // Stands for a slow piece of drawing on the interface thread.
        Thread.Sleep(3000);
        var took = await slowest;
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "mouse-check.txt"), $"The pointer took {took} ms at most.\n");
        return took < 100 ? 0 : 1;
    }

    /// <summary>Plays a quiet tone with a title, as a music app would.</summary>
    public static Windows.Media.Playback.MediaPlayer Tone(string folder)
    {
        var file = Path.Combine(folder, "tone.wav");
        using (var wav = new BinaryWriter(File.Create(file)))
        {
            const int samples = 8000 * 20;
            wav.Write("RIFF"u8); wav.Write(36 + samples); wav.Write("WAVEfmt "u8); wav.Write(16); wav.Write((short)1); wav.Write((short)1);
            wav.Write(8000); wav.Write(8000); wav.Write((short)1); wav.Write((short)8); wav.Write("data"u8); wav.Write(samples);
            for (var i = 0; i < samples; i++) wav.Write((byte)(128 + 2 * Math.Sin(i * 0.3)));
        }
        var player = new Windows.Media.Playback.MediaPlayer();
        var tone = new Windows.Media.Playback.MediaPlaybackItem(Windows.Media.Core.MediaSource.CreateFromUri(new Uri(file)));
        var about = tone.GetDisplayProperties();
        about.Type = Windows.Media.MediaPlaybackType.Music;
        (about.MusicProperties.Title, about.MusicProperties.Artist) = ("Self-check tone", "Tidyshelf");
        tone.ApplyDisplayProperties(about);
        player.Source = tone;
        player.Play();
        return player;
    }

    public static byte[] SamplePdf()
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
}
