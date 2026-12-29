using Tidyshelf.App.SettingsUi;
using Tidyshelf.App.Tray;
using Forms = System.Windows.Forms;

namespace Tidyshelf.App;

internal partial class AppHost
{
    private SettingsWindow? _settings;

    public void ShowSettings() => ShowSettings(Icons.Box);

    /// <param name="section">The icon of the section to open.</param>
    public void ShowSettings(string section, int part = 0)
    {
        if (_settings == null)
        {
            _settings = new SettingsWindow(this);
            _settings.Closed += (_, _) => _settings = null;
            _settings.Show();
        }
        if (_settings.WindowState == System.Windows.WindowState.Minimized) _settings.WindowState = System.Windows.WindowState.Normal;
        _settings.Show(section, part);
        _settings.Activate();
    }
}
