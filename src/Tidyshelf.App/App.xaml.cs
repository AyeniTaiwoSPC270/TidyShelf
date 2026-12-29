using System.Windows;
using Tidyshelf.App.Boxes;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Storage;

namespace Tidyshelf.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DesktopHost.Start();
        if (e.Args.Contains("--desktop-test"))
        {
            new TestWindow().Show();
            return;
        }
        var store = new Store(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Tidyshelf"));
        var manager = new BoxManager(store.Load().State, store);
        manager.ShowPage();
    }
}
