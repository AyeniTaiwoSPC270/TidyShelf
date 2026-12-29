using System.Windows;
using Tidyshelf.App.Boxes;
using Tidyshelf.App.Interop;

namespace Tidyshelf.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DesktopHost.Start();
        var window = new TestWindow();
        DesktopHost.ExplorerRestarted += (_, _) =>
        {
            var old = window;
            window = new TestWindow();
            window.Show();
            old.Close();
        };
        window.Show();
    }
}
