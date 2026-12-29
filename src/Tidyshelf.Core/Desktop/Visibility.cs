using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Desktop;

public static class Visibility
{
    public static bool IsVisible(Box box, bool quickHidden) => !quickHidden || box.ExcludeFromQuickHide;
}
