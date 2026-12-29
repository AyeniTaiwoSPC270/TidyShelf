using Tidyshelf.Core.Search;

namespace Tidyshelf.Core.Tests;

public class SearchTests
{
    private static SearchIndex Index(params string[] paths) => new(paths, p => !p.Contains("gone"));

    [Fact]
    public void Prefix_ranks_above_substring() =>
        Assert.Equal(["Notepad", "My Notes", "Keynote"],
            Index(@"C:\a\Keynote.lnk", @"C:\a\My Notes.txt", @"C:\a\Notepad.lnk").Query("note").Select(h => h.Name.Replace(".txt", "")));

    [Fact]
    public void Ignores_case() => Assert.Single(Index(@"C:\a\REPORT.pdf").Query("rep"));

    [Fact]
    public void Empty_query_returns_nothing() => Assert.Empty(Index(@"C:\a\x.txt").Query("  "));

    [Fact]
    public void Missing_files_excluded() => Assert.Empty(Index(@"C:\a\gone.txt").Query("gone"));

    [Fact]
    public void Same_path_appears_once_and_max_is_respected()
    {
        var index = Index(@"C:\a\x1", @"c:\A\x1", @"C:\a\x2", @"C:\a\x3");
        Assert.Equal(3, index.Query("x").Count);
        Assert.Equal(2, index.Query("x", 2).Count);
    }
}
