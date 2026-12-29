using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Tidyshelf.App.Interop;

namespace Tidyshelf.App.Widgets;

/// <summary>The song or video that is playing in any app, with its picture and buttons.</summary>
internal sealed class MusicWidget() : Widget("music", L.T("Now playing"))
{
    private const double Side = 96;
    private readonly NowPlaying _music = new();
    private DispatcherTimer? _refresh;
    private bool _busy;

    public override Size DefaultSize => new(340, 132);

    public override void Start()
    {
        var note = Icons.Get(Icons.Music, 40);
        var cover = new Border { Width = Side, Height = Side, CornerRadius = new CornerRadius(16), Child = note, Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
        cover.SetResourceReference(Border.BackgroundProperty, "HoverFill");
        var title = new TextBlock { FontSize = 16, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
        var artist = new TextBlock { FontSize = 13, Opacity = 0.85, TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.Wrap, MaxHeight = 36, Margin = new Thickness(0, 2, 0, 0) };

        var look = () => { };
        Button Tool(string icon, string name, Func<Task> run, double size) => Ui.IconButton(icon, name, async () => { await run(); await Task.Delay(250); look(); }, size, size * 0.42);
        var previous = Tool(Icons.Previous, L.T("Previous"), _music.Previous, 34);
        var toggle = Tool(Icons.Play, L.T("Play or pause"), _music.Toggle, 40);
        var next = Tool(Icons.Next, L.T("Next"), _music.Next, 34);
        toggle.Margin = new Thickness(10, 0, 10, 0);
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 9, 0, 0), Children = { previous, toggle, next } };
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { title, artist, tools } };
        View.Content = new DockPanel { Children = { cover, words } };

        bool? shownRuns = null;
        void Fill(NowPlaying.Song? song)
        {
            title.Text = song == null ? L.T("Nothing is playing") : song.Title.Length > 0 ? song.Title : song.Artist;
            artist.Text = song != null ? (song.Title.Length > 0 ? song.Artist : "") : _music.Available ? L.T("Play something in any app or browser.") : L.T("This version of Windows does not say what is playing.");
            title.ToolTip = song?.Title;
            tools.Visibility = song == null ? Visibility.Collapsed : Visibility.Visible;
            if (song?.Cover is { } picture) (cover.Background, note.Visibility) = (new ImageBrush(picture) { Stretch = Stretch.UniformToFill }, Visibility.Collapsed);
            else
            {
                cover.SetResourceReference(Border.BackgroundProperty, "HoverFill");
                note.Visibility = Visibility.Visible;
            }
            if (song == null) return;
            (previous.IsEnabled, next.IsEnabled) = (song.HasPrevious, song.HasNext);
            if (shownRuns == song.Runs) return;
            shownRuns = song.Runs;
            toggle.Content = Icons.Get(song.Runs ? Icons.Pause : Icons.Play, 17);
        }

        look = async () =>
        {
            // An answer can take longer than a second when an app is busy.
            if (_busy) return;
            _busy = true;
            var song = await _music.Read();
            _busy = false;
            Fill(song);
        };
        Fill(null);
        _refresh = Every(TimeSpan.FromSeconds(1), look);
    }

    public override void Stop() => _refresh?.Stop();
}
