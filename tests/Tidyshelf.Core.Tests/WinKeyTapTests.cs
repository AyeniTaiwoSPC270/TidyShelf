using Tidyshelf.Core.Desktop;

namespace Tidyshelf.Core.Tests;

public class WinKeyTapTests
{
    private const int Win = 0x5B, RightWin = 0x5C, E = 0x45, L = 0x4C;
    private readonly WinKeyTap _keys = new();

    [Theory]
    [InlineData(Win)]
    [InlineData(RightWin)]
    public void Pressing_the_windows_key_alone_is_a_tap(int key)
    {
        _keys.Down(key);
        Assert.True(_keys.Up(key));
    }

    [Fact]
    public void Holding_it_down_repeats_the_key_and_is_still_one_tap()
    {
        _keys.Down(Win);
        _keys.Down(Win);
        Assert.True(_keys.Up(Win));
        Assert.False(_keys.Up(Win));
    }

    [Fact]
    public void Used_with_another_key_it_is_left_to_windows()
    {
        _keys.Down(Win);
        _keys.Down(E);
        Assert.False(_keys.Up(E));
        Assert.False(_keys.Up(Win));
    }

    [Fact]
    public void A_key_already_held_makes_it_a_shortcut_too()
    {
        _keys.Down(E);
        _keys.Down(Win);
        Assert.False(_keys.Up(Win));
    }

    [Fact]
    public void Clicking_while_it_is_held_is_not_a_tap()
    {
        _keys.Down(Win);
        _keys.Interrupt();
        Assert.False(_keys.Up(Win));
    }

    [Fact]
    public void It_still_works_after_locking_the_pc_which_hides_the_key_releases()
    {
        _keys.Down(Win);
        _keys.Down(L);
        _keys.Reset();
        _keys.Down(Win);
        Assert.True(_keys.Up(Win));
    }
}
