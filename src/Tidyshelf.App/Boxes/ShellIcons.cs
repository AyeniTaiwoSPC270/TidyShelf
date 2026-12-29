using System.Collections.Concurrent;
using System.Windows.Controls;
using System.Windows.Media;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Boxes;

internal static class ShellIcons
{
    private static readonly Dictionary<(string, bool), ImageSource?> Small = [];
    private static readonly ConcurrentDictionary<(string Path, DateTime Written), ImageSource?> Large = [];
    private static readonly BlockingCollection<Action> Work = [];
    private static bool _started;

    public static ImageSource? Get(ItemRef item, bool arrow, bool missing)
    {
        var key = (item.Path.ToLowerInvariant(), missing);
        if (!Small.TryGetValue(key, out var image)) Small[key] = image = Shell.Icon(item, arrow) ?? (item.Path == ItemRef.RecycleBin ? Bin() : null);
        return image;
    }

    /// <summary>Shows the ordinary icon at once and swaps in the large one or a preview when it is ready.</summary>
    public static void Show(Image target, ItemRef item, bool missing)
    {
        RenderOptions.SetBitmapScalingMode(target, BitmapScalingMode.HighQuality);
        if (missing) { target.Source = Get(item, false, true); return; }
        // Apps and the Recycle Bin have an address, not a file name, and Windows refuses to look up its date.
        var key = (item.Path.ToLowerInvariant(), item.Path != ItemRef.RecycleBin && Shell.Exists(item.Path) ? File.GetLastWriteTimeUtc(item.Path) : default);
        if (Large.TryGetValue(key, out var ready) && ready != null) { target.Source = ready; return; }
        // An entry of the apps folder is not a file, so it only has the large picture.
        if (!item.Path.StartsWith(Core.Desktop.AppEntry.Folder, StringComparison.OrdinalIgnoreCase)) target.Source = Get(item, false, false);
        if (Large.ContainsKey(key)) return;

        if (!_started)
        {
            // Previews can take a while, so they are made away from the interface thread.
            var thread = new Thread(() => { foreach (var job in Work.GetConsumingEnumerable()) job(); }) { IsBackground = true, Name = "Icons" };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            _started = true;
        }
        var pixels = (int)Math.Ceiling(48 * Shell.Scale);
        Work.Add(() =>
        {
            ImageSource? image = null;
            try { image = ShellImages.Get(item.Path, pixels); }
            catch (Exception e) when (e is System.Runtime.InteropServices.COMException or InvalidCastException or IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException) { }
            Large[key] = image;
            if (image != null) target.Dispatcher.BeginInvoke(() => target.Source = image);
        });
    }

    private static DrawingImage Bin()
    {
        var pen = new Pen(Brushes.White, 1.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        var image = new DrawingImage(new GeometryDrawing(null, pen, Geometry.Parse(Icons.Trash)));
        image.Freeze();
        return image;
    }

    public static void Clear() => Small.Clear();
}
