using System.Runtime.InteropServices;

namespace DockTest;

/// <summary>Hides the Windows taskbar and puts it back exactly as it was.</summary>
internal static class WindowsBar
{
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct BarData { public int Size; public IntPtr Window; public uint Message, Edge; public Rect Area; public IntPtr Param; }

    [DllImport("shell32.dll")] private static extern IntPtr SHAppBarMessage(uint message, ref BarData data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string name, string? title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string name, string? title);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr window, int how);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);

    public static string Folder { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Tidyshelf-Dock-Test");
    private static string Saved => Path.Combine(Folder, "taskbar-before.txt");
    private static string Log => Path.Combine(Folder, "log.txt");

    public static void Write(string line)
    {
        try { Directory.CreateDirectory(Folder); File.AppendAllText(Log, $"{DateTime.Now:s} {line}\n"); }
        catch (IOException) { }
    }

    public static bool IsHidden => Bars().Any() && !Bars().Any(IsWindowVisible);
    public static bool NeedsRestore => File.Exists(Saved);

    private static List<IntPtr> Bars()
    {
        var bars = new List<IntPtr>();
        if (FindWindow("Shell_TrayWnd", null) is var main && main != IntPtr.Zero) bars.Add(main);
        for (var bar = IntPtr.Zero; (bar = FindWindowEx(IntPtr.Zero, bar, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero;) bars.Add(bar);
        return bars;
    }

    private static BarData Data(IntPtr window) => new() { Size = Marshal.SizeOf<BarData>(), Window = window };

    private static int State
    {
        get { var data = Data(FindWindow("Shell_TrayWnd", null)); return (int)SHAppBarMessage(4 /* get state */, ref data); }
        set { var data = Data(FindWindow("Shell_TrayWnd", null)); data.Param = value; SHAppBarMessage(10 /* set state */, ref data); }
    }

    /// <summary>The old setting is on disk before anything changes, and an earlier unrestored one is kept.</summary>
    public static void SaveState()
    {
        Directory.CreateDirectory(Folder);
        if (!NeedsRestore) File.WriteAllText(Saved, State.ToString());
    }

    /// <summary>Auto-hide gives other windows the space back; hiding the bar itself stops it from sliding in.</summary>
    public static void Hide()
    {
        if ((State & 1) == 0) State = State | 1;
        foreach (var bar in Bars()) if (IsWindowVisible(bar)) ShowWindow(bar, 0);
    }

    public static void Show()
    {
        foreach (var bar in Bars()) ShowWindow(bar, 5);
    }

    public static void Restore()
    {
        Show();
        if (!NeedsRestore) return;
        State = int.TryParse(File.ReadAllText(Saved), out var before) ? before : 0;
        File.Delete(Saved);
    }

    /// <summary>Keeps maximised windows clear of the dock. Windows ends this by itself if the program dies.</summary>
    public static Rect Reserve(IntPtr window, Rect screen, int height)
    {
        var data = Data(window);
        data.Message = 0x8000 + 77;
        SHAppBarMessage(0 /* new */, ref data);
        data.Edge = 3;
        data.Area = screen with { Top = screen.Bottom - height };
        SHAppBarMessage(2 /* ask */, ref data);
        data.Area.Top = data.Area.Bottom - height;
        SHAppBarMessage(3 /* set */, ref data);
        return data.Area;
    }

    public static void Release(IntPtr window)
    {
        var data = Data(window);
        SHAppBarMessage(1 /* remove */, ref data);
    }
}
