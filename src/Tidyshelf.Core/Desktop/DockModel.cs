using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Desktop;

/// <summary>An app in the Start menu.</summary>
/// <param name="Id">What to open: "shell:AppsFolder\…", a shortcut or a program.</param>
/// <param name="Exe">The program behind it. Store apps have none of their own.</param>
public record AppEntry(string Id, string Name, string? Exe)
{
    public const string Folder = "shell:AppsFolder\\";
}

/// <param name="AppId">The id Windows gave the window, when it has one.</param>
public record OpenWindow(long Handle, string Title, string Exe, string? AppId);

public record DockItem(AppEntry App, bool Pinned, IReadOnlyList<OpenWindow> Windows);

public enum DockAct { Open, Show, Minimise }

/// <summary>Decides what the dock and the Start menu show, without touching Windows.</summary>
public static class DockModel
{
    private const StringComparison Same = StringComparison.OrdinalIgnoreCase;

    /// <summary>Pinned apps in their order, then the other open apps in the order they were found.</summary>
    public static List<DockItem> Build(IEnumerable<string> pins, IReadOnlyList<AppEntry> apps, IReadOnlyList<OpenWindow> windows)
    {
        var open = new List<(AppEntry App, List<OpenWindow> Windows)>();
        foreach (var window in windows)
        {
            var app = Owner(window, apps);
            var at = open.FindIndex(o => o.App.Id.Equals(app.Id, Same));
            if (at < 0) { open.Add((app, [])); at = open.Count - 1; }
            open[at].Windows.Add(window);
        }

        var dock = new List<DockItem>();
        foreach (var pin in pins)
            if (apps.FirstOrDefault(a => a.Id.Equals(pin, Same)) is { } app)
                dock.Add(new(app, true, open.Find(o => o.App.Id.Equals(pin, Same)).Windows ?? []));
        dock.AddRange(open.Where(o => !dock.Any(d => d.App.Id.Equals(o.App.Id, Same))).Select(o => new DockItem(o.App, false, o.Windows)));
        return dock;
    }

    /// <summary>The app a window belongs to: by the id Windows gave it, or else by its program.</summary>
    private static AppEntry Owner(OpenWindow window, IReadOnlyList<AppEntry> apps)
    {
        if (window.AppId != null && apps.FirstOrDefault(a => a.Id.Equals(AppEntry.Folder + window.AppId, Same)) is { } byId) return byId;
        if (apps.FirstOrDefault(a => a.Exe != null && a.Exe.Equals(window.Exe, Same)) is { } byProgram) return byProgram;
        // Store apps all run in one shared program, so only their id tells them apart.
        if (PathText.FileName(window.Exe).Equals("ApplicationFrameHost.exe", Same))
            return new(window.AppId != null ? AppEntry.Folder + window.AppId : window.Exe + "|" + window.Title, window.Title, null);
        var name = PathText.FileName(window.Exe);
        return new(window.Exe, name.EndsWith(".exe", Same) ? name[..^4] : name, window.Exe);
    }

    /// <summary>One window is shown, or minimised when it is in front. With more, each click goes to the next.</summary>
    public static (DockAct Act, long Window) Click(IReadOnlyList<long> windows, long front)
    {
        if (windows.Count == 0) return (DockAct.Open, 0);
        var at = windows.ToList().IndexOf(front);
        if (at < 0) return (DockAct.Show, windows[0]);
        return windows.Count == 1 ? (DockAct.Minimise, front) : (DockAct.Show, windows[(at + 1) % windows.Count]);
    }

    public static void Move(List<string> pins, string id, int by)
    {
        var at = pins.FindIndex(p => p.Equals(id, Same));
        if (at < 0) return;
        var pin = pins[at];
        pins.RemoveAt(at);
        pins.Insert(Math.Clamp(at + by, 0, pins.Count), pin);
    }

    /// <summary>Names that start with the text, then names with a word that does, then the rest.</summary>
    public static List<AppEntry> Search(IEnumerable<AppEntry> apps, string text)
    {
        text = text.Trim();
        if (text.Length == 0) return [];
        int Rank(string name)
        {
            var at = name.IndexOf(text, StringComparison.CurrentCultureIgnoreCase);
            return at < 0 ? -1 : at == 0 ? 0 : char.IsLetterOrDigit(name[at - 1]) ? 2 : 1;
        }
        return apps.Select(a => (App: a, Rank: Rank(a.Name))).Where(x => x.Rank >= 0)
            .OrderBy(x => x.Rank).ThenBy(x => x.App.Name.Length).ThenBy(x => x.App.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(x => x.App).ToList();
    }

    /// <summary>What to pin the first time: the programs on the old taskbar, then everyday apps that are installed.</summary>
    public static List<string> FirstPins(IReadOnlyList<AppEntry> apps, IEnumerable<string> oldPrograms, IEnumerable<string> everyday) =>
        oldPrograms.Select(exe => apps.FirstOrDefault(a => a.Exe != null && a.Exe.Equals(exe, Same))?.Id)
            .Concat(everyday.Select(id => apps.FirstOrDefault(a => a.Id.Equals(id, Same))?.Id))
            .OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
}
