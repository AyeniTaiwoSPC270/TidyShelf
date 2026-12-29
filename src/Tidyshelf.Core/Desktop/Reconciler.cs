using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Desktop;

public record ReconcileResult(IReadOnlyList<ItemRef> New, IReadOnlySet<string> Missing);

public static class Reconciler
{
    /// <summary>Compares boxes with what is on the desktop. Nothing is ever removed from a box.</summary>
    /// <param name="exists">Tells whether an item kept outside the desktop folders is still there.</param>
    public static ReconcileResult Reconcile(Layout layout, IReadOnlyList<ItemRef> current,
        Func<string, bool>? exists = null, bool returnShortcuts = true)
    {
        var present = current.Select(i => i.Path).ToHashSet(ItemRef.PathComparer);
        var missing = new HashSet<string>(ItemRef.PathComparer);
        var unboxed = current.Where(i => layout.Find(i.Path) == null).ToList();

        foreach (var box in layout.Boxes)
            for (var n = 0; n < box.Items.Count; n++)
            {
                var item = box.Items[n];
                if (present.Contains(item.Path) || exists?.Invoke(item.Path) == true) continue;

                var replacement = returnShortcuts && item.Kind is ItemKind.Shortcut or ItemKind.Link
                    ? unboxed.FirstOrDefault(c => c.Kind == item.Kind && ItemRef.PathComparer.Equals(PathText.FileName(c.Path), PathText.FileName(item.Path)))
                    : null;
                if (replacement != null)
                {
                    box.Items[n] = replacement;
                    unboxed.Remove(replacement);
                }
                else missing.Add(item.Path);
            }

        return new(unboxed, missing);
    }
}
