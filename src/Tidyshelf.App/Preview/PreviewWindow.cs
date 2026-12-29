using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Desktop;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Previews;

/// <summary>Quick preview: a look at a file without opening it. It only reads, and never runs what is in the file.</summary>
internal sealed class PreviewWindow : GlassWindow
{
    private const int MostText = 300_000, MostPages = 40;
    private static PreviewWindow? _open;

    private readonly IReadOnlyList<ItemRef> _items;
    private readonly TextBlock _name = new() { FontSize = 16, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, IsHitTestVisible = false };
    private readonly TextBlock _facts = new() { FontSize = 12, Opacity = 0.8, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly Border _stage = new() { CornerRadius = new CornerRadius(16), ClipToBounds = true, Background = new SolidColorBrush(Color.FromArgb(0xB4, 255, 255, 255)) };
    private Action? _stop;
    private int _at, _turn;

    /// <summary>True once Windows has drawn a PDF for this program.</summary>
    public static bool UsedPdf { get; private set; }

    /// <summary>What is on show, for the self-check.</summary>
    public string Showing { get; private set; } = "";

    /// <param name="closed">Called with the item that was last shown.</param>
    public static PreviewWindow Open(IReadOnlyList<ItemRef> items, int at, Action<ItemRef>? closed = null)
    {
        _open?.Close();
        var window = _open = new PreviewWindow(items, at);
        window.Closed += (_, _) =>
        {
            if (_open == window) _open = null;
            closed?.Invoke(items[window._at]);
        };
        window.Show();
        window.Activate();
        return window;
    }

    private PreviewWindow(IReadOnlyList<ItemRef> items, int at) : base(L.T("Quick preview"), resizable: true, titleBar: false)
    {
        (_items, _at) = (items, at);
        var screen = Shell.Screens()[0];
        (Width, Height, MinWidth, MinHeight) = (Math.Min(900, screen.W * 0.8), Math.Min(660, screen.H * 0.85), 420, 320);
        ShowInTaskbar = false;

        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        if (items.Count > 1)
        {
            buttons.Children.Add(Ui.IconButton(Icons.Left, L.T("Previous"), () => Go(-1), 34, 14));
            buttons.Children.Add(new Border { Width = 8 });
            buttons.Children.Add(Ui.IconButton(Icons.Right, L.T("Next"), () => Go(1), 34, 14));
            buttons.Children.Add(new Border { Width = 12 });
        }
        buttons.Children.Add(Ui.Primary(L.T("Open"), OpenItem));
        var foot = new DockPanel { Margin = new Thickness(22, 8, 22, 14), Children = { buttons, _facts } };
        DockPanel.SetDock(buttons, Dock.Right);
        _name.Margin = new Thickness(22, 16, 140, 12);
        _stage.Margin = new Thickness(18, 0, 18, 0);
        var body = new DockPanel { Children = { _name, foot, _stage } };
        DockPanel.SetDock(_name, Dock.Top);
        DockPanel.SetDock(foot, Dock.Bottom);
        Body = body;

        PreviewKeyDown += OnKey;
        Closed += (_, _) => { _turn++; _stop?.Invoke(); };
        Loaded += (_, _) => Present();
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Space or Key.Escape: Close(); break;
            case Key.Left: Go(-1); break;
            case Key.Right: Go(1); break;
            default: return;
        }
        e.Handled = true;
    }

    private void Go(int by)
    {
        _at = (_at + by + _items.Count) % _items.Count;
        Present();
    }

    private void OpenItem()
    {
        var path = _items[_at].Path;
        Close();
        Shell.Open(path);
    }

    private async void Present()
    {
        var turn = ++_turn;
        _stop?.Invoke();
        (_stop, _stage.Child, Showing) = (null, null, "");
        var item = _items[_at];
        _name.Text = Shell.NameOf(item.Path);
        _facts.Text = "";
        // A shortcut to a document shows the document.
        var path = item.Path;
        if (item.Kind == ItemKind.Shortcut && ShellImages.FileOf(path) is { } target && Preview.KindOf(target) != PreviewKind.Other && File.Exists(target)) path = target;

        (UIElement View, string Shown)? shown = null;
        try
        {
            _facts.Text = Facts(path);
            shown = Directory.Exists(path) || !File.Exists(path) ? null : Preview.KindOf(path) switch
            {
                PreviewKind.Picture => (Picture(await Task.Run(() => ReadPicture(path))), "picture"),
                PreviewKind.Text => await Task.Run(() => ReadText(path)) is { } text ? (Text(text, path), "text") : null,
                PreviewKind.Media => (Player(path, turn), "media"),
                PreviewKind.Pdf => (await Pages(path, turn), "pdf"),
                _ => null,
            };
        }
        // Damaged files and missing codecs fail in many ways, and none of them matters here: the file's icon is shown instead.
        catch (Exception e) when (e is not OutOfMemoryException) { }
        if (turn == _turn) Set(shown ?? (await Emblem(path), "icon"), turn);
    }

    private void Set((UIElement View, string Shown) shown, int turn)
    {
        if (turn != _turn) return;
        (_stage.Child, Showing) = shown;
    }

    private static string Facts(string path)
    {
        if (Directory.Exists(path)) return L.F("Changed {0}", Directory.GetLastWriteTime(path).ToString("g"));
        var file = new FileInfo(path);
        return file.Exists ? $"{Preview.Size(file.Length, CultureInfo.CurrentCulture)}  ·  {L.F("Changed {0}", file.LastWriteTime.ToString("g"))}" : "";
    }

    private static BitmapSource ReadPicture(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0];
        // Phones save photos lying down and note which way is up.
        ushort way = 1;
        try { if (frame.Metadata is BitmapMetadata data && data.GetQuery("System.Photo.Orientation") is ushort noted) way = noted; }
        catch (Exception e) when (e is NotSupportedException or InvalidOperationException or ArgumentException or IOException) { }
        var width = frame.PixelWidth;
        stream.Position = 0;
        var picture = new BitmapImage();
        picture.BeginInit();
        (picture.CacheOption, picture.CreateOptions, picture.StreamSource) = (BitmapCacheOption.OnLoad, BitmapCreateOptions.IgnoreColorProfile, stream);
        // Enough for any screen, without filling the memory with a huge photo.
        if (width > 2600) picture.DecodePixelWidth = 2600;
        picture.Rotation = way switch { 3 => Rotation.Rotate180, 6 => Rotation.Rotate90, 8 => Rotation.Rotate270, _ => Rotation.Rotate0 };
        picture.EndInit();
        picture.Freeze();
        return picture;
    }

    private static Image Picture(BitmapSource picture)
    {
        var image = new Image { Source = picture, Stretch = Stretch.Uniform, MaxWidth = picture.PixelWidth / Shell.Scale, MaxHeight = picture.PixelHeight / Shell.Scale, Margin = new Thickness(10) };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        return image;
    }

    private static string? ReadText(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var text = Preview.ReadText(stream, MostText);
        return text != null && stream.Length > MostText ? text + "\n\n" + L.T("(This is only the start. Open the file to see the rest.)") : text;
    }

    private static TextBox Text(string text, string path)
    {
        var plain = PathText.Extension(path).ToLowerInvariant() is ".txt" or ".md" or ".srt" or ".vtt";
        var box = new TextBox
        {
            Text = text, IsReadOnly = true, TextWrapping = plain ? TextWrapping.Wrap : TextWrapping.NoWrap, FontSize = plain ? 15 : 13,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = plain ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto,
        };
        box.SetResourceReference(StyleProperty, "PlainText");
        (box.Padding, box.VerticalContentAlignment, box.VerticalAlignment) = (new Thickness(16, 12, 8, 12), VerticalAlignment.Top, VerticalAlignment.Stretch);
        if (!plain) box.FontFamily = new FontFamily("Cascadia Mono, Consolas, Courier New");
        System.Windows.Automation.AutomationProperties.SetName(box, Shell.NameOf(path));
        return box;
    }

    /// <summary>A video or a song, playing at once, with a button and a bar to move through it.</summary>
    private FrameworkElement Player(string path, int turn)
    {
        var video = new MediaElement { Source = new Uri(path), LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual, ScrubbingEnabled = true, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly };
        var (runs, moving) = (true, false);
        var time = new TextBlock { FontSize = 12, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        var bar = new Slider { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), Focusable = false, IsMoveToPointEnabled = true };
        System.Windows.Automation.AutomationProperties.SetName(bar, L.T("Position"));
        Button? toggle = null;
        void Toggle()
        {
            runs = !runs;
            if (runs) video.Play(); else video.Pause();
            toggle!.Content = Icons.Get(runs ? Icons.Pause : Icons.Play, 16);
        }
        toggle = Ui.IconButton(Icons.Pause, L.T("Play or pause"), Toggle, 40, 16);
        video.MouseLeftButtonUp += (_, _) => Toggle();
        var tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        tick.Tick += (_, _) =>
        {
            if (!video.NaturalDuration.HasTimeSpan) return;
            var whole = video.NaturalDuration.TimeSpan;
            moving = true;
            (bar.Maximum, bar.Value) = (whole.TotalSeconds, video.Position.TotalSeconds);
            moving = false;
            time.Text = $"{Short(video.Position)} / {Short(whole)}";
        };
        bar.ValueChanged += (_, e) => { if (!moving) video.Position = TimeSpan.FromSeconds(e.NewValue); };
        video.MediaEnded += (_, _) => { video.Position = TimeSpan.Zero; if (runs) Toggle(); };
        var sound = new Grid { Children = { video } };
        video.MediaOpened += (_, _) =>
        {
            if (video.HasVideo) return;
            var note = Icons.Get(Icons.Music, 110);
            (note.HorizontalAlignment, note.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
            sound.Children.Add(note);
        };
        video.MediaFailed += async (_, _) => { if (turn == _turn) { tick.Stop(); Set((await Emblem(path), "icon"), turn); } };
        _stop = () => { tick.Stop(); video.Close(); };
        var controls = new DockPanel { Margin = new Thickness(16, 6, 16, 10), Children = { toggle, time, bar } };
        DockPanel.SetDock(time, Dock.Right);
        DockPanel.SetDock(controls, Dock.Bottom);
        video.Play();
        tick.Start();
        return new DockPanel { Children = { controls, sound } };
    }

    private static string Short(TimeSpan time) => time.ToString(time.TotalHours >= 1 ? @"h\:mm\:ss" : @"m\:ss");

    /// <summary>Windows itself draws the pages. The first is there at once and the others follow.</summary>
    private async Task<UIElement> Pages(string path, int turn)
    {
        var file = await Windows.Storage.StorageFile.GetFileFromPathAsync(path);
        UsedPdf = true;
        var document = await Windows.Data.Pdf.PdfDocument.LoadFromFileAsync(file);
        var pages = new StackPanel { Margin = new Thickness(0, 10, 0, 10) };
        async Task Draw(uint number)
        {
            using var page = document.GetPage(number);
            using var memory = new Windows.Storage.Streams.InMemoryRandomAccessStream();
            await page.RenderToStreamAsync(memory, new Windows.Data.Pdf.PdfPageRenderOptions { DestinationWidth = (uint)(820 * Shell.Scale) });
            var picture = new BitmapImage();
            picture.BeginInit();
            (picture.CacheOption, picture.StreamSource) = (BitmapCacheOption.OnLoad, memory.AsStream());
            picture.EndInit();
            var image = new Image { Source = picture, MaxWidth = 820, Margin = new Thickness(10, 0, 10, 12) };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
            pages.Children.Add(image);
        }
        await Draw(0);
        _ = Rest();
        return new ScrollViewer { Content = pages, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

        async Task Rest()
        {
            try
            {
                for (uint i = 1; i < Math.Min(MostPages, document.PageCount) && turn == _turn; i++) await Draw(i);
                if (document.PageCount > MostPages) pages.Children.Add(new TextBlock { Text = L.F("These are the first {0} of {1} pages.", MostPages, document.PageCount), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 10) });
            }
            // One damaged page ends the preview there. The pages before it stay.
            catch (Exception e) when (e is not OutOfMemoryException) { }
        }
    }

    /// <summary>For everything else: the large picture File Explorer has for it, and what is in a folder.</summary>
    private static async Task<UIElement> Emblem(string path)
    {
        var image = new Image { MaxWidth = 256, MaxHeight = 256, Source = Boxes.ShellIcons.Get(DesktopScanner.Describe(path), false, !Shell.Exists(path)), Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(16), Children = { image } };
        if (path == ItemRef.RecycleBin) return stack;
        if (await Wallpapers.BuiltIn.FromExplorer(path) is { } large) image.Source = large;
        if (!Directory.Exists(path)) return stack;

        List<string> names;
        try { names = await Task.Run(() => new DirectoryInfo(path).EnumerateFileSystemInfos().Where(f => !f.Attributes.HasFlag(FileAttributes.Hidden)).Select(f => f.Name).Take(1000).ToList()); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return stack; }
        image.MaxHeight = 128;
        stack.Children.Add(new TextBlock { Text = names.Count switch { 0 => L.T("This folder is empty."), 1 => L.T("1 thing in here"), _ => L.F("{0} things in here", names.Count == 1000 ? "1000+" : names.Count) }, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 6) });
        foreach (var name in names.Take(9)) stack.Children.Add(new TextBlock { Text = name, MaxWidth = 460, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) });
        if (names.Count > 9) stack.Children.Add(new TextBlock { Text = "…", HorizontalAlignment = HorizontalAlignment.Center });
        return stack;
    }
}
