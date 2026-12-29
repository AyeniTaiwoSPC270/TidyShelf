namespace Tidyshelf.Core.Looks;

public static class TaskbarSupport
{
    /// <summary>Windows 11 22H2 redrew the taskbar, after which the call Tidyshelf uses has no visible effect.</summary>
    public static bool IsSupported(int build, out string reason)
    {
        reason = build < 17763 ? "This version of Windows is too old for taskbar styles."
            : build >= 22621 ? "Windows 11 22H2 and later draw the taskbar in a way Tidyshelf cannot restyle."
            : "";
        return reason.Length == 0;
    }
}
