using Tidyshelf.Core.Desktop;
using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Portals;

public enum DropKind { Copy, Move }

/// <summary>Browsing a live folder without ever leaving it.</summary>
public class PortalModel
{
    public PortalModel(string root)
    {
        Root = Trim(Path.GetFullPath(root));
        Current = Root;
    }

    public string Root { get; }
    public string Current { get; private set; }
    public bool Available => Directory.Exists(Root);

    public IReadOnlyList<ItemRef> Entries
    {
        get
        {
            if (!Directory.Exists(Current)) Current = Root;
            if (!Directory.Exists(Current)) return [];
            try
            {
                return DesktopScanner.Scan(Current)
                    .OrderBy(e => e.Kind == ItemKind.Folder ? 0 : 1)
                    .ThenBy(e => Path.GetFileName(e.Path), StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
            catch (UnauthorizedAccessException) { return []; }
            catch (IOException) { return []; }
        }
    }

    public bool Enter(string path)
    {
        var full = Trim(Path.GetFullPath(path));
        if (!Within(full, Root) || !Directory.Exists(full)) return false;
        Current = full;
        return true;
    }

    public void Up()
    {
        if (!Same(Current, Root) && Path.GetDirectoryName(Current) is { } parent && Within(parent, Root)) Current = parent;
    }

    public static DropKind DropKindFor(bool sameDrive, bool ctrl, bool shift) =>
        ctrl ? DropKind.Copy : shift || sameDrive ? DropKind.Move : DropKind.Copy;

    /// <summary>False when the drop would do nothing or put a folder inside itself.</summary>
    public static bool CanDrop(string source, string destinationFolder)
    {
        var from = Trim(Path.GetFullPath(source));
        var to = Trim(Path.GetFullPath(destinationFolder));
        return !Within(to, from) && !Same(Path.GetDirectoryName(from) ?? "", to);
    }

    private static string Trim(string path) => Path.TrimEndingDirectorySeparator(path);

    private static bool Same(string a, string b) => ItemRef.PathComparer.Equals(a, b);

    private static bool Within(string path, string root) =>
        Same(path, root) || path.StartsWith(Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
}
