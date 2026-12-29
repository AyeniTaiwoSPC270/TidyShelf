using Tidyshelf.Core.Model;
using Tidyshelf.Core.Rules;

namespace Tidyshelf.Core.Tests;

public class RuleEngineTests
{
    private readonly Layout _layout = Layout.CreateDefault();

    private Box Add(string title)
    {
        var box = new Box { Title = title };
        _layout.Pages[0].Boxes.Add(box);
        return box;
    }

    private static ItemRef File(string name) => new(@"C:\d\" + name, ItemKind.File);

    private static Rule For(Box box, params string[] types) => new(box.Id, types, null, false);

    private int Apply(ItemRef[] items, Rule[] rules, ApplyScope scope = ApplyScope.Unassigned,
        IReadOnlyList<ItemType>? types = null, Func<ItemRef, string?>? targetOf = null) =>
        RuleEngine.Apply(_layout, items, rules, types ?? ItemTypes.BuiltIn, scope, targetOf);

    [Fact]
    public void First_matching_rule_wins()
    {
        var a = Add("A");
        var b = Add("B");
        Apply([File("x.pdf")], [For(a, "Documents"), For(b, "Documents")]);
        Assert.Single(a.Items);
        Assert.Empty(b.Items);
    }

    [Fact]
    public void EverythingElse_takes_only_unmatched()
    {
        var rest = Add("Rest");
        var docs = Add("Docs");
        var count = Apply([File("x.pdf"), File("y.zzz")], [new Rule(rest.Id, [], null, true), For(docs, "Documents")]);
        Assert.Equal(2, count);
        Assert.Equal(@"C:\d\y.zzz", Assert.Single(rest.Items).Path);
        Assert.Equal(@"C:\d\x.pdf", Assert.Single(docs.Items).Path);
        Assert.Equal(1, docs.NewCount);
    }

    [Fact]
    public void Unassigned_scope_keeps_manual_placement()
    {
        var manual = Add("Manual");
        var docs = Add("Docs");
        _layout.Place(manual.Id, File("x.pdf"));
        Assert.Equal(0, Apply([File("x.pdf")], [For(docs, "Documents")]));
        Assert.Single(manual.Items);
    }

    [Fact]
    public void All_scope_reassigns()
    {
        var manual = Add("Manual");
        var docs = Add("Docs");
        _layout.Place(manual.Id, File("x.pdf"));
        Assert.Equal(1, Apply([File("x.pdf")], [For(docs, "Documents")], ApplyScope.All));
        Assert.Empty(manual.Items);
        Assert.Single(docs.Items);
    }

    [Fact]
    public void Custom_type_matches()
    {
        var cad = Add("CAD");
        Apply([File("part.f3z")], [For(cad, "CAD")], types: [.. ItemTypes.BuiltIn, new ItemType("CAD", [".f3z"])]);
        Assert.Single(cad.Items);
    }

    [Fact]
    public void Extension_match_ignores_case()
    {
        var docs = Add("Docs");
        Apply([File("X.PDF")], [For(docs, "Documents")]);
        Assert.Single(docs.Items);
    }

    [Fact]
    public void Shortcut_to_exe_is_an_application_and_url_is_a_web_link()
    {
        var apps = Add("Apps");
        var web = Add("Web");
        var exe = Add("Exe");
        Apply(
            [new ItemRef(@"C:\d\Game.lnk", ItemKind.Shortcut), new ItemRef(@"C:\d\site.url", ItemKind.Link)],
            [For(exe, "Executable files"), For(apps, "Applications"), For(web, "Web links")],
            targetOf: _ => @"C:\Program Files\Game\game.exe");
        Assert.Single(apps.Items);
        Assert.Single(web.Items);
        Assert.Empty(exe.Items);
    }

    [Fact]
    public void Folders_only_match_folders()
    {
        var docs = Add("Docs");
        var folders = Add("Folders");
        Apply([new ItemRef(@"C:\d\report.pdf", ItemKind.Folder)], [For(docs, "Documents"), For(folders, "Folders")]);
        Assert.Empty(docs.Items);
        Assert.Single(folders.Items);
    }

    [Fact]
    public void Name_contains_narrows_a_rule()
    {
        var box = Add("Invoices");
        Apply([File("invoice-1.pdf"), File("letter.pdf")], [new Rule(box.Id, ["Documents"], "Invoice", false)]);
        Assert.Single(box.Items);
    }
}
