using System.Windows.Media;
using System.Windows.Threading;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Looks;

/// <summary>Restyles the taskbar. Windows resets the effect often, so it is applied again every second.</summary>
internal static class Taskbar
{
    private static DispatcherTimer? _timer;
    private static string Marker => Path.Combine(App.DataFolder, "taskbar-styled");

    private static IEnumerable<IntPtr> Bars()
    {
        var main = Native.FindWindow("Shell_TrayWnd", null);
        if (main != IntPtr.Zero) yield return main;
        for (var bar = IntPtr.Zero; (bar = Native.FindWindowEx(IntPtr.Zero, bar, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero;)
            yield return bar;
    }

    public static void Apply(TaskbarStyle style, string colour)
    {
        if (style == TaskbarStyle.Unchanged) { Restore(); return; }
        Directory.CreateDirectory(App.DataFolder);
        File.WriteAllText(Marker, "Tidyshelf restyled the taskbar. Run Tidyshelf.App.exe --restore-taskbar, or restart Explorer.");

        uint abgr = 0;
        if (style == TaskbarStyle.Colour)
        {
            var c = (Color)ColorConverter.ConvertFromString(colour);
            abgr = 0xE0000000u | (uint)(c.B << 16 | c.G << 8 | c.R);
        }
        var accent = style == TaskbarStyle.Blur ? Composition.Accent.Blur : Composition.Accent.TransparentGradient;

        _timer?.Stop();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        void Paint() { foreach (var bar in Bars()) Composition.Set(bar, accent, abgr); }
        _timer.Tick += (_, _) => Paint();
        _timer.Start();
        Paint();
    }

    public static void Restore()
    {
        _timer?.Stop();
        _timer = null;
        if (!File.Exists(Marker)) return;
        foreach (var bar in Bars()) Composition.Set(bar, Composition.Accent.Disabled);
        File.Delete(Marker);
    }
}
