using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Boxes;

public partial class BoxManager
{
    /// <summary>Takes over a restored layout, rules and options.</summary>
    public void Replace(AppState saved)
    {
        Modes.TakeFrom(State, saved);
        State.Layout = saved.Layout;
        State.Rules = saved.Rules;
        State.CustomTypes = saved.CustomTypes;
        // Startup registration lives in Windows, not in the snapshot.
        saved.Settings.StartWithWindows = State.Settings.StartWithWindows;
        State.Settings = saved.Settings;
        State.DesktopBox = saved.DesktopBox;
        State.Tidied = saved.Tidied;
        State.Widgets = saved.Widgets;
        State.Notes = saved.Notes;
        State.ClockZones = saved.ClockZones;
        State.WeatherCity = saved.WeatherCity;
        State.Wallpapers = saved.Wallpapers;
        State.Events = saved.Events;
        State.Todos = saved.Todos;
        OnReplaced(saved);
        SaveNow();
        ApplyIconVisibility();
        ItemsChanged();
        ShowPage();
    }

    partial void OnReplaced(AppState saved);
}
