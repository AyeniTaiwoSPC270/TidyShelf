namespace Tidyshelf.App.Interop;

/// <summary>Shows or hides the real desktop icon view. Nothing is written to the registry.</summary>
public static class DesktopIcons
{
    private static IntPtr ListView()
    {
        var view = Native.FindWindowEx(DesktopHost.FindDesktop(), IntPtr.Zero, "SHELLDLL_DefView", null);
        return view == IntPtr.Zero ? IntPtr.Zero : Native.FindWindowEx(view, IntPtr.Zero, "SysListView32", null);
    }

    public static bool IsVisible => ListView() is var list && list != IntPtr.Zero && Native.IsWindowVisible(list);

    public static void SetVisible(bool visible)
    {
        var list = ListView();
        if (list != IntPtr.Zero) Native.ShowWindow(list, visible ? Native.SwShow : Native.SwHide);
    }
}
