using Tidyshelf.Core.Model;
using Tidyshelf.Core.Storage;

namespace Tidyshelf.Core.Extras;

/// <summary>Boxes, rules and types as one file. Notes, reminders, keys and the private box are not included.</summary>
public static class LayoutTransfer
{
    private const string Profile = "%USERPROFILE%";

    public static string Export(AppState state, string userProfile)
    {
        // Work on a copy so the running layout is never rewritten.
        var source = Json.ReadState(Json.Write(state))!;
        var copy = new AppState { Layout = source.Layout, Rules = source.Rules, CustomTypes = source.CustomTypes };
        copy.Settings.Style = source.Settings.Style;
        Rewrite(copy, path => Under(path, userProfile) ? Profile + path[userProfile.Length..] : path);
        return Json.Write(copy);
    }

    public static AppState? Import(string text, string userProfile)
    {
        var state = Json.ReadState(text);
        if (state != null) Rewrite(state, path => Under(path, Profile) ? userProfile + path[Profile.Length..] : path);
        return state;
    }

    private static bool Under(string path, string folder) =>
        folder.Length > 0 && path.StartsWith(folder, StringComparison.OrdinalIgnoreCase)
        && (path.Length == folder.Length || path[folder.Length] is '\\' or '/');

    private static void Rewrite(AppState state, Func<string, string> change)
    {
        foreach (var box in state.Layout.Boxes)
        {
            box.Items = box.Items.Select(i => i with { Path = change(i.Path) }).ToList();
            if (box.PortalPath != null) box.PortalPath = change(box.PortalPath);
        }
    }
}
