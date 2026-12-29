using System.Text.RegularExpressions;
using System.Xml.Linq;
using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Rules;
using Tidyshelf.Core.Widgets;

namespace Tidyshelf.Core.Tests;

public partial class LanguageTests
{
    private static string Root()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "Tidyshelf.slnx"))) folder = folder.Parent;
        return folder?.FullName ?? throw new DirectoryNotFoundException("repository root");
    }

    [GeneratedRegex("""L\.[TF]\("((?:[^"\\]|\\.)*)"[,)]""")]
    private static partial Regex Literal();

    [GeneratedRegex("""Exception\("([^"]+)"\)""")]
    private static partial Regex Thrown();

    /// <summary>Every text the app can show through L.T, including ones that come from Core.</summary>
    private static IEnumerable<string> UsedKeys()
    {
        var app = Path.Combine(Root(), "src", "Tidyshelf.App");
        var literals = Directory.EnumerateFiles(app, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .SelectMany(f => Literal().Matches(File.ReadAllText(f)).Select(m => Regex.Unescape(m.Groups[1].Value)));

        var weather = Enumerable.Range(0, 100).Select(WeatherData.Describe);
        var taskbar = new[] { 10000, 26100 }.Select(build => { TaskbarSupport.IsSupported(build, out var reason); return reason; });
        string[] ai =
        [
            "The service address must start with https:// (http:// only for this PC).",
            "Could not reach the service. Check your connection and the address.",
            "Could not reach the service in time.", "The service refused the API key.",
            "Set a model name in the AI settings.", "The connection to the service was lost.",
            "The image service did not return a picture.",
        ];
        var errors = Directory.EnumerateFiles(Path.Combine(Root(), "src", "Tidyshelf.Core"), "*.cs", SearchOption.AllDirectories)
            .SelectMany(f => Thrown().Matches(File.ReadAllText(f)).Select(m => m.Groups[1].Value));

        return literals.Concat(errors).Concat(weather).Concat(taskbar).Concat(ai).Concat(ItemTypes.BuiltIn.Select(t => t.Name)).Distinct();
    }

    private static HashSet<string> Keys(string file) =>
        XDocument.Load(file).Root!.Elements("data").Select(d => d.Attribute("name")!.Value).ToHashSet();

    [Fact]
    public void Every_key_exists_in_every_language_file()
    {
        var files = Directory.GetFiles(Path.Combine(Root(), "src", "Tidyshelf.App", "Resources"), "Strings*.resx");
        Assert.Contains(files, f => Path.GetFileName(f) == "Strings.resx");
        var used = UsedKeys().ToList();
        Assert.True(used.Count > 100, "the scan found too little to be trusted");
        Assert.All(files, file => Assert.Empty(used.Except(Keys(file))));
    }

    [Fact]
    public void Keys_do_not_differ_only_in_capitals() =>
        // The resource compiler ignores case and silently drops the second one.
        Assert.Empty(UsedKeys().GroupBy(k => k, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => string.Join(" / ", g)));
}
