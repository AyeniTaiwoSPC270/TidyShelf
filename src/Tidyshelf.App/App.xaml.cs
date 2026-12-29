using System.Windows;
using Tidyshelf.App.Boxes;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Storage;

namespace Tidyshelf.App;

public partial class App : Application
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] private static extern bool TerminateProcess(IntPtr process, uint exitCode);

    private AppHost? _host;
    private SingleInstance? _instance;

    public static string DataFolder { get; private set; } = Core.Extras.DataLocation.Choose(
        AppContext.BaseDirectory, Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Contains("--restore-icons"))
        {
            DesktopIcons.SetVisible(true);
            File.Delete(Path.Combine(DataFolder, "icons-hidden"));
            Shutdown();
            return;
        }

        if (e.Args.Contains("--restore-taskbar"))
        {
            // A running copy would hide it again, so that one switches its dock off as well.
            using (var running = new SingleInstance()) if (!running.IsFirst) SingleInstance.Send("windows-taskbar");
            Makeover.WindowsBar.Restore();
            Shutdown();
            return;
        }

        // Started by a copy with the dock on. It waits for that copy to end in any way, then makes sure the taskbar is back.
        if (e.Args is ["--guard", var id])
        {
            _ = Guard(int.Parse(id));
            return;
        }

        // The desktop test runs on its own, even while the app is already running.
        if (e.Args.Contains("--desktop-test"))
        {
            DesktopHost.Start();
            new TestWindow().Show();
            return;
        }

        // Opens every screen on throw-away data and writes a report. Nothing on the PC is changed, unless "--real"
        // is added: then it also hides the taskbar and plays a live wallpaper for a moment. The build server does that.
        if (e.Args.Contains("--self-check"))
        {
            DataFolder = Directory.CreateTempSubdirectory("tidyshelf-check-").FullName;
            DesktopHost.Start();
            var report = Path.Combine(AppContext.BaseDirectory, "self-check.txt");
            _ = SelfCheck.Run(this, report, real: e.Args.Contains("--real"));
            return;
        }

        if (e.Args is ["--exit-check", var part])
        {
            DesktopHost.Start();
            _ = ExitCheck.Run(this, part);
            return;
        }

        // "--startup" is how Windows starts it at sign-in: quietly. "--quit" is used by the uninstaller.
        var command = e.Args.Contains("--new-box") ? "new-box" : e.Args.Contains("--quit") ? "quit" : "show";
        _instance = new SingleInstance();
        if (!_instance.IsFirst)
        {
            SingleInstance.Send(command);
            Shutdown();
            return;
        }

        if (command == "quit")
        {
            Shutdown();
            return;
        }

        // Whatever goes wrong, also while starting, it is written down and the desktop icons come back.
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception error) Log(error);
            if (_host != null) _host.Shutdown();
            else
            {
                Makeover.WindowsBar.Restore();
                DesktopIcons.SetVisible(true);
            }
        };

        DesktopHost.Start();
        _host = new AppHost(new Store(DataFolder));
        _instance.Listen(received => Dispatcher.BeginInvoke(() => _host.Run(received)));

        SessionEnding += (_, _) => _host.Shutdown();
        if (command == "new-box") _host.Run(command);
        else if (!e.Args.Contains("--startup")) _host.ShowHome();
    }

    private async Task Guard(int id)
    {
        try { await System.Diagnostics.Process.GetProcessById(id).WaitForExitAsync(); }
        catch (ArgumentException) { }
        Makeover.WindowsBar.Restore();
        Shutdown();
    }

    /// <summary>Keeps the details of a crash, so it can be reported.</summary>
    private static void Log(Exception error)
    {
        try
        {
            Directory.CreateDirectory(DataFolder);
            var file = Path.Combine(DataFolder, "error.log");
            File.AppendAllText(file, $"{DateTime.Now:s}\n{error}\n\n");
            Ui.Error(L.F("Tidyshelf had a problem and must close. Details are in {0}", file));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Shutdown();
        _instance?.Dispose();
        base.OnExit(e);
        // Windows' own PDF part takes its graphics down while the program is unloading, and can crash there.
        // Everything is saved and put back by now, so the program ends without that.
        if (Previews.PreviewWindow.UsedPdf) TerminateProcess(new IntPtr(-1), (uint)e.ApplicationExitCode);
    }
}
