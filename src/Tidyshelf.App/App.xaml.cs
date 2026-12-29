using System.Windows;
using Tidyshelf.App.Boxes;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Storage;

namespace Tidyshelf.App;

public partial class App : Application
{
    private AppHost? _host;
    private SingleInstance? _instance;

    public static string DataFolder { get; } = Core.Extras.DataLocation.Choose(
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
            Looks.Taskbar.Restore();
            Shutdown();
            return;
        }

        // The desktop test runs on its own, even while the app is already running.
        if (e.Args.Contains("--desktop-test"))
        {
            DesktopHost.Start();
            new TestWindow().Show();
            return;
        }

        var command = e.Args.Contains("--new-box") ? "new-box" : "show";
        _instance = new SingleInstance();
        if (!_instance.IsFirst)
        {
            SingleInstance.Send(command);
            Shutdown();
            return;
        }

        DesktopHost.Start();
        _host = new AppHost(new Store(DataFolder));
        _instance.Listen(received => Dispatcher.BeginInvoke(() => _host.Run(received)));

        // Whatever goes wrong, the desktop icons come back.
        DispatcherUnhandledException += (_, _) => _host.Shutdown();
        SessionEnding += (_, _) => _host.Shutdown();
        if (command == "new-box") _host.Run(command);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Shutdown();
        _instance?.Dispose();
        base.OnExit(e);
    }
}
