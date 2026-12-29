using System.Runtime.InteropServices;
using System.Text;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Desktop;

namespace Tidyshelf.App.Makeover;

/// <summary>The windows a taskbar would show.</summary>
internal sealed class OpenWindows
{
    [StructLayout(LayoutKind.Sequential)] private struct Key { public Guid Group; public int Id; }
    [StructLayout(LayoutKind.Sequential)] private struct Value { public ushort Kind, A, B, C; public IntPtr Data, More; }

    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out Key key);
        [PreserveSig] int GetValue(in Key key, out Value value);
    }

    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr window, uint which);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr window, StringBuilder text, int size);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);
    [DllImport("shell32.dll")] private static extern int SHGetPropertyStoreForWindow(IntPtr window, in Guid id, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore? store);
    [DllImport("ole32.dll")] private static extern int PropVariantClear(ref Value value);
    [DllImport("kernel32.dll")] private static extern IntPtr OpenProcess(uint access, bool inherit, int id);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder name, ref int size);

    // In the order they were first seen, so that places on the dock do not jump about.
    private readonly List<(IntPtr Window, string Exe, string? Id)> _known = [];

    public List<OpenWindow> List()
    {
        var found = new HashSet<IntPtr>();
        Native.EnumWindows((window, _) => { if (Belongs(window)) found.Add(window); return true; }, IntPtr.Zero);
        _known.RemoveAll(k => !found.Contains(k.Window));
        foreach (var window in found.Where(w => _known.All(k => k.Window != w)).ToList())
            _known.Add((window, Program(window), AppId(window)));
        return _known.Select(k => new OpenWindow(k.Window, Title(k.Window), k.Exe, k.Id ?? (k.Exe.EndsWith("\\explorer.exe", StringComparison.OrdinalIgnoreCase) ? InstalledApps.Explorer : null))).ToList();
    }

    private static bool Belongs(IntPtr window)
    {
        if (!Native.IsWindowVisible(window)) return false;
        var style = Native.GetWindowLongPtr(window, Native.GwlExStyle).ToInt64();
        const long appWindow = 0x40000, noActivate = 0x8000000;
        if ((style & appWindow) == 0 && ((style & (Native.WsExToolWindow | noActivate)) != 0 || GetWindow(window, 4 /* owner */) != IntPtr.Zero)) return false;
        // Store apps in the background and windows on other virtual desktops are "cloaked": there, but not shown.
        if (DwmGetWindowAttribute(window, 14, out var cloaked, 4) == 0 && cloaked != 0) return false;
        return Title(window).Length > 0;
    }

    private static string Title(IntPtr window)
    {
        var text = new StringBuilder(256);
        GetWindowText(window, text, text.Capacity);
        return text.ToString();
    }

    private static string Program(IntPtr window)
    {
        Native.GetWindowThreadProcessId(window, out var id);
        var process = OpenProcess(0x1000 /* query limited */, false, id);
        if (process == IntPtr.Zero) return "";
        try
        {
            var name = new StringBuilder(1024);
            var size = name.Capacity;
            return QueryFullProcessImageName(process, 0, name, ref size) ? name.ToString() : "";
        }
        finally { CloseHandle(process); }
    }

    private static string? AppId(IntPtr window)
    {
        if (SHGetPropertyStoreForWindow(window, typeof(IPropertyStore).GUID, out var store) != 0 || store == null) return null;
        try
        {
            var key = new Key { Group = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), Id = 5 };
            if (store.GetValue(key, out var value) != 0) return null;
            var id = value.Kind == 31 /* text */ ? Marshal.PtrToStringUni(value.Data) : null;
            PropVariantClear(ref value);
            return string.IsNullOrEmpty(id) ? null : id;
        }
        finally { Marshal.ReleaseComObject(store); }
    }
}
