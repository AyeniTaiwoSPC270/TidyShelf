using Microsoft.Win32;

namespace Tidyshelf.App.Interop;

/// <summary>The only registry entries Tidyshelf adds for itself. Both are per user and removable.</summary>
internal static class Registration
{
    private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Menu = @"Software\Classes\Directory\Background\shell\Tidyshelf";

    private static string Exe => Environment.ProcessPath!;

    public static void StartWithWindows(bool on)
    {
        using var key = Registry.CurrentUser.CreateSubKey(Run);
        if (on) key.SetValue("Tidyshelf", $"\"{Exe}\" --startup");
        else key.DeleteValue("Tidyshelf", false);
    }

    public static bool HasDesktopMenu
    {
        get { using var key = Registry.CurrentUser.OpenSubKey(Menu); return key != null; }
    }

    public static void DesktopMenu(bool on)
    {
        if (!on) { Registry.CurrentUser.DeleteSubKeyTree(Menu, false); return; }
        using var key = Registry.CurrentUser.CreateSubKey(Menu);
        key.SetValue(null, L.T("New Tidyshelf box"));
        key.SetValue("Icon", Exe);
        using var command = key.CreateSubKey("command");
        command.SetValue(null, $"\"{Exe}\" --new-box");
    }
}
