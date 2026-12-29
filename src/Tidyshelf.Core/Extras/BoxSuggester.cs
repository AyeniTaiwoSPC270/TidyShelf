using Tidyshelf.Core.Model;
using Tidyshelf.Core.Rules;

namespace Tidyshelf.Core.Extras;

public record Suggestion(string Title, IReadOnlyList<ItemRef> Items);

public static class BoxSuggester
{
    /// <summary>One box per type with two or more unboxed items. Works entirely on this PC.</summary>
    public static IReadOnlyList<Suggestion> Suggest(Layout layout, IReadOnlyList<ItemRef> desktop, IReadOnlyList<ItemType> types,
        Func<ItemRef, string?>? targetOf = null)
    {
        var unboxed = desktop.Where(i => layout.Find(i.Path) == null).ToList();
        var result = new List<Suggestion>();
        foreach (var type in types)
        {
            // Try each type on its own, on a scratch layout, with the same rules that sorting uses.
            var scratch = Layout.CreateDefault();
            var box = new Box();
            scratch.Pages[0].Boxes.Add(box);
            RuleEngine.Apply(scratch, unboxed, [new Rule(box.Id, [type.Name], null, false)], types, ApplyScope.Unassigned, targetOf);
            if (box.Items.Count < 2) continue;
            result.Add(new(type.Name, box.Items));
            unboxed.RemoveAll(i => box.Items.Any(b => b.Matches(i.Path)));
        }
        return result;
    }
}
