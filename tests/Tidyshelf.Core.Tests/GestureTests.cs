using Tidyshelf.Core.Desktop;

namespace Tidyshelf.Core.Tests;

public class GestureTests
{
    [Theory]
    [InlineData("Alt+`", 1, 0xC0)]
    [InlineData("alt+t", 1, 'T')]
    [InlineData("Ctrl+Alt+Right", 3, 0x27)]
    [InlineData("Ctrl+Alt+Space", 3, 0x20)]
    [InlineData("Win+Shift+F5", 12, 0x74)]
    public void Parses_gestures(string text, int modifiers, int key)
    {
        Assert.True(Gesture.TryParse(text, out var gesture));
        Assert.Equal(new Gesture(modifiers, key), gesture);
    }

    [Theory]
    [InlineData("")]
    [InlineData("T")]
    [InlineData("Alt+")]
    [InlineData("Alt+Banana")]
    [InlineData("Alt+T+Y")]
    public void Rejects_bad_gestures(string text) => Assert.False(Gesture.TryParse(text, out _));
}
