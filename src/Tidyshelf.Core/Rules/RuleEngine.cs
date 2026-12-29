using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Rules;

public record Rule(Guid BoxId, IReadOnlyList<string> TypeNames, string? NameContains, bool EverythingElse);

public enum ApplyScope { Unassigned, All }

public static class RuleEngine
{
    /// <summary>Sorts items into boxes and returns how many were moved or added.</summary>
    /// <param name="targetOf">Resolves what a shortcut points at, when the platform can.</param>
    public static int Apply(Layout layout, IEnumerable<ItemRef> desktop, IReadOnlyList<Rule> rules,
        IReadOnlyList<ItemType> types, ApplyScope scope, Func<ItemRef, string?>? targetOf = null)
    {
        var boxes = layout.Boxes.ToDictionary(b => b.Id);
        var usable = rules.Where(r => boxes.ContainsKey(r.BoxId)).ToList();
        var placed = 0;
        foreach (var item in desktop.ToList())
        {
            var current = layout.Find(item.Path);
            if (current != null && scope == ApplyScope.Unassigned) continue;

            var matched = TypesOf(item, types, targetOf);
            var rule = usable.FirstOrDefault(r => !r.EverythingElse && Matches(r, item, matched))
                       ?? usable.FirstOrDefault(r => r.EverythingElse);
            if (rule == null || current?.Id == rule.BoxId) continue;

            layout.Place(rule.BoxId, item);
            boxes[rule.BoxId].NewCount++;
            placed++;
        }
        return placed;
    }

    private static bool Matches(Rule rule, ItemRef item, HashSet<string> types)
    {
        var hasName = !string.IsNullOrWhiteSpace(rule.NameContains);
        if (rule.TypeNames.Count == 0 && !hasName) return false;
        if (rule.TypeNames.Count > 0 && !rule.TypeNames.Any(types.Contains)) return false;
        return !hasName || PathText.FileName(item.Path).Contains(rule.NameContains!, StringComparison.OrdinalIgnoreCase);
    }

    private static HashSet<string> TypesOf(ItemRef item, IReadOnlyList<ItemType> types, Func<ItemRef, string?>? targetOf)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (item.Kind == ItemKind.Folder)
        {
            result.Add(ItemTypes.Folders);
            return result;
        }
        if (item.Kind == ItemKind.Link)
        {
            result.Add(ItemTypes.WebLinks);
            return result;
        }

        var extension = PathText.Extension(item.Path);
        if (item.Kind == ItemKind.Shortcut)
        {
            var target = targetOf?.Invoke(item);
            extension = string.IsNullOrEmpty(target) ? ".exe" : PathText.Extension(target);
            if (extension == ".exe")
            {
                result.Add(ItemTypes.Applications);
                return result;
            }
        }

        foreach (var type in types)
            if (type.Extensions.Any(e => string.Equals("." + e.TrimStart('.'), extension, StringComparison.OrdinalIgnoreCase)))
                result.Add(type.Name);
        return result;
    }
}
