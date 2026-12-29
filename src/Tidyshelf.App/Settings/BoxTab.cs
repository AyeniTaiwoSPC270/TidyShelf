using System.Windows;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement BoxTab() => Ui.Stack(
        Ui.Check(L.T("Enable all boxes"), Options.BoxesEnabled, v => _host.Boxes.SetEnabled(v)),
        Ui.Button(L.T("New box"), () => _host.Boxes.CreateAtDefaultPlace()),
        Ui.Button(L.T("Roll up all"), () => _host.Boxes.SetAllRolledUp(true)),
        Ui.Button(L.T("Roll out all"), () => _host.Boxes.SetAllRolledUp(false)),
        Ui.Choice(L.T("Switch tabs by"), [(L.T("Click"), TabSwitch.Click), (L.T("Pointing at them"), TabSwitch.Hover)], Options.TabSwitch,
            v => { Options.TabSwitch = v; Apply(); }),
        Ui.Text(L.T("Drop one box's title onto another to make tabs. Drag a tab out to split it off again.")));
}
