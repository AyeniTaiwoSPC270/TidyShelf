using System.Runtime.InteropServices;
using Rect = Tidyshelf.Core.Model.Rect;

namespace Tidyshelf.App.Interop;

/// <summary>Reads where the desktop icons are. The list view lives in Explorer, so its memory is borrowed.</summary>
internal static class IconPositions
{
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint process);
    [DllImport("kernel32.dll")] private static extern IntPtr OpenProcess(uint access, bool inherit, uint id);
    [DllImport("kernel32.dll")] private static extern IntPtr VirtualAllocEx(IntPtr process, IntPtr address, IntPtr size, uint type, uint protect);
    [DllImport("kernel32.dll")] private static extern bool VirtualFreeEx(IntPtr process, IntPtr address, IntPtr size, uint type);
    [DllImport("kernel32.dll")] private static extern bool ReadProcessMemory(IntPtr process, IntPtr address, int[] buffer, IntPtr size, out IntPtr read);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);

    public static IReadOnlyList<Rect> Read()
    {
        var view = Native.FindWindowEx(DesktopHost.FindDesktop(), IntPtr.Zero, "SHELLDLL_DefView", null);
        var list = view == IntPtr.Zero ? IntPtr.Zero : Native.FindWindowEx(view, IntPtr.Zero, "SysListView32", null);
        if (list == IntPtr.Zero || !Native.IsWindowVisible(list)) return [];

        GetWindowThreadProcessId(list, out var id);
        var process = OpenProcess(0x8 | 0x10 | 0x20 /* VM operation, read, write */, false, id);
        if (process == IntPtr.Zero) return [];
        var memory = VirtualAllocEx(process, IntPtr.Zero, 8, 0x3000, 0x4);
        try
        {
            if (memory == IntPtr.Zero) return [];
            var count = (int)SendMessage(list, 0x1004 /* LVM_GETITEMCOUNT */, IntPtr.Zero, IntPtr.Zero);
            var spacing = (long)SendMessage(list, 0x1033 /* LVM_GETITEMSPACING */, IntPtr.Zero, IntPtr.Zero);
            var width = (spacing & 0xFFFF) / Shell.Scale;
            var height = ((spacing >> 16) & 0xFFFF) / Shell.Scale;
            var origin = System.Windows.Forms.SystemInformation.VirtualScreen;
            var result = new List<Rect>();
            var point = new int[2];
            for (var i = 0; i < count; i++)
            {
                SendMessage(list, 0x1010 /* LVM_GETITEMPOSITION */, i, memory);
                if (ReadProcessMemory(process, memory, point, 8, out _))
                    result.Add(new Rect((point[0] + origin.X) / Shell.Scale, (point[1] + origin.Y) / Shell.Scale, width, height));
            }
            return result;
        }
        finally
        {
            if (memory != IntPtr.Zero) VirtualFreeEx(process, memory, IntPtr.Zero, 0x8000);
            CloseHandle(process);
        }
    }
}
