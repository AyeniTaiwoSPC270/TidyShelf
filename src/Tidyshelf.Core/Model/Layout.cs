namespace Tidyshelf.Core.Model;

public class Box
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "New box";
    public List<ItemRef> Items { get; set; } = [];
    public bool RolledUp { get; set; }
    public bool ExcludeFromQuickHide { get; set; }
    public bool ExcludeFromQuickAccess { get; set; }
    public Guid? TabGroup { get; set; }

    /// <summary>When set, the box shows this folder live instead of its own item list.</summary>
    public string? PortalPath { get; set; }
    public int NewCount { get; set; }
    public Dictionary<string, Rect> BoundsByResolution { get; set; } = [];
}

public class Page
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Page";
    public List<Box> Boxes { get; set; } = [];
}

public class Layout
{
    public List<Page> Pages { get; set; } = [];
    public int CurrentPage { get; set; }

    public static Layout CreateDefault() => new() { Pages = [new Page { Name = "Page 1" }] };

    public IEnumerable<Box> Boxes => Pages.SelectMany(p => p.Boxes);

    public void Place(Guid boxId, ItemRef item)
    {
        var target = Boxes.First(b => b.Id == boxId);
        Remove(item);
        target.Items.Add(item);
    }

    public void Remove(ItemRef item)
    {
        foreach (var box in Boxes) box.Items.RemoveAll(i => i.Matches(item.Path));
    }

    public Box? Find(string path) => Boxes.FirstOrDefault(b => b.Items.Any(i => i.Matches(path)));

    public void NextPage() => CurrentPage = Pages.Count == 0 ? 0 : (CurrentPage + 1) % Pages.Count;

    public bool DeletePage(Guid id)
    {
        var index = Pages.FindIndex(p => p.Id == id);
        if (index < 0 || Pages.Count == 1) return false;
        Pages.RemoveAt(index);
        if (CurrentPage > index || CurrentPage >= Pages.Count) CurrentPage--;
        return true;
    }
}
