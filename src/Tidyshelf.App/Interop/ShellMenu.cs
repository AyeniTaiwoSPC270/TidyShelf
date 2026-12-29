using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Tidyshelf.App.Interop;

/// <summary>The classic Explorer right-click menu for one file, with our own entry on top.</summary>
internal static class ShellMenu
{
    [ComImport, Guid("000214e4-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IContextMenu
    {
        [PreserveSig] int QueryContextMenu(IntPtr menu, uint index, uint first, uint last, uint flags);
        [PreserveSig] int InvokeCommand(ref InvokeInfo info);
        [PreserveSig] int GetCommandString(UIntPtr id, uint flags, IntPtr reserved, IntPtr name, uint size);
    }

    [ComImport, Guid("000214f4-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IContextMenu2
    {
        [PreserveSig] int QueryContextMenu(IntPtr menu, uint index, uint first, uint last, uint flags);
        [PreserveSig] int InvokeCommand(ref InvokeInfo info);
        [PreserveSig] int GetCommandString(UIntPtr id, uint flags, IntPtr reserved, IntPtr name, uint size);
        [PreserveSig] int HandleMenuMsg(uint msg, IntPtr w, IntPtr l);
    }

    [ComImport, Guid("000214E6-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellFolder
    {
        void ParseDisplayName();
        void EnumObjects();
        void BindToObject();
        void BindToStorage();
        void CompareIDs();
        void CreateViewObject();
        void GetAttributesOf();
        [PreserveSig] int GetUIObjectOf(IntPtr owner, uint count, [MarshalAs(UnmanagedType.LPArray)] IntPtr[] children,
            ref Guid iid, IntPtr reserved, [MarshalAs(UnmanagedType.IUnknown)] out object result);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct InvokeInfo
    {
        public int Size, Mask;
        public IntPtr Hwnd, Verb, Parameters, Directory;
        public int Show, HotKey;
        public IntPtr Icon;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHParseDisplayName(string name, IntPtr context, out IntPtr pidl, uint attributes, out uint result);

    [DllImport("shell32.dll")]
    private static extern int SHBindToParent(IntPtr pidl, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellFolder folder, out IntPtr child);

    [DllImport("user32.dll")] private static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll")] private static extern bool DestroyMenu(IntPtr menu);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool AppendMenu(IntPtr menu, uint flags, UIntPtr id, string? text);
    [DllImport("user32.dll")] private static extern int TrackPopupMenuEx(IntPtr menu, uint flags, int x, int y, IntPtr owner, IntPtr parameters);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("ole32.dll")] private static extern void CoTaskMemFree(IntPtr memory);

    public static void Show(Window owner, string path, string extraText, Action extra)
    {
        if (SHParseDisplayName(path, IntPtr.Zero, out var pidl, 0, out _) != 0) { extra(); return; }
        var menu = CreatePopupMenu();
        try
        {
            var folderId = typeof(IShellFolder).GUID;
            Marshal.ThrowExceptionForHR(SHBindToParent(pidl, ref folderId, out var folder, out var child));
            var menuId = typeof(IContextMenu).GUID;
            var handle = new WindowInteropHelper(owner).Handle;
            Marshal.ThrowExceptionForHR(folder.GetUIObjectOf(handle, 1, [child], ref menuId, IntPtr.Zero, out var result));
            var context = (IContextMenu)result;

            const uint first = 10, last = 0x7FFF;
            AppendMenu(menu, 0, 1, extraText);
            AppendMenu(menu, 0x800 /* separator */, 0, null);
            context.QueryContextMenu(menu, 2, first, last, 0);

            var source = HwndSource.FromHwnd(handle)!;
            HwndSourceHook hook = (IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled) =>
            {
                // Owner-drawn submenus such as "Send to" need these messages forwarded.
                if (context is IContextMenu2 two && msg is 0x117 or 0x2B or 0x2C) handled = two.HandleMenuMsg((uint)msg, w, l) == 0;
                return IntPtr.Zero;
            };
            source.AddHook(hook);
            var cursor = System.Windows.Forms.Cursor.Position;
            SetForegroundWindow(handle);
            var chosen = TrackPopupMenuEx(menu, 0x100 /* return command */, cursor.X, cursor.Y, handle, IntPtr.Zero);
            source.RemoveHook(hook);

            if (chosen == 1) extra();
            else if (chosen >= first)
            {
                var info = new InvokeInfo { Size = Marshal.SizeOf<InvokeInfo>(), Hwnd = handle, Verb = new IntPtr(chosen - first), Show = 1 };
                context.InvokeCommand(ref info);
            }
        }
        finally
        {
            DestroyMenu(menu);
            CoTaskMemFree(pidl);
        }
    }
}
