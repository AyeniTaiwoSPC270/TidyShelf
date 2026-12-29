using Tidyshelf.Core.Desktop;
using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Tests;

public class VisibilityTests
{
    [Fact]
    public void Excluded_box_stays_visible_when_quick_hidden()
    {
        Assert.True(Visibility.IsVisible(new Box { ExcludeFromQuickHide = true }, quickHidden: true));
        Assert.False(Visibility.IsVisible(new Box(), quickHidden: true));
        Assert.True(Visibility.IsVisible(new Box(), quickHidden: false));
    }
}
