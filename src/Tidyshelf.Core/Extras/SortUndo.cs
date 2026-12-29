using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Extras;

/// <summary>What every box held before a sort.</summary>
public class SortUndo
{
    private readonly Dictionary<Guid, (List<ItemRef> Items, int New)> _boxes;

    private SortUndo(Layout layout) => _boxes = layout.Boxes.ToDictionary(b => b.Id, b => (b.Items.ToList(), b.NewCount));

    public static SortUndo Capture(Layout layout) => new(layout);

    public void Restore(Layout layout)
    {
        foreach (var box in layout.Boxes)
            if (_boxes.TryGetValue(box.Id, out var before)) (box.Items, box.NewCount) = (before.Items.ToList(), before.New);
    }
}
