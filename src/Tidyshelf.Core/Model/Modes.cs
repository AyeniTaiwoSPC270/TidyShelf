using System.Text.Json;
using Tidyshelf.Core.Desktop;
using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Rules;
using Tidyshelf.Core.Storage;

namespace Tidyshelf.Core.Model;

/// <summary>The part of the desktop that each mode has for itself. Notes, reminders and options are shared.</summary>
public class Desk
{
    public Layout Layout { get; set; } = new();
    public List<Rule> Rules { get; set; } = [];
    public Dictionary<string, WidgetState> Widgets { get; set; } = [];
    public Box? DesktopBox { get; set; }
    public TidyUndo? Tidied { get; set; }
    public bool HideDesktopIcons { get; set; }
    public List<string> KnownDesktopItems { get; set; } = [];
}

public class Mode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";

    /// <summary>Empty for the mode in use, because its boxes are the ones in the state itself.</summary>
    public Desk? Desk { get; set; }
    public Scene? Scene { get; set; }
}

/// <summary>School, Work, Gaming: whole desktops to switch between. No file is moved.</summary>
public static class Modes
{
    /// <summary>Adds a copy of the present desktop to change as you like.</summary>
    /// <param name="first">What the present desktop is called, if there are no modes yet.</param>
    /// <param name="widgets">The widgets it starts with, or null for the present ones.</param>
    public static Mode Add(AppState state, string name, string first, IReadOnlyCollection<string>? widgets, Scene? scene)
    {
        if (state.Modes.Count == 0)
        {
            state.Modes.Add(new Mode { Name = first });
            state.CurrentMode = state.Modes[0].Id;
        }
        var desk = JsonSerializer.Deserialize<Desk>(Json.Write(Present(state)), Json.Options)!;
        if (widgets != null)
        {
            foreach (var id in widgets) desk.Widgets.TryAdd(id, new WidgetState());
            foreach (var (id, widget) in desk.Widgets) widget.Enabled = widgets.Contains(id);
        }
        var mode = new Mode { Name = name, Desk = desk, Scene = scene };
        state.Modes.Add(mode);
        return mode;
    }

    /// <summary>Puts the present desktop away and brings out another.</summary>
    /// <param name="look">The look now, which the present mode keeps.</param>
    /// <returns>The look to change to, or null when nothing was switched or the mode has none.</returns>
    public static Scene? Switch(AppState state, Guid id, Scene look)
    {
        if (id == state.CurrentMode || state.Modes.Find(m => m.Id == id) is not { Desk: { } desk } next) return null;
        if (state.Modes.Find(m => m.Id == state.CurrentMode) is { } now) (now.Desk, now.Scene) = (Present(state), look);

        (state.Layout, state.Rules, state.Widgets, state.DesktopBox, state.Tidied) = (desk.Layout, desk.Rules, desk.Widgets, desk.DesktopBox, desk.Tidied);
        (state.Settings.HideDesktopIcons, state.KnownDesktopItems) = (desk.HideDesktopIcons, desk.KnownDesktopItems);
        (next.Desk, state.CurrentMode) = (null, id);
        return next.Scene;
    }

    public static bool Delete(AppState state, Guid id)
    {
        if (id == state.CurrentMode || state.Modes.RemoveAll(m => m.Id == id) == 0) return false;
        // One mode alone is just the desktop.
        if (state.Modes.Count == 1)
        {
            state.Modes.Clear();
            state.CurrentMode = null;
        }
        return true;
    }

    public static Guid? Next(AppState state) => state.Modes.Count < 2 ? null
        : state.Modes[(state.Modes.FindIndex(m => m.Id == state.CurrentMode) + 1) % state.Modes.Count].Id;

    /// <summary>For a restored snapshot. One from before there were modes says nothing about them, so they stay.</summary>
    public static void TakeFrom(AppState state, AppState saved)
    {
        if (saved.Modes.Count > 0) (state.Modes, state.CurrentMode) = (saved.Modes, saved.CurrentMode);
    }

    /// <summary>Whether what was read from a file can be used.</summary>
    public static bool Complete(AppState state) => state.Modes.Count == 0 ? state.CurrentMode == null
        : state.Modes.All(m => m != null && (m.Id == state.CurrentMode || (m.Desk is { Rules: not null, Widgets: not null, KnownDesktopItems: not null } d && Json.Complete(d.Layout)))
                               && (m.Scene == null || Json.Complete(m.Scene)))
          && state.Modes.Any(m => m.Id == state.CurrentMode);

    private static Desk Present(AppState state) => new()
    {
        Layout = state.Layout, Rules = state.Rules, Widgets = state.Widgets, DesktopBox = state.DesktopBox, Tidied = state.Tidied,
        HideDesktopIcons = state.Settings.HideDesktopIcons, KnownDesktopItems = state.KnownDesktopItems,
    };
}
