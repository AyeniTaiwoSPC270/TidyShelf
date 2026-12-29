using System.Windows;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement LayoutTab() => Ui.Stack(
        Ui.Text(L.T("Positions are remembered separately for each screen arrangement.")),
        Ui.Button(L.T("Reset box positions for this screen"), () => _host.Boxes.ResetPositions()),
        Ui.Check(L.T("Do not cover desktop icons"), Options.AvoidIcons, v => { Options.AvoidIcons = v; Apply(); }),
        Ui.Check(L.T("Line boxes up when moving them"), Options.SnapWhenMoving, v => { Options.SnapWhenMoving = v; Apply(); }),
        Ui.Check(L.T("Size boxes to whole icons"), Options.SizeToCells, v => { Options.SizeToCells = v; Apply(); }),
        Ui.Check(L.T("Holding Shift skips these"), Options.ShiftOverrides, v => { Options.ShiftOverrides = v; Apply(); }),
        Ui.Check(L.T("Hide desktop icons while running"), Options.HideDesktopIcons, v =>
        {
            Options.HideDesktopIcons = v;
            _host.Boxes.ApplyIconVisibility();
            _host.Boxes.Changed();
            _host.Boxes.ShowPage();
        }),
        Ui.Text(L.T("Unboxed items then appear in a box called Desktop. The icons come back when you quit.")));
}
