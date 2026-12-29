using Tidyshelf.App.Looks;
using Tidyshelf.Core.Looks;

namespace Tidyshelf.App;

internal partial class AppHost
{
    private Vaults.VaultWindow? _private;

    public void ShowPrivateBox() => Ui.Safe(() =>
    {
        if (_private == null)
        {
            _private = new Vaults.VaultWindow();
            _private.Closed += (_, _) => _private = null;
            _private.Show();
        }
        _private.Activate();
    });

    public void ApplyCursors(string set) => Ui.Safe(() =>
    {
        var files = CursorRegistry.Files(set);
        if (!files.Values.All(File.Exists)) { Ui.Error(L.T("The cursor files are missing from the program folder.")); return; }
        CursorService.Apply(new CursorRegistry(), Boxes.State.CursorBackup, "Tidyshelf " + set, files);
        Boxes.State.CursorSet = set;
        // Saved at once, so the way back survives a crash.
        Boxes.SaveNow();
        CursorRegistry.Reload();
    });

    public void RestoreCursors() => Ui.Safe(() =>
    {
        CursorService.Restore(new CursorRegistry(), Boxes.State.CursorBackup);
        Boxes.State.CursorSet = "";
        CursorRegistry.Reload();
        Boxes.SaveNow();
    });
}
