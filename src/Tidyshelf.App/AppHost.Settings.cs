using Tidyshelf.App.SettingsUi;
using Tidyshelf.App.Tray;
using Forms = System.Windows.Forms;

namespace Tidyshelf.App;

internal partial class AppHost
{
    private SettingsWindow? _settings;

    public void ShowSettings()
    {
        if (_settings == null)
        {
            _settings = new SettingsWindow(this);
            _settings.Closed += (_, _) => _settings = null;
            _settings.Show();
        }
        _settings.Activate();
    }
}
