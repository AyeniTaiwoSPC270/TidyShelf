using Tidyshelf.Core.Desktop;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Boxes;

public partial class BoxManager
{
    /// <summary>Holds unboxed icons while the real desktop icons are hidden. Not part of any page.</summary>
    public Box? DesktopBox => null;

    public void ItemsChanged()
    {
        Missing = Reconciler.Reconcile(State.Layout, [], p => File.Exists(p) || Directory.Exists(p)).Missing.ToHashSet(ItemRef.PathComparer);
        Refresh();
    }

    private void ApplyIconVisibility() { }
}
