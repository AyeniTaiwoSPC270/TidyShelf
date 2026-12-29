using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Model;

public class WidgetState
{
    public bool Enabled { get; set; }
    public Dictionary<string, Rect> BoundsByResolution { get; set; } = [];
}

public class StickyNote
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Text { get; set; } = "";
    public string Color { get; set; } = "#FFF2A8";
}
