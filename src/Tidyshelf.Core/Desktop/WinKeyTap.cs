namespace Tidyshelf.Core.Desktop;

/// <summary>Tells the Windows key pressed alone, which opens Start, from shortcuts such as Win+E.</summary>
public sealed class WinKeyTap
{
    private readonly HashSet<int> _held = [];
    private bool _alone;

    private static bool IsWin(int key) => key is 0x5B or 0x5C;

    public IReadOnlyCollection<int> Held => _held;

    public void Down(int key)
    {
        if (_held.Add(key)) _alone = IsWin(key) && _held.Count == 1;
    }

    /// <returns>True when this release ends a press of the Windows key alone.</returns>
    public bool Up(int key)
    {
        var tap = _held.Remove(key) && IsWin(key) && _alone;
        if (IsWin(key)) _alone = false;
        return tap;
    }

    /// <summary>Something else, such as a mouse click, happened while keys were held.</summary>
    public void Interrupt() => _alone = false;

    /// <summary>Forgets held keys. Needed after the lock screen, where releases are not seen.</summary>
    public void Reset()
    {
        _held.Clear();
        _alone = false;
    }
}
