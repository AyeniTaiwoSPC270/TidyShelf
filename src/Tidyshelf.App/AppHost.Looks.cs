using Tidyshelf.App.Looks;
using Tidyshelf.Core.Looks;

namespace Tidyshelf.App;

internal partial class AppHost
{
    private StartLauncher? _start;

    public void ShowStart()
    {
        if (_start != null) { _start.Activate(); return; }
        _start = new StartLauncher(Boxes.Settings, Boxes.Changed);
        _start.Closed += (_, _) => _start = null;
        _start.Show();
    }

    public void ApplyTaskbar() => Ui.Safe(() =>
    {
        if (TaskbarSupport.IsSupported(Environment.OSVersion.Version.Build, out _))
            Taskbar.Apply(Boxes.Settings.Taskbar, Boxes.Settings.TaskbarColor);
        else Taskbar.Restore();
    });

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

    private Ai.AiWindow? _ai;

    public void ShowAi() => ShowAi(null, null);

    public void ShowAi(Core.Ai.AiMode? mode, string? text) => Ui.Safe(() =>
    {
        if (_ai == null)
        {
            _ai = new Ai.AiWindow(Boxes.Settings, Boxes.Changed);
            _ai.Closed += (_, _) => _ai = null;
            _ai.Show();
        }
        _ai.Prepare(mode, text);
        _ai.Activate();
    });

    private Pet.PetWindow? _pet;

    public void ShowPet() => Ui.Safe(() =>
    {
        _pet?.Close();
        _pet = null;
        if (!Boxes.Settings.PetEnabled) return;
        _pet = new Pet.PetWindow(Boxes.Settings, action =>
        {
            switch (action)
            {
                case Core.Pet.PetAction.Search: ShowSearch(); break;
                case Core.Pet.PetAction.NewNote:
                    Boxes.State.Notes.Add(new Core.Model.StickyNote());
                    SetWidget("notes", true);
                    break;
                default: Pomodoro.Start(); SetWidget("pomodoro", true); break;
            }
        });
        _pet.Show();
    });

    public void ApplyTheme(Theme theme) => Ui.Safe(() =>
    {
        StopLiveWallpaper();
        BackUpWallpaper();
        ThemeService.Apply(Boxes.State, theme, WallpaperSetter.Render(theme), new WallpaperSetter());
        Boxes.SaveNow();
        Boxes.ShowPage();
    });

    public void UndoTheme() => Ui.Safe(() =>
    {
        if (!ThemeService.Undo(Boxes.State, new WallpaperSetter())) { Ui.Error(L.T("There is no theme to undo.")); return; }
        Boxes.SaveNow();
        Boxes.ShowPage();
    });

    public void ApplyCursors(string set) => Ui.Safe(() =>
    {
        var files = CursorRegistry.Files(set);
        if (!files.Values.All(File.Exists)) { Ui.Error(L.T("The cursor files are missing from the program folder.")); return; }
        CursorService.Apply(new CursorRegistry(), Boxes.State.CursorBackup, "Tidyshelf " + set, files);
        // Saved at once, so the way back survives a crash.
        Boxes.SaveNow();
        CursorRegistry.Reload();
    });

    public void RestoreCursors() => Ui.Safe(() =>
    {
        CursorService.Restore(new CursorRegistry(), Boxes.State.CursorBackup);
        CursorRegistry.Reload();
        Boxes.SaveNow();
    });
}
