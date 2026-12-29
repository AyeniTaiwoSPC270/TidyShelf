using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;
using Tidyshelf.Core.Desktop;

namespace Tidyshelf.App.Interop;

public sealed class Hotkeys : IDisposable
{
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);

    private readonly HwndSource _window = new(new HwndSourceParameters("TidyshelfHotkeys") { WindowStyle = 0, Width = 0, Height = 0 });
    private readonly Dictionary<int, (Gesture Gesture, Action Down, Action? Up)> _keys = [];
    private int _next = 1;

    public Hotkeys() => _window.AddHook(Hook);

    /// <summary>Returns false when the gesture is invalid or another program already owns it.</summary>
    public bool Register(string gesture, Action down, Action? up)
    {
        if (!Gesture.TryParse(gesture, out var parsed)) return false;
        const uint noRepeat = 0x4000;
        if (!RegisterHotKey(_window.Handle, _next, (uint)parsed.Modifiers | noRepeat, (uint)parsed.Key)) return false;
        _keys[_next++] = (parsed, down, up);
        return true;
    }

    public void Clear()
    {
        foreach (var id in _keys.Keys) UnregisterHotKey(_window.Handle, id);
        _keys.Clear();
    }

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        if (msg != 0x312 /* WM_HOTKEY */ || !_keys.TryGetValue((int)w, out var entry)) return IntPtr.Zero;
        handled = true;
        entry.Down();
        if (entry.Up is { } up)
        {
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            timer.Tick += (_, _) =>
            {
                if ((GetAsyncKeyState(entry.Gesture.Key) & 0x8000) != 0) return;
                timer.Stop();
                up();
            };
            timer.Start();
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        Clear();
        _window.Dispose();
    }
}
