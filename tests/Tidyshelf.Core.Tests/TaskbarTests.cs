using Tidyshelf.Core.Looks;

namespace Tidyshelf.Core.Tests;

public class TaskbarTests
{
    [Theory]
    [InlineData(17134, false)]
    [InlineData(19045, true)]
    [InlineData(22000, true)]
    [InlineData(22621, false)]
    [InlineData(26100, false)]
    public void Supported_only_where_the_old_call_still_shows(int build, bool supported)
    {
        Assert.Equal(supported, TaskbarSupport.IsSupported(build, out var reason));
        Assert.Equal(supported, reason.Length == 0);
    }
}
