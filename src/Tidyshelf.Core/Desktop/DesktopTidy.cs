using Tidyshelf.Core.Geometry;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Rules;

namespace Tidyshelf.Core.Desktop;

public class TidyUndo
{
    public List<Guid> Boxes { get; set; } = [];
    public bool IconsWereHidden { get; set; }
}

/// <summary>
/// "Tidy my desktop": three boxes with rules that keep them filled. The real icons are hidden
/// while the boxes stand in for them. No file is moved, and all of it can be undone.
/// </summary>
public static class DesktopTidy
{
    public record Titles(string Programs, string Folders, string Files);

    public static bool CanUndo(AppState state) => state.Tidied is { } t && state.Layout.Boxes.Any(b => t.Boxes.Contains(b.Id));

    /// <returns>How many desktop items were put in a box.</returns>
    public static int Apply(AppState state, IReadOnlyList<ItemRef> desktop, IReadOnlyList<ItemType> types,
        Func<ItemRef, string?>? targetOf, Titles titles, Rect screen, string resolutionKey)
    {
        var fresh = !CanUndo(state);
        if (fresh) CreateBoxes(state, titles);
        var before = state.Layout.Boxes.ToDictionary(b => b.Id, b => b.NewCount);
        var placed = RuleEngine.Apply(state.Layout, desktop, state.Rules, types, ApplyScope.Unassigned, targetOf);
        // You asked for this, so nothing counts as newly arrived.
        foreach (var box in state.Layout.Boxes) box.NewCount = before[box.Id];

        if (fresh)
        {
            var boxes = state.Tidied!.Boxes.Select(id => state.Layout.Boxes.First(b => b.Id == id)).ToList();
            // Windows draws the Recycle Bin with the icons that are about to be hidden.
            if (state.Layout.Find(ItemRef.RecycleBin) == null) boxes[0].Items.Add(new(ItemRef.RecycleBin, ItemKind.File));
            Arrange(state, boxes, screen, resolutionKey);
        }
        state.Settings.HideDesktopIcons = true;
        return placed;
    }

    public static bool Undo(AppState state)
    {
        if (state.Tidied is not { } undo) return false;
        foreach (var page in state.Layout.Pages) page.Boxes.RemoveAll(b => undo.Boxes.Contains(b.Id));
        state.Rules.RemoveAll(r => undo.Boxes.Contains(r.BoxId));
        state.Settings.HideDesktopIcons = undo.IconsWereHidden;
        state.Tidied = null;
        return true;
    }

    private static void CreateBoxes(AppState state, Titles titles)
    {
        // Boxes from an earlier tidy may have been deleted one by one. What they replaced still counts.
        var iconsWereHidden = state.Tidied?.IconsWereHidden ?? state.Settings.HideDesktopIcons;
        if (state.Tidied is { } old) state.Rules.RemoveAll(r => old.Boxes.Contains(r.BoxId));
        Box[] boxes = [new() { Title = titles.Programs }, new() { Title = titles.Folders }, new() { Title = titles.Files }];
        state.Layout.Pages[Math.Clamp(state.Layout.CurrentPage, 0, state.Layout.Pages.Count - 1)].Boxes.AddRange(boxes);
        state.Rules.AddRange(
        [
            new(boxes[0].Id, [ItemTypes.Applications, ItemTypes.Executables, ItemTypes.WebLinks], null, false),
            new(boxes[1].Id, [ItemTypes.Folders], null, false),
            new(boxes[2].Id, [], null, true),
        ]);
        state.Tidied = new TidyUndo { Boxes = [.. boxes.Select(b => b.Id)], IconsWereHidden = iconsWereHidden };
    }

    /// <summary>Programs tall on the left; folders above files beside it.</summary>
    private static void Arrange(AppState state, List<Box> boxes, Rect screen, string key)
    {
        const double Margin = 20, Gap = 16;
        int Rows(Box box, int columns, int least, int most) => Math.Clamp((box.Items.Count + columns - 1) / columns, least, most);
        var most = Math.Max(2, (int)((screen.H - 2 * Margin - BoxMetrics.Height(0)) / BoxMetrics.CellHeight));
        var second = screen.X + Margin + BoxMetrics.Width(4) + Gap;
        var folders = Rows(boxes[1], 3, 1, 2);
        var below = screen.Y + Margin + BoxMetrics.Height(folders) + Gap;
        var room = Math.Max(1, (int)((screen.Y + screen.H - Margin - below - BoxMetrics.Height(0)) / BoxMetrics.CellHeight));
        Rect[] wanted =
        [
            new(screen.X + Margin, screen.Y + Margin, BoxMetrics.Width(4), BoxMetrics.Height(Rows(boxes[0], 4, Math.Min(3, most), most))),
            new(second, screen.Y + Margin, BoxMetrics.Width(3), BoxMetrics.Height(folders)),
            new(second, below, BoxMetrics.Width(3), BoxMetrics.Height(Rows(boxes[2], 3, 1, room))),
        ];
        var taken = state.Layout.Boxes.Except(boxes).Select(b => b.BoundsByResolution.GetValueOrDefault(key)).OfType<Rect>().ToList();
        foreach (var (box, place) in boxes.Zip(wanted))
        {
            var spot = Placement.Avoid(place, taken, screen);
            box.BoundsByResolution[key] = spot;
            taken.Add(spot);
        }
    }
}
