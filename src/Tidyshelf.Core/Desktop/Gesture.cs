namespace Tidyshelf.Core.Desktop;

/// <summary>A keyboard shortcut as Windows registers it: modifier flags and a virtual key.</summary>
public record Gesture(int Modifiers, int Key)
{
    public static bool TryParse(string text, out Gesture gesture)
    {
        gesture = new(0, 0);
        int modifiers = 0, key = 0;
        foreach (var part in text.Split('+', StringSplitOptions.TrimEntries))
        {
            var modifier = part.ToLowerInvariant() switch { "alt" => 1, "ctrl" => 2, "shift" => 4, "win" => 8, _ => 0 };
            if (modifier != 0) { modifiers |= modifier; continue; }
            var code = KeyCode(part.ToUpperInvariant());
            if (code == 0 || key != 0) return false;
            key = code;
        }
        if (modifiers == 0 || key == 0) return false;
        gesture = new(modifiers, key);
        return true;
    }

    private static int KeyCode(string part)
    {
        if (part.Length == 1 && (char.IsAsciiLetterUpper(part[0]) || char.IsAsciiDigit(part[0]))) return part[0];
        if (part.Length is 2 or 3 && part[0] == 'F' && int.TryParse(part[1..], out var f) && f is >= 1 and <= 24) return 0x6F + f;
        return part switch
        {
            "`" => 0xC0, "SPACE" => 0x20, "LEFT" => 0x25, "UP" => 0x26, "RIGHT" => 0x27, "DOWN" => 0x28, _ => 0,
        };
    }
}
