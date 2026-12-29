using System.Windows;
using System.Windows.Interop;

namespace Tidyshelf.App.Interop;

/// <summary>Keeps a window on the desktop: above the wallpaper and icons, below normal windows.</summary>
public static class DesktopHost
{
    private static HwndSource? _listener;
    private static uint _taskbarCreated;
    private static readonly HashSet<IntPtr> Raised = [];

    /// <summary>Raised after Explorer restarts. Desktop windows should be recreated.</summary>
    public static event EventHandler? ExplorerRestarted;

    /// <summary>Set when the owner method fails and the bottom-most fallback is in use.</summary>
    public static bool UsingFallback { get; private set; }

    /// <summary>Starts listening for Explorer restarts. Call once at startup.</summary>
    public static void Start()
    {
        if (_listener != null) return;
        _taskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");
        // A hidden top-level window: broadcasts do not reach message-only windows,
        // and it has no owner, so it survives Explorer going away.
        _listener = new HwndSource(new HwndSourceParameters("TidyshelfListener") { WindowStyle = 0, Width = 0, Height = 0 });
        _listener.AddHook((IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled) =>
        {
            if (msg == _taskbarCreated) ExplorerRestarted?.Invoke(null, EventArgs.Empty);
            return IntPtr.Zero;
        });
    }

    public static void Attach(Window window)
    {
        Start();
        if (new WindowInteropHelper(window).Handle != IntPtr.Zero) Hook(window);
        else window.SourceInitialized += (_, _) => Hook(window);
    }

    private static void Hook(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        window.ShowInTaskbar = false;
        var style = Native.GetWindowLongPtr(handle, Native.GwlExStyle).ToInt64();
        Native.SetWindowLongPtr(handle, Native.GwlExStyle, new IntPtr(style | Native.WsExToolWindow));

        var desktop = FindDesktop();
        if (desktop != IntPtr.Zero)
            Native.SetWindowLongPtr(handle, Native.GwlpHwndParent, desktop);
        else
            UsingFallback = true;

        HwndSource.FromHwnd(handle)!.AddHook(KeepAtBottom);
        window.Closed += (_, _) => Raised.Remove(handle);
        Lower(handle);
    }

    /// <summary>Temporarily brings a desktop window above normal windows (quick access).</summary>
    public static void Raise(Window window, bool raised)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero) return;
        const uint flags = Native.SwpNoMove | Native.SwpNoSize | Native.SwpNoActivate;
        if (raised)
        {
            Raised.Add(handle);
            // Windows never lets a window that belongs to the desktop come above other programs.
            Native.SetWindowLongPtr(handle, Native.GwlpHwndParent, IntPtr.Zero);
            Native.SetWindowPos(handle, Native.HwndTopmost, 0, 0, 0, 0, flags);
        }
        else
        {
            Native.SetWindowPos(handle, Native.HwndNoTopmost, 0, 0, 0, 0, flags);
            Raised.Remove(handle);
            if (FindDesktop() is var desktop && desktop != IntPtr.Zero) Native.SetWindowLongPtr(handle, Native.GwlpHwndParent, desktop);
            Lower(handle);
        }
    }

    private static void Lower(IntPtr handle) =>
        Native.SetWindowPos(handle, Native.HwndBottom, 0, 0, 0, 0, Native.SwpNoMove | Native.SwpNoSize | Native.SwpNoActivate);

    private static unsafe IntPtr KeepAtBottom(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Native.WmWindowPosChanging && !Raised.Contains(hwnd))
        {
            var pos = (Native.WindowPos*)lParam;
            if ((pos->Flags & Native.SwpNoZOrder) == 0) pos->HwndInsertAfter = Native.HwndBottom;
        }
        return IntPtr.Zero;
    }

    /// <summary>The window that hosts the desktop icons: Progman, or a WorkerW on some setups.</summary>
    internal static IntPtr FindDesktop()
    {
        var progman = Native.FindWindow("Progman", null);
        if (Native.FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) return progman;

        var found = IntPtr.Zero;
        Native.EnumWindows((top, _) =>
        {
            if (Native.FindWindowEx(top, IntPtr.Zero, "SHELLDLL_DefView", null) == IntPtr.Zero) return true;
            found = top;
            return false;
        }, IntPtr.Zero);
        return found != IntPtr.Zero ? found : progman;
    }
}
