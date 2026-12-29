using Tidyshelf.App.Tray;
using Forms = System.Windows.Forms;

namespace Tidyshelf.App;

internal partial class AppHost
{
    partial void AddFeatureMenu(Forms.ToolStripItemCollection items)
    {
        TrayIcon.Add(items, L.T("Settings"), ShowSettings);
    }

    partial void RunFeature(string command)
    {
        if (command == "settings") ShowSettings();
    }
}
