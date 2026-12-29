using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Search;

public record SearchHit(string Name, string Path);

public class SearchIndex
{
    private readonly List<SearchHit> _entries;
    private readonly Func<string, bool> _exists;

    public SearchIndex(IEnumerable<string> paths, Func<string, bool>? exists = null)
    {
        _entries = paths.Distinct(ItemRef.PathComparer).Select(p => new SearchHit(PathText.DisplayName(p), p)).ToList();
        _exists = exists ?? (p => File.Exists(p) || Directory.Exists(p));
    }

    public IReadOnlyList<SearchHit> Query(string text, int max = 20)
    {
        text = text.Trim();
        if (text.Length == 0) return [];
        return _entries
            .Select(hit => (hit, rank: Rank(hit.Name, text)))
            .Where(x => x.rank >= 0)
            .OrderBy(x => x.rank).ThenBy(x => x.hit.Name.Length).ThenBy(x => x.hit.Name, StringComparer.OrdinalIgnoreCase)
            .Select(x => x.hit)
            .Where(h => _exists(h.Path))
            .Take(max).ToList();
    }

    /// <summary>0: name starts with the text, 1: a word does, 2: it appears anywhere, -1: no match.</summary>
    private static int Rank(string name, string text)
    {
        var at = name.IndexOf(text, StringComparison.OrdinalIgnoreCase);
        if (at < 0) return -1;
        if (at == 0) return 0;
        for (; at >= 0; at = name.IndexOf(text, at + 1, StringComparison.OrdinalIgnoreCase))
            if (!char.IsLetterOrDigit(name[at - 1])) return 1;
        return 2;
    }
}
