namespace Tidyshelf.Core.Storage;

public static class SafeFile
{
    /// <summary>Writes to a temporary file, then swaps it in, optionally keeping the previous file.</summary>
    public static void Write(string path, string text, string? backup = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write))
        using (var writer = new StreamWriter(stream))
        {
            writer.Write(text);
            writer.Flush();
            stream.Flush(true);
        }
        if (File.Exists(path)) File.Replace(temp, path, backup);
        else File.Move(temp, path);
    }
}
