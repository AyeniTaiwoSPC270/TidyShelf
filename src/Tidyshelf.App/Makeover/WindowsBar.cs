using System.Runtime.InteropServices;
using Tidyshelf.App.Interop;

namespace Tidyshelf.App.Makeover;

/// <summary>Hides the Windows taskbar and puts it back as it was.</summary>
internal static class WindowsBar
{
    [StructLayout(LayoutKind.Sequential)] private struct Edges { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct BarData { public int Size; public IntPtr Window; public uint Message, Edge; public Edges Area; public IntPtr Param; }

    [DllImport("shell32.dll")] private static extern IntPtr SHAppBarMessage(uint message, ref BarData data);
    [DllImport("user32.dll")] private static extern bool ShowWindowAsync(IntPtr window, int how);

    private static string Saved => Path.Combine(App.DataFolder, "taskbar-before.txt");

    /// <summary>True from the moment the old setting is saved until the taskbar is back.</summary>
    public static bool NeedsRestore => File.Exists(Saved);

    private static List<IntPtr> Bars()
    {
        var bars = new List<IntPtr>();
        if (Native.FindWindow("Shell_TrayWnd", null) is var main && main != IntPtr.Zero) bars.Add(main);
        for (var bar = IntPtr.Zero; (bar = Native.FindWindowEx(IntPtr.Zero, bar, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero;) bars.Add(bar);
        return bars;
    }

    private static BarData Data(IntPtr window) => new() { Size = Marshal.SizeOf<BarData>(), Window = window };

    /// <summary>The taskbar's own setting. Bit 1 is "hide the taskbar automatically".</summary>
    private static int State
    {
        get { var data = Data(Native.FindWindow("Shell_TrayWnd", null)); return (int)SHAppBarMessage(4, ref data); }
        set { var data = Data(Native.FindWindow("Shell_TrayWnd", null)); data.Param = value; SHAppBarMessage(10, ref data); }
    }

    /// <summary>
    /// The old setting is on disk before anything changes, and an earlier unrestored one is kept.
    /// Hiding automatically gives other windows the space; hiding the bar itself stops it from sliding in.
    /// </summary>
    public static void Hide()
    {
        Directory.CreateDirectory(App.DataFolder);
        if (!NeedsRestore) File.WriteAllText(Saved, State.ToString());
        if ((State & 1) == 0) State |= 1;
        KeepHidden();
    }

    /// <summary>Windows brings its bar back now and then.</summary>
    public static void KeepHidden()
    {
        foreach (var bar in Bars()) if (Native.IsWindowVisible(bar)) ShowWindowAsync(bar, Native.SwHide);
    }

    public static void Show()
    {
        foreach (var bar in Bars()) ShowWindowAsync(bar, Native.SwShow);
    }

    /// <summary>Does nothing when Tidyshelf did not hide the taskbar.</summary>
    public static void Restore()
    {
        if (!NeedsRestore) return;
        Show();
        State = int.TryParse(File.ReadAllText(Saved), out var before) ? before : 0;
        File.Delete(Saved);
    }

    /// <summary>Keeps maximised windows clear of the dock. Windows ends this by itself if Tidyshelf dies.</summary>
    public static void Reserve(IntPtr window, System.Drawing.Rectangle screen, int height)
    {
        var data = Data(window);
        data.Message = 0x8000 + 77;
        SHAppBarMessage(0 /* new */, ref data);
        data.Edge = 3;
        data.Area = new() { Left = screen.Left, Top = screen.Bottom - height, Right = screen.Right, Bottom = screen.Bottom };
        SHAppBarMessage(2 /* ask */, ref data);
        data.Area.Top = data.Area.Bottom - height;
        SHAppBarMessage(3 /* set */, ref data);
    }

    public static void Release(IntPtr window)
    {
        var data = Data(window);
        SHAppBarMessage(1 /* remove */, ref data);
    }
}
