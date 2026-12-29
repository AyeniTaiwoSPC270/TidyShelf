using System.Text;
using Tidyshelf.Core.Desktop;

namespace Tidyshelf.Core.Tests;

public class PreviewTests
{
    [Theory]
    [InlineData(@"C:\x\Photo.JPG", PreviewKind.Picture)]
    [InlineData(@"C:\x\notes.md", PreviewKind.Text)]
    [InlineData(@"C:\x\page.html", PreviewKind.Text)]
    [InlineData(@"C:\x\thesis.pdf", PreviewKind.Pdf)]
    [InlineData(@"C:\x\film.mp4", PreviewKind.Media)]
    [InlineData(@"C:\x\song.mp3", PreviewKind.Media)]
    [InlineData(@"C:\x\setup.exe", PreviewKind.Other)]
    [InlineData(@"C:\x\README", PreviewKind.Other)]
    public void Kind_follows_the_extension(string path, PreviewKind kind) => Assert.Equal(kind, Preview.KindOf(path));

    private static string? Read(byte[] bytes, int most = 1000) => Preview.ReadText(new MemoryStream(bytes), most);

    [Fact]
    public void Reads_the_usual_encodings()
    {
        Assert.Equal("Ọjọ́ é", Read(Encoding.UTF8.GetBytes("Ọjọ́ é")));
        Assert.Equal("Ọjọ́", Read([.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes("Ọjọ́")]));
        Assert.Equal("Ọjọ́", Read([.. Encoding.Unicode.Preamble, .. Encoding.Unicode.GetBytes("Ọjọ́")]));
        // Not valid UTF-8, so it is read as an old Windows text.
        Assert.Equal("café", Read([(byte)'c', (byte)'a', (byte)'f', 0xE9]));
        Assert.Equal("", Read([]));
    }

    [Fact]
    public void A_long_text_is_cut_between_letters() => Assert.Equal("aé", Read(Encoding.UTF8.GetBytes("aéé"), 4));

    [Fact]
    public void A_file_that_is_not_text_gives_nothing() => Assert.Null(Read([77, 90, 0, 0, 3, 0]));

    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(1023, "1023 B")]
    [InlineData(1536, "1.5 KB")]
    [InlineData(5L * 1024 * 1024, "5 MB")]
    [InlineData(3L * 1024 * 1024 * 1024 * 1024, "3072 GB")]
    public void Sizes_are_easy_to_read(long bytes, string text) => Assert.Equal(text, Preview.Size(bytes, System.Globalization.CultureInfo.InvariantCulture));
}
