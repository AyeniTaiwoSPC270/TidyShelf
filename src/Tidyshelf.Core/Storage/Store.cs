using Tidyshelf.Core.Model;

namespace Tidyshelf.Core.Storage;

public enum LoadSource { Main, Backup, Fresh }

public record LoadResult(AppState State, LoadSource Source);

public class Store(string folder)
{
    public string Folder => folder;

    private string Main => Path.Combine(folder, "state.json");
    private string Backup => Path.Combine(folder, "state.backup.json");

    public LoadResult Load()
    {
        if (TryLoad(Main) is { } main) return new(main, LoadSource.Main);
        if (TryLoad(Backup) is { } backup) return new(backup, LoadSource.Backup);
        return new(AppState.CreateDefault(), LoadSource.Fresh);
    }

    public void Save(AppState s)
    {
        // A damaged main file must never replace the good backup.
        var mainIsGood = File.Exists(Main) && Json.ReadState(File.ReadAllText(Main)) != null;
        if (File.Exists(Main) && !mainIsGood) Preserve(Main);
        SafeFile.Write(Main, Json.Write(s), mainIsGood ? Backup : null);
    }

    private AppState? TryLoad(string path)
    {
        if (!File.Exists(path)) return null;
        var state = Json.ReadState(File.ReadAllText(path));
        if (state == null) Preserve(path);
        return state;
    }

    /// <summary>Copies a damaged file aside without overwriting an earlier damaged copy.</summary>
    private static void Preserve(string path)
    {
        var stem = path[..^".json".Length] + ".corrupt";
        var target = stem + ".json";
        for (var n = 2; File.Exists(target); n++)
        {
            if (File.ReadAllText(target) == File.ReadAllText(path)) return;
            target = $"{stem}.{n}.json";
        }
        File.Copy(path, target);
    }
}
