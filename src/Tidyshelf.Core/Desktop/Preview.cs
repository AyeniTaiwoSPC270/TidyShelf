using System.Text;
using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Desktop;

public enum PreviewKind { Other, Picture, Text, Pdf, Media }

/// <summary>What Quick preview shows for a file. It only reads: a web page or script is shown as text and never run.</summary>
public static class Preview
{
    private static readonly HashSet<string>
        Pictures = Set(".png .jpg .jpeg .jfif .bmp .gif .tif .tiff .ico .webp .heic"),
        Media = Set(".mp4 .m4v .mov .wmv .avi .mkv .webm .mp3 .wav .wma .m4a .aac .flac"),
        Texts = Set(".txt .md .log .csv .tsv .json .xml .yml .yaml .ini .cfg .conf .toml .html .htm .css .js .ts .jsx .tsx .py .cs .c .h .cpp .hpp .java .kt .go .rs .rb .php .sql .sh .bat .cmd .ps1 .r .m .tex .bib .srt .vtt .svg .gitignore");

    private static HashSet<string> Set(string words) => new(words.Split(' '), StringComparer.OrdinalIgnoreCase);

    public static PreviewKind KindOf(string path)
    {
        var extension = PathText.Extension(path);
        return Pictures.Contains(extension) ? PreviewKind.Picture : Media.Contains(extension) ? PreviewKind.Media
            : Texts.Contains(extension) ? PreviewKind.Text : extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase) ? PreviewKind.Pdf : PreviewKind.Other;
    }

    public static string Size(long bytes, IFormatProvider culture)
    {
        string[] units = ["B", "KB", "MB", "GB"];
        var (size, unit) = ((double)bytes, 0);
        while (size >= 1024 && unit < units.Length - 1) (size, unit) = (size / 1024, unit + 1);
        return size.ToString(size < 100 ? "0.#" : "0", culture) + " " + units[unit];
    }

    /// <summary>The start of a text file, or null when it is not text.</summary>
    public static string? ReadText(Stream file, int most)
    {
        var bytes = new byte[most];
        var length = file.ReadAtLeast(bytes, most, throwOnEndOfStream: false);
        // Only where a long file is cut can a letter be left in half.
        var whole = length < most;
        foreach (var encoding in new Encoding[] { Encoding.UTF8, Encoding.Unicode, Encoding.BigEndianUnicode })
            if (length >= encoding.Preamble.Length && bytes.AsSpan(0, encoding.Preamble.Length).SequenceEqual(encoding.Preamble))
                return Decode(encoding, bytes, encoding.Preamble.Length, length, whole);
        if (Array.IndexOf(bytes, (byte)0, 0, length) >= 0) return null;
        try { return Decode(new UTF8Encoding(false, throwOnInvalidBytes: true), bytes, 0, length, whole); }
        catch (DecoderFallbackException) { return Decode(Encoding.Latin1, bytes, 0, length, whole); }
    }

    private static string Decode(Encoding encoding, byte[] bytes, int from, int to, bool whole)
    {
        var letters = new char[encoding.GetMaxCharCount(to - from)];
        return new string(letters, 0, encoding.GetDecoder().GetChars(bytes, from, to - from, letters, 0, flush: whole));
    }
}
