using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using Tidyshelf.App.Boxes;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Desktop;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Makeover;

/// <summary>Everything in the Start menu, store apps included. Read in the background, because it can take a second.</summary>
internal static class InstalledApps
{
    public const string Explorer = "Microsoft.Windows.Explorer";
    private static readonly string[] Everyday =
    [
        Explorer, "MSEdge", "Chrome", "windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel", "Microsoft.WindowsStore_8wekyb3d8bbwe!App",
        "Microsoft.Windows.Photos_8wekyb3d8bbwe!App", "Microsoft.WindowsCamera_8wekyb3d8bbwe!App", "Microsoft.WindowsNotepad_8wekyb3d8bbwe!App",
        "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", "Microsoft.Paint_8wekyb3d8bbwe!App", "Microsoft.ScreenSketch_8wekyb3d8bbwe!App",
    ];

    private static DateTime _read;
    private static bool _busy;

    public static IReadOnlyList<AppEntry> All { get; private set; } = [];

    /// <summary>False until the list was read once.</summary>
    public static bool Ready { get; private set; }

    public static event Action? Changed;

    /// <summary>Reads the list again, unless it was read just now.</summary>
    public static void Refresh()
    {
        if (_busy || DateTime.Now - _read < TimeSpan.FromMinutes(1)) return;
        _busy = true;
        var ui = Application.Current.Dispatcher;
        var thread = new Thread(() =>
        {
            var apps = Read();
            ui.BeginInvoke(() =>
            {
                var first = !Ready;
                (_busy, _read, Ready) = (false, DateTime.Now, true);
                if (apps.SequenceEqual(All) && !first) return;
                All = apps;
                Changed?.Invoke();
            });
        }) { IsBackground = true, Name = "Apps" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    private static List<AppEntry> Read()
    {
        var apps = new List<AppEntry>();
        try
        {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
            var folder = shell.NameSpace(AppEntry.Folder.TrimEnd('\\'));
            var items = folder?.Items();
            int count = items?.Count ?? 0;
            for (var i = 0; i < count; i++)
            {
                var item = items!.Item(i);
                apps.Add(new(AppEntry.Folder + (string)item.Path, (string)item.Name, Program(item)));
            }
        }
        // Whatever Windows answers, Start must still open. Then the shortcuts of the Start menu are used.
        catch (Exception) { apps.Clear(); }
        if (apps.Count == 0) apps = Shortcuts();
        return apps.Where(a => a.Name.Length > 0 && !a.Name.StartsWith("Uninstall", StringComparison.OrdinalIgnoreCase))
            .GroupBy(a => a.Id, StringComparer.OrdinalIgnoreCase).Select(g => g.First())
            .OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <summary>The program an entry starts. Without it the entry still opens, but its windows may get their own place on the dock.</summary>
    private static string? Program(dynamic item)
    {
        try { return item.ExtendedProperty("System.Link.TargetParsingPath") as string; }
        catch (Exception) { return null; }
    }

    private static List<AppEntry> Shortcuts() => new[] { Environment.SpecialFolder.StartMenu, Environment.SpecialFolder.CommonStartMenu }
        .Select(Environment.GetFolderPath).Where(Directory.Exists)
        .SelectMany(f => Directory.EnumerateFiles(f, "*.lnk", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true }))
        .Select(path => new AppEntry(path, PathText.DisplayName(path), Shell.ShortcutTarget(new ItemRef(path, ItemKind.Shortcut)))).ToList();

    public static void Open(AppEntry app) => Ui.Safe(() => Shell.Open(app.Id));

    public static Image Icon(AppEntry app, double size)
    {
        var image = new Image { Width = size, Height = size };
        // A shortcut's program has the same icon, without the arrow.
        var path = app.Id.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && File.Exists(app.Exe) ? app.Exe : app.Id;
        ShellIcons.Show(image, new ItemRef(path, ItemKind.File), false);
        return image;
    }

    /// <summary>The first time, the dock gets what was on the Windows taskbar and Start gets everyday apps.</summary>
    public static bool FillPins(Core.Model.Settings settings)
    {
        if (settings.PinsFilled || All.Count == 0) return false;
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
        var old = !Directory.Exists(folder) ? [] : Directory.EnumerateFiles(folder, "*.lnk")
            .Select(path => Shell.ShortcutTarget(new ItemRef(path, ItemKind.Shortcut))).OfType<string>().Where(t => t.Length > 0).ToList();
        var everyday = Everyday.Select(id => AppEntry.Folder + id).ToList();
        settings.DockPins = DockModel.FirstPins(All, old, everyday.Take(4)).Take(9).ToList();
        // Apps pinned in the launcher of 0.4 and earlier were shortcuts. They are found again by name.
        var earlier = settings.Pinned.Select(p => All.FirstOrDefault(a => a.Id == p || a.Name.Equals(PathText.DisplayName(p), StringComparison.CurrentCultureIgnoreCase))?.Id).OfType<string>();
        settings.Pinned = earlier.Concat(DockModel.FirstPins(All, old, everyday)).Distinct(StringComparer.OrdinalIgnoreCase).Take(18).ToList();
        return settings.PinsFilled = true;
    }
}
