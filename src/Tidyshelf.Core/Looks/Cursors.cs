namespace Tidyshelf.Core.Looks;

public record RegistryValue(string Data, bool Expandable);

/// <summary>The values under HKCU\Control Panel\Cursors.</summary>
public interface ICursorRegistry
{
    RegistryValue? Get(string name);
    void Set(string name, RegistryValue? value);
}

public class CursorBackup
{
    /// <summary>Original values; a null entry means the value did not exist.</summary>
    public Dictionary<string, RegistryValue?> Values { get; set; } = [];
}

public static class CursorService
{
    public static void Apply(ICursorRegistry registry, CursorBackup backup, string schemeName, IReadOnlyDictionary<string, string> files)
    {
        var changes = files.Select(f => (f.Key, new RegistryValue(f.Value, false))).Append(("", new RegistryValue(schemeName, false))).ToList();
        // Back everything up before the first write, and never replace an older original.
        foreach (var (name, _) in changes) backup.Values.TryAdd(name, registry.Get(name));
        foreach (var (name, value) in changes) registry.Set(name, value);
    }

    public static void Restore(ICursorRegistry registry, CursorBackup backup)
    {
        foreach (var (name, value) in backup.Values) registry.Set(name, value);
        backup.Values.Clear();
    }
}
