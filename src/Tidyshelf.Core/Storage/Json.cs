using System.Text.Json;
using System.Text.Json.Serialization;
using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Storage;

public static class Json
{
    public static JsonSerializerOptions Options { get; } = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Write<T>(T value) => JsonSerializer.Serialize(value, Options);

    internal static bool Complete(Layout? layout) => layout?.Pages is { Count: > 0 } pages
        && pages.All(p => p?.Boxes != null && p.Boxes.All(b => b is { Items: not null, BoundsByResolution: not null }));

    internal static bool Complete(Looks.Scene? scene) => scene is { Name: not null, Boxes: not null, Wallpapers: not null, Glass: not null, Cursors: not null };

    /// <summary>Parses a saved state, returning null when it is damaged or incomplete.</summary>
    public static AppState? ReadState(string text)
    {
        try
        {
            var state = JsonSerializer.Deserialize<AppState>(text, Options);
            var complete = state is { Settings.Style: not null, Rules: not null, CustomTypes: not null, KnownDesktopItems: not null, Widgets: not null, Notes: not null, ClockZones: not null, Events: not null, Todos: not null, Wallpapers: not null, PreviousWallpapers: not null, CursorBackup.Values: not null, Settings.Pinned: not null, Settings.DockPins: not null, Settings.Glass: not null, Scenes: not null, Modes: not null }
                           && Complete(state.Layout) && state.Scenes.All(Complete) && (state.SceneUndo == null || Complete(state.SceneUndo)) && Modes.Complete(state);
            if (!complete) return null;
            Looks.Glass.Upgrade(state!.Settings.Style!);
            return state;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
