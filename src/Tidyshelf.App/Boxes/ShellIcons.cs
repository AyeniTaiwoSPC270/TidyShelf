using System.Windows.Media;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Boxes;

internal static class ShellIcons
{
    private static readonly Dictionary<(string, bool, bool), ImageSource?> Cache = [];

    public static ImageSource? Get(ItemRef item, bool arrow, bool missing)
    {
        var key = (item.Path.ToLowerInvariant(), arrow, missing);
        if (!Cache.TryGetValue(key, out var image)) Cache[key] = image = Shell.Icon(item, arrow);
        return image;
    }

    public static void Clear() => Cache.Clear();
}
