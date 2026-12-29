using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Desktop;

public static class DesktopScanner
{
    public static IEnumerable<ItemRef> Scan(params string[] folders)
    {
        var options = new EnumerationOptions { AttributesToSkip = FileAttributes.Hidden | FileAttributes.System, IgnoreInaccessible = true };
        foreach (var folder in folders.Where(Directory.Exists).Distinct(ItemRef.PathComparer))
            foreach (var entry in new DirectoryInfo(folder).EnumerateFileSystemInfos("*", options))
            {
                if (entry.Name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                yield return Describe(entry.FullName);
            }
    }

    public static ItemRef Describe(string path)
    {
        if (Directory.Exists(path)) return new(path, ItemKind.Folder);
        var kind = PathText.Extension(path) switch
        {
            ".lnk" => ItemKind.Shortcut,
            ".url" => ItemKind.Link,
            _ => ItemKind.File,
        };
        return new(path, kind);
    }
}
