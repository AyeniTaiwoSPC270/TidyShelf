using System.Diagnostics;
using System.Windows;

namespace DockTest;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        switch (args)
        {
            case ["--restore"]:
                foreach (var other in Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName).Where(p => p.Id != Environment.ProcessId)) other.Kill();
                WindowsBar.Restore();
                return 0;
            case ["--guard", var id]:
                Guard(int.Parse(id));
                return 0;
        }

        using var single = new Mutex(true, "Tidyshelf-Dock-Test", out var first);
        if (!first) return 0;
        // The guard starts, and the old setting is saved, before anything is hidden.
        WindowsBar.SaveState();
        Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { ArgumentList = { "--guard", Environment.ProcessId.ToString() }, UseShellExecute = false });
        try { new Application().Run(new Dock()); }
        finally { WindowsBar.Restore(); }
        return 0;
    }

    /// <summary>Waits for the test to end in any way, then makes sure the taskbar is back.</summary>
    private static void Guard(int id)
    {
        try { Process.GetProcessById(id).WaitForExit(); }
        catch (ArgumentException) { }
        if (!WindowsBar.NeedsRestore) return;
        WindowsBar.Restore();
        WindowsBar.Write("The test ended without cleaning up; the guard put the taskbar back.");
        File.WriteAllText(Path.Combine(WindowsBar.Folder, "crash-recovered"), "");
    }
}
