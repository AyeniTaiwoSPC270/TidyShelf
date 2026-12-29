namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private void AddPages()
    {
        AddPage(L.T("Boxes"), BoxTab);
        AddPage(L.T("Appearance"), AppearanceTab);
        AddPage(L.T("Organization"), OrganizationTab);
        AddPage(L.T("Quick actions"), QuickActionsTab);
        AddPage(L.T("Layout"), LayoutTab);
        AddPage(L.T("Widgets"), WidgetsTab);
        AddPage(L.T("Wallpapers"), WallpaperTab);
        AddPage(L.T("Themes and icons"), LooksTab);
        AddPage(L.T("Taskbar and Start"), TaskbarTab);
        AddPage(L.T("AI"), AiTab);
        AddPage(L.T("Pet"), PetTab);
        AddPage(L.T("Extras"), ExtrasTab);
        AddPage(L.T("Snapshots"), SnapshotTab);
    }
}
