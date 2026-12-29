using System.Windows;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement WidgetsTab() => Ui.Stack(
        [.. _host.Widgets.Select(w => Ui.Check(w.Name, _host.IsEnabled(w.Id), v => _host.SetWidget(w.Id, v)))]);
}
