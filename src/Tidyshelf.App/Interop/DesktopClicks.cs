using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;
using Rect = Tidyshelf.Core.Model.Rect;

namespace Tidyshelf.App.Interop;

/// <summary>Notices double-clicks and drags on empty desktop with a low-level mouse hook. It never swallows input.</summary>
public sealed class DesktopClicks : IDisposable
{
    private delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);

    [StructLayout(LayoutKind.Sequential)] private struct Point { public int X, Y; }

    [DllImport("user32.dll")] private static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string? name);
    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, StringBuilder name, int max);
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] private static extern uint GetDoubleClickTime();

    private readonly HookProc _proc;
    private IntPtr _hook;
    private Dispatcher? _thread;
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private Point? _down;
    private Point _lastClick;
    private long _lastClickAt;

    public event Action? DoubleClicked;
    public event Action<Rect>? Dragged;

    public DesktopClicks()
    {
        _proc = Hook;
        // Windows holds every movement of the pointer until this has seen it, so it has a thread of its own
        // that is never busy. On the interface thread the whole PC stuttered whenever something was drawn.
        var ready = new ManualResetEventSlim();
        var thread = new Thread(() =>
        {
            _hook = SetWindowsHookEx(14 /* WH_MOUSE_LL */, _proc, GetModuleHandle(null), 0);
            _thread = Dispatcher.CurrentDispatcher;
            ready.Set();
            Dispatcher.Run();
            UnhookWindowsHookEx(_hook);
        }) { IsBackground = true, Name = "Mouse" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait();
    }

    private IntPtr Hook(int code, IntPtr w, IntPtr l)
    {
        if (code >= 0 && (w == 0x201 || w == 0x202))
        {
            var point = Marshal.PtrToStructure<Point>(l);
            var down = w == 0x201;
            var time = Environment.TickCount64;
            // Return quickly: the work happens after the click has reached Explorer.
            _dispatcher.BeginInvoke(DispatcherPriority.Background, () => Handle(point, down, time));
        }
        return CallNextHookEx(_hook, code, w, l);
    }

    private void Handle(Point point, bool down, long time)
    {
        if (down)
        {
            _down = IsDesktop(point) ? point : null;
            return;
        }
        if (_down is not { } start) return;
        _down = null;
        if (!IsDesktop(point) || HasSelection(point)) { _lastClickAt = 0; return; }

        var width = Math.Abs(point.X - start.X);
        var height = Math.Abs(point.Y - start.Y);
        if (width > 60 && height > 60)
        {
            _lastClickAt = 0;
            var scale = Shell.Scale;
            Dragged?.Invoke(new Rect(Math.Min(start.X, point.X) / scale, Math.Min(start.Y, point.Y) / scale, width / scale, height / scale));
        }
        else if (width < 5 && height < 5)
        {
            if (time - _lastClickAt <= GetDoubleClickTime() && Math.Abs(point.X - _lastClick.X) < 5 && Math.Abs(point.Y - _lastClick.Y) < 5)
            {
                _lastClickAt = 0;
                DoubleClicked?.Invoke();
            }
            else (_lastClick, _lastClickAt) = (point, time);
        }
    }

    private static string ClassOf(IntPtr window)
    {
        var name = new StringBuilder(64);
        GetClassName(window, name, name.Capacity);
        return name.ToString();
    }

    private static bool IsDesktop(Point point)
    {
        var window = WindowFromPoint(point);
        if (ClassOf(window) is "Progman" or "WorkerW" or "SHELLDLL_DefView") return true;
        // Other programs use SysListView32 too, so it must be the desktop's own.
        var view = Native.FindWindowEx(DesktopHost.FindDesktop(), IntPtr.Zero, "SHELLDLL_DefView", null);
        return view != IntPtr.Zero && window == Native.FindWindowEx(view, IntPtr.Zero, "SysListView32", null);
    }

    /// <summary>A click on an icon selects it, so a selection means the desktop there was not empty.</summary>
    private static bool HasSelection(Point point)
    {
        var window = WindowFromPoint(point);
        return ClassOf(window) == "SysListView32" && SendMessage(window, 0x1032 /* LVM_GETSELECTEDCOUNT */, IntPtr.Zero, IntPtr.Zero) != IntPtr.Zero;
    }

    public void Dispose() => _thread?.InvokeShutdown();
}
