namespace Tidyshelf.Core.Rules;

public record ItemType(string Name, IReadOnlyList<string> Extensions);

public static class ItemTypes
{
    public const string Applications = "Applications";
    public const string Folders = "Folders";
    public const string Executables = "Executable files";
    public const string WebLinks = "Web links";

    public static IReadOnlyList<ItemType> BuiltIn { get; } =
    [
        new(Applications, [".appref-ms"]),
        new(Folders, []),
        new("Documents", [".doc", ".docx", ".pdf", ".txt", ".rtf", ".odt", ".ods", ".odp", ".xls", ".xlsx", ".ppt", ".pptx", ".csv", ".md"]),
        new("Images", [".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".svg", ".tif", ".tiff", ".heic", ".ico"]),
        new("Videos", [".mp4", ".mkv", ".avi", ".mov", ".wmv", ".webm", ".m4v", ".flv"]),
        new("Music", [".mp3", ".wav", ".flac", ".aac", ".ogg", ".m4a", ".wma"]),
        new("Compressed files", [".zip", ".rar", ".7z", ".tar", ".gz", ".bz2", ".xz", ".iso"]),
        new(Executables, [".exe", ".msi", ".bat", ".cmd", ".ps1", ".com", ".scr"]),
        new(WebLinks, [".url"]),
    ];
}
