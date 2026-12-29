using System.Runtime.InteropServices;
using Tidyshelf.App.Looks;
using Tidyshelf.App.Wallpapers;
using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App;

/// <summary>Scenes change the whole look at once. Modes change the whole desktop.</summary>
internal partial class AppHost
{
    public event Action? ModeChanged;

    /// <summary>The look as it is now, with the wallpaper of each screen.</summary>
    private Scene Present()
    {
        var wallpapers = new Dictionary<string, string>();
        try { wallpapers = DesktopWallpaper.Current(); }
        // Then everything but the wallpaper is kept.
        catch (COMException) { }
        return Scene.Capture(Boxes.State, wallpapers);
    }

    public void ApplyScene(Scene scene) => Ui.Safe(() =>
    {
        // Saved before anything changes, so the way back survives a crash.
        Boxes.State.SceneUndo = Present();
        Boxes.SaveNow();
        Put(scene);
        Redraw();
    });

    public void UndoScene() => Ui.Safe(() =>
    {
        if (Boxes.State.SceneUndo is not { } before) { Ui.Error(L.T("There is no scene to undo.")); return; }
        Put(before);
        Boxes.State.SceneUndo = null;
        Redraw();
    });

    public void SaveScene(string name)
    {
        var scene = Present();
        scene.Name = Boxes.State.SceneName = name;
        Boxes.State.Scenes.RemoveAll(s => s.Name == name);
        Boxes.State.Scenes.Add(scene);
        Boxes.Changed();
    }

    private void Redraw()
    {
        Boxes.SaveNow();
        Boxes.ShowPage();
    }

    private void Put(Scene scene)
    {
        var state = Boxes.State;
        scene.PutOn(state);
        LiquidPane.Use(state.Settings);
        // One part that Windows refuses must not stop the others.
        Ui.Safe(() => PutWallpaper(scene));

        if (scene.Cursors == state.CursorSet) return;
        if (scene.Cursors.Length > 0) ApplyCursors(scene.Cursors);
        else RestoreCursors();
    }

    private void PutWallpaper(Scene scene)
    {
        var state = Boxes.State;
        BackUpWallpaper();

        if (scene.Live is not { } live) StopLiveWallpaper();
        else if (Playing?.Path != live.Path)
        {
            state.LiveWallpaper = live;
            StartLiveWallpaper();
            // Not kept when it cannot play, or every start would try it again.
            if (_live == null) StopLiveWallpaper();
        }
        var now = DesktopWallpaper.Current();
        var wanted = scene.Wallpaper == null ? scene.PicturesFor(now.Keys) : now.Keys.ToDictionary(m => m, _ => WallpaperSetter.Render(scene));
        foreach (var (monitor, picture) in wanted)
        {
            // An empty name is a plain colour. A picture that was deleted leaves the present one.
            if (picture == now[monitor] || (picture.Length > 0 && !File.Exists(picture))) continue;
            try { DesktopWallpaper.Set(monitor, picture); }
            // Windows also lists screens that are no longer plugged in, and refuses those.
            catch (COMException) { }
        }
    }

    /// <param name="widgets">The widgets to begin with, or null to keep the present ones.</param>
    /// <param name="scene">A look to begin with, or null to keep the present one.</param>
    public void AddMode(string name, string[]? widgets, Scene? scene)
    {
        var mode = Modes.Add(Boxes.State, name, L.T("Everyday"), widgets, scene);
        SwitchMode(mode.Id);
        RegisterHotkeys();
    }

    public void SwitchMode(Guid id) => Ui.Safe(() =>
    {
        var look = Modes.Switch(Boxes.State, id, Present());
        if (Boxes.State.CurrentMode != id) return;
        _accessRaised = false;
        if (look != null) Put(look);
        Boxes.AfterSwitch();
        ShowWidgets();
        _dock?.Refresh();
        ModeChanged?.Invoke();
    });

    public void DeleteMode(Guid id)
    {
        if (!Modes.Delete(Boxes.State, id)) return;
        Boxes.SaveNow();
        RegisterHotkeys();
        _dock?.Refresh();
    }

    private void NextMode()
    {
        if (Modes.Next(Boxes.State) is not { } id) return;
        SwitchMode(id);
        // The dock shows the name already.
        if (_dock == null) _tray.Notify(L.F("Mode: {0}", Boxes.State.Modes.First(m => m.Id == id).Name));
    }
}
