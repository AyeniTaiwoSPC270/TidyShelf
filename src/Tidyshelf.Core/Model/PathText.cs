namespace Tidyshelf.Core.Model;

/// <summary>Path parsing that reads Windows paths the same way on every platform.</summary>
public static class PathText
{
    public static string FileName(string path)
    {
        var trimmed = path.TrimEnd('\\', '/');
        return trimmed[(trimmed.LastIndexOfAny(['\\', '/']) + 1)..];
    }

    public static string Extension(string path)
    {
        var name = FileName(path);
        var dot = name.LastIndexOf('.');
        return dot < 0 ? "" : name[dot..].ToLowerInvariant();
    }

    public static string DisplayName(string path)
    {
        var name = FileName(path);
        var ext = Extension(path);
        return ext is ".lnk" or ".url" ? name[..^ext.Length] : name;
    }
}
