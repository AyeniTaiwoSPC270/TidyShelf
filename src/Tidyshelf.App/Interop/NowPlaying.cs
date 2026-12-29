using System.Windows.Media.Imaging;
using Windows.Media.Control;

namespace Tidyshelf.App.Interop;

/// <summary>What Windows itself reports as playing, in any app or browser. Nothing is sent anywhere.</summary>
internal sealed class NowPlaying
{
    public sealed record Song(string Title, string Artist, bool Runs, bool HasPrevious, bool HasNext, BitmapSource? Cover);

    // One for all widgets. Asking for it can take long, so that happens once.
    private static readonly Lazy<Task<GlobalSystemMediaTransportControlsSessionManager?>> Manager = new(() => Task.Run(Request));
    private GlobalSystemMediaTransportControlsSession? _session;
    private (string App, string Title, string Artist) _known;
    private BitmapSource? _cover;
    private int _tries;

    /// <summary>False where Windows does not offer this.</summary>
    public bool Available { get; private set; } = true;

    private static async Task<GlobalSystemMediaTransportControlsSessionManager?> Request()
    {
        try { return await GlobalSystemMediaTransportControlsSessionManager.RequestAsync(); }
        // Missing on some editions, and it says so in more than one way.
        catch (Exception e) when (e is not OutOfMemoryException) { return null; }
    }

    /// <returns>Null when nothing is playing or paused.</returns>
    public async Task<Song?> Read()
    {
        if (!Available) return null;
        if (await Manager.Value is { } manager) return await Task.Run(() => Read(manager));
        Available = false;
        return null;
    }

    /// <summary>Away from the interface thread, because every question goes to another program that may be slow to answer.</summary>
    private async Task<Song?> Read(GlobalSystemMediaTransportControlsSessionManager manager)
    {
        try
        {
            // The one Windows would control with the media keys, unless only another one is really playing.
            var all = manager.GetSessions();
            _session = manager.GetCurrentSession();
            if (_session == null || !Runs(_session)) _session = all.FirstOrDefault(Runs) ?? _session;
            if (_session == null) return null;
            var about = await _session.TryGetMediaPropertiesAsync();
            if (about == null || (about.Title.Length == 0 && about.Artist.Length == 0)) return null;

            var now = (_session.SourceAppUserModelId, about.Title, about.Artist);
            if (now != _known) (_known, _cover, _tries) = (now, null, 0);
            // Many apps send the cover a moment after the title.
            if (_cover == null && _tries++ < 6 && about.Thumbnail != null) _cover = await Picture(about.Thumbnail);
            var can = _session.GetPlaybackInfo().Controls;
            return new(about.Title, about.Artist, Runs(_session), can.IsPreviousEnabled, can.IsNextEnabled, _cover);
        }
        // The app was closed between two questions. The next look will be right again.
        catch (Exception e) when (e is not OutOfMemoryException) { return null; }
    }

    private static bool Runs(GlobalSystemMediaTransportControlsSession session) =>
        session.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;

    private static async Task<BitmapSource?> Picture(Windows.Storage.Streams.IRandomAccessStreamReference from)
    {
        try
        {
            using var stream = await from.OpenReadAsync();
            using var copy = new MemoryStream();
            await stream.AsStreamForRead().CopyToAsync(copy);
            copy.Position = 0;
            var picture = new BitmapImage();
            picture.BeginInit();
            (picture.CacheOption, picture.DecodePixelHeight, picture.StreamSource) = (BitmapCacheOption.OnLoad, 240, copy);
            picture.EndInit();
            picture.Freeze();
            return picture;
        }
        catch (Exception e) when (e is not OutOfMemoryException) { return null; }
    }

    public Task Toggle() => Ask(s => s.TryTogglePlayPauseAsync());
    public Task Next() => Ask(s => s.TrySkipNextAsync());
    public Task Previous() => Ask(s => s.TrySkipPreviousAsync());

    private async Task Ask(Func<GlobalSystemMediaTransportControlsSession, Windows.Foundation.IAsyncOperation<bool>> what)
    {
        if (_session == null) return;
        var session = _session;
        try { await Task.Run(async () => await what(session)); }
        catch (Exception e) when (e is not OutOfMemoryException) { }
    }
}
