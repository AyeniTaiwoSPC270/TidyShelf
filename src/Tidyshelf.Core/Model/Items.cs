namespace Tidyshelf.Core.Model;

public enum ItemKind { File, Folder, Shortcut, Link }

/// <summary>A reference to something on disk. The file itself is never moved.</summary>
public record ItemRef(string Path, ItemKind Kind)
{
    public static StringComparer PathComparer => StringComparer.OrdinalIgnoreCase;

    public bool Matches(string path) => PathComparer.Equals(Path, path);
}

public record Rect(double X, double Y, double W, double H);
