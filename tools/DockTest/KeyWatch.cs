using System.Runtime.InteropServices;
using System.Windows.Threading;
using Tidyshelf.Core.Desktop;

namespace DockTest;

/// <summary>Catches the Windows key pressed alone. It runs on its own thread, so a busy window cannot delay typing.</summary>
internal sealed class KeyWatch : IDisposable
{
    private delegate IntPtr Hook(int code, IntPtr message, IntPtr data);
    [StructLayout(LayoutKind.Sequential)] private struct Key { public int Code, Scan, Flags, Time; public IntPtr Extra; }

    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowsHookEx(int kind, Hook hook, IntPtr module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string? name);
    [DllImport("user32.dll")] private static extern void keybd_event(byte key, byte scan, uint flags, IntPtr extra);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);

    private const int Mark = 0x71D7;
    private readonly WinKeyTap _keys = new();
    private readonly Hook _keyHook, _mouseHook;
    private readonly Action _tapped;
    private readonly Action<int> _combination;
    private Dispatcher? _thread;

    /// <summary>While true (a game or video fills the screen) every key goes to Windows as usual.</summary>
    public volatile bool Paused;
    public bool Works { get; private set; }

    public KeyWatch(Action tapped, Action<int> combination)
    {
        (_tapped, _combination, _keyHook, _mouseHook) = (tapped, combination, OnKey, OnMouse);
        using var ready = new ManualResetEventSlim();
        var thread = new Thread(() =>
        {
            var module = GetModuleHandle(null);
            var keys = SetWindowsHookEx(13, _keyHook, module, 0);
            var mouse = SetWindowsHookEx(14, _mouseHook, module, 0);
            Works = keys != IntPtr.Zero;
            _thread = Dispatcher.CurrentDispatcher;
            ready.Set();
            Dispatcher.Run();
            UnhookWindowsHookEx(keys);
            UnhookWindowsHookEx(mouse);
        }) { IsBackground = true, Name = "Keys" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait();
    }

    /// <summary>Presses the Windows key with a letter, for example A for the Wi-Fi and sound panel.</summary>
    public static void Send(char letter)
    {
        keybd_event(0x5B, 0, 0, Mark);
        keybd_event((byte)letter, 0, 0, Mark);
        keybd_event((byte)letter, 0, 2, Mark);
        keybd_event(0x5B, 0, 2, Mark);
    }

    private IntPtr OnKey(int code, IntPtr message, IntPtr data)
    {
        if (code < 0) return CallNextHookEx(0, code, message, data);
        var key = Marshal.PtrToStructure<Key>(data);
        if (key.Extra == Mark) return CallNextHookEx(0, code, message, data);
        var win = key.Code is 0x5B or 0x5C;
        if (message is 0x100 or 0x104)
        {
            // The lock screen and administrator prompts swallow releases, so stale keys are dropped here.
            if (win && !_keys.Held.Contains(key.Code) && _keys.Held.All(k => GetAsyncKeyState(k) >= 0)) _keys.Reset();
            _keys.Down(key.Code);
            if (!win && _keys.Held.Any(k => k is 0x5B or 0x5C)) _combination(key.Code);
        }
        else if (_keys.Up(key.Code) && !Paused)
        {
            // Windows opens Start only if nothing came between press and release, so an unused key is put there.
            keybd_event(0xE8, 0, 0, Mark);
            keybd_event(0xE8, 0, 2, Mark);
            keybd_event((byte)key.Code, 0, 2 | 1, Mark);
            _tapped();
            return 1;
        }
        return CallNextHookEx(0, code, message, data);
    }

    private IntPtr OnMouse(int code, IntPtr message, IntPtr data)
    {
        if (code >= 0 && message != 0x200) _keys.Interrupt();
        return CallNextHookEx(0, code, message, data);
    }

    public void Dispose() => _thread?.InvokeShutdown();
}
