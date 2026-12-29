using System.Text.Json;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Storage;

namespace Tidyshelf.Core.Snapshots;

public enum SnapshotType { Manual, Auto }

public record Snapshot(Guid Id, string Name, DateTime Taken, SnapshotType Type);

public class SnapshotService(string folder, TimeProvider? clock = null)
{
    private const int MaxAuto = 30;
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    private sealed record Entry(Snapshot Info, string State);

    public string PathOf(Guid id, string extension = ".json") => Path.Combine(folder, id + extension);

    public Snapshot Create(AppState s, string name, SnapshotType type)
    {
        // Bookkeeping that changes by itself must not create a new automatic snapshot.
        var (checkedAt, known) = (s.RemindersCheckedAt, s.KnownDesktopItems);
        (s.RemindersCheckedAt, s.KnownDesktopItems) = (null, []);
        var state = Json.Write(s);
        (s.RemindersCheckedAt, s.KnownDesktopItems) = (checkedAt, known);
        if (type == SnapshotType.Auto)
        {
            var latest = List().FirstOrDefault(i => i.Type == SnapshotType.Auto);
            if (latest != null && Read(PathOf(latest.Id))?.State == state) return latest;
        }

        var info = new Snapshot(Guid.NewGuid(), name, _clock.GetUtcNow().UtcDateTime, type);
        Write(new Entry(info, state));

        foreach (var old in List().Where(i => i.Type == SnapshotType.Auto).Skip(MaxAuto)) Delete(old.Id);
        return info;
    }

    public IReadOnlyList<Snapshot> List() =>
        !Directory.Exists(folder)
            ? []
            : Directory.EnumerateFiles(folder, "*.json")
                .Select(path => Read(path)?.Info).OfType<Snapshot>()
                .OrderByDescending(i => i.Taken).ToList();

    public AppState Restore(Guid id) =>
        Read(PathOf(id)) is { } entry && Json.ReadState(entry.State) is { } state
            ? state
            : throw new InvalidDataException("This snapshot is damaged or missing.");

    public void Rename(Guid id, string name)
    {
        if (Read(PathOf(id)) is { } entry) Write(entry with { Info = entry.Info with { Name = name } });
    }

    public void Delete(Guid id)
    {
        File.Delete(PathOf(id));
        File.Delete(PathOf(id, ".png"));
    }

    private void Write(Entry entry) => SafeFile.Write(PathOf(entry.Info.Id), Json.Write(entry));

    private static Entry? Read(string path)
    {
        try
        {
            var entry = JsonSerializer.Deserialize<Entry>(File.ReadAllText(path), Json.Options);
            return entry is { Info: not null, State: not null } ? entry : null;
        }
        catch (Exception e) when (e is JsonException or IOException)
        {
            return null;
        }
    }
}
