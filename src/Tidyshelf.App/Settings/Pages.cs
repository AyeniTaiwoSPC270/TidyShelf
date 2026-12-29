namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private void AddPages()
    {
        AddPage(L.T("Boxes"), BoxTab);
        AddPage(L.T("Appearance"), AppearanceTab);
    }
}
