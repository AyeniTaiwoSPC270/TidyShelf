using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Rules;
using Tidyshelf.Core.Storage;

namespace Tidyshelf.Core.Tests;

public class ModeTests
{
    private static AppState Desk()
    {
        var state = AppState.CreateDefault();
        var box = new Box { Title = "Files", Items = [new ItemRef("a.txt", ItemKind.File)] };
        state.Layout.Pages[0].Boxes.Add(box);
        state.Rules.Add(new Rule(box.Id, [], null, true));
        state.Widgets["clock"] = new WidgetState { Enabled = true };
        state.KnownDesktopItems = ["a.txt"];
        return state;
    }

    private static Scene Now(AppState state) => Scene.Capture(state, []);

    [Fact]
    public void The_first_mode_added_keeps_the_present_desktop_as_a_mode_too()
    {
        var state = Desk();
        var school = Modes.Add(state, "School", "Everyday", ["notes"], null);

        Assert.Equal(["Everyday", "School"], state.Modes.Select(m => m.Name));
        Assert.Equal(state.Modes[0].Id, state.CurrentMode);
        Assert.Equal("School", school.Name);
        Modes.Add(state, "Work", "Everyday", null, null);
        Assert.Equal(3, state.Modes.Count);
    }

    [Fact]
    public void Each_mode_has_its_own_boxes_rules_and_widgets()
    {
        var state = Desk();
        var school = Modes.Add(state, "School", "Everyday", ["notes"], Scene.BuiltIn[1]);

        var scene = Modes.Switch(state, school.Id, Now(state));

        Assert.Equal(Scene.BuiltIn[1].Name, scene!.Name);
        Assert.Equal("Files", state.Layout.Pages[0].Boxes.Single().Title);
        Assert.Equal((false, true), (state.Widgets["clock"].Enabled, state.Widgets["notes"].Enabled));

        state.Layout.Pages[0].Boxes.Clear();
        state.Rules.Clear();
        var back = Modes.Switch(state, state.Modes[0].Id, Now(state));

        Assert.NotNull(back);
        Assert.Single(state.Layout.Pages[0].Boxes);
        Assert.Single(state.Rules);
        Assert.True(state.Widgets["clock"].Enabled);
        Assert.False(state.Widgets.TryGetValue("notes", out var notes) && notes.Enabled);

        Modes.Switch(state, school.Id, Now(state));
        Assert.Empty(state.Layout.Pages[0].Boxes);
    }

    [Fact]
    public void Hidden_icons_and_seen_items_belong_to_the_mode()
    {
        var state = Desk();
        var other = Modes.Add(state, "Work", "Everyday", null, null);
        state.Settings.HideDesktopIcons = true;
        state.KnownDesktopItems = ["a.txt", "new.txt"];

        Modes.Switch(state, other.Id, Now(state));

        Assert.False(state.Settings.HideDesktopIcons);
        // So that a file that arrived in the meantime is sorted here as well.
        Assert.Equal(["a.txt"], state.KnownDesktopItems);
        Modes.Switch(state, state.Modes[0].Id, Now(state));
        Assert.True(state.Settings.HideDesktopIcons);
    }

    [Fact]
    public void Switching_to_the_present_or_an_unknown_mode_does_nothing()
    {
        var state = Desk();
        Modes.Add(state, "School", "Everyday", null, null);
        var layout = state.Layout;
        Assert.Null(Modes.Switch(state, state.CurrentMode!.Value, Now(state)));
        Assert.Null(Modes.Switch(state, Guid.NewGuid(), Now(state)));
        Assert.Same(layout, state.Layout);
    }

    [Fact]
    public void The_mode_in_use_cannot_be_deleted_and_one_alone_is_no_mode()
    {
        var state = Desk();
        var school = Modes.Add(state, "School", "Everyday", null, null);
        Assert.False(Modes.Delete(state, state.CurrentMode!.Value));
        Assert.True(Modes.Delete(state, school.Id));
        Assert.Empty(state.Modes);
        Assert.Null(state.CurrentMode);
        Assert.Single(state.Layout.Pages[0].Boxes);
    }

    [Fact]
    public void Next_goes_round()
    {
        var state = Desk();
        Assert.Null(Modes.Next(state));
        var school = Modes.Add(state, "School", "Everyday", null, null);
        Assert.Equal(school.Id, Modes.Next(state));
        Modes.Switch(state, school.Id, Now(state));
        Assert.Equal(state.Modes[0].Id, Modes.Next(state));
    }

    [Fact]
    public void Modes_survive_saving_and_damage_is_noticed()
    {
        var state = Desk();
        var school = Modes.Add(state, "School", "Everyday", null, null);
        Modes.Switch(state, school.Id, Now(state));

        var copy = Json.ReadState(Json.Write(state))!;
        Assert.Equal(school.Id, copy.CurrentMode);
        Modes.Switch(copy, copy.Modes[0].Id, Now(copy));
        Assert.Equal("Files", copy.Layout.Pages[0].Boxes.Single().Title);

        state.Modes[0].Desk = null;
        Assert.Null(Json.ReadState(Json.Write(state)));
        state.Modes.Clear();
        Assert.Null(Json.ReadState(Json.Write(state)));
    }

    [Fact]
    public void An_old_snapshot_without_modes_does_not_delete_them()
    {
        var state = Desk();
        Modes.Add(state, "School", "Everyday", null, null);
        Modes.TakeFrom(state, Desk());
        Assert.Equal(2, state.Modes.Count);

        var saved = Desk();
        Modes.Add(saved, "Gaming", "Everyday", null, null);
        Modes.TakeFrom(state, saved);
        Assert.Equal(["Everyday", "Gaming"], state.Modes.Select(m => m.Name));
        Assert.Equal(saved.CurrentMode, state.CurrentMode);
    }
}
