using Tidyshelf.Core.Looks;

namespace Tidyshelf.Core.Tests;

public class CursorTests
{
    private sealed class FakeRegistry : ICursorRegistry
    {
        public Dictionary<string, RegistryValue> Values = new()
        {
            ["Arrow"] = new(@"%SystemRoot%\cursors\aero_arrow.cur", true),
            [""] = new("Windows Default", false),
        };
        public RegistryValue? Get(string name) => Values.GetValueOrDefault(name);
        public void Set(string name, RegistryValue? value)
        {
            if (value == null) Values.Remove(name);
            else Values[name] = value;
        }
    }

    private static readonly Dictionary<string, string> Set = new() { ["Arrow"] = @"C:\t\a.cur", ["Hand"] = @"C:\t\h.cur" };

    [Fact]
    public void Apply_backs_up_and_restore_puts_back_values_kinds_and_absences()
    {
        var registry = new FakeRegistry();
        var before = new Dictionary<string, RegistryValue>(registry.Values);
        var backup = new CursorBackup();
        CursorService.Apply(registry, backup, "Tidyshelf", Set);
        Assert.Equal(@"C:\t\h.cur", registry.Values["Hand"].Data);
        CursorService.Restore(registry, backup);
        Assert.Equal(before, registry.Values);
        Assert.Empty(backup.Values);
    }

    [Fact]
    public void Applying_twice_keeps_the_original_backup()
    {
        var registry = new FakeRegistry();
        var backup = new CursorBackup();
        CursorService.Apply(registry, backup, "one", Set);
        CursorService.Apply(registry, backup, "two", new Dictionary<string, string> { ["Arrow"] = @"C:\other.cur" });
        CursorService.Restore(registry, backup);
        Assert.EndsWith("aero_arrow.cur", registry.Values["Arrow"].Data);
        Assert.False(registry.Values.ContainsKey("Hand"));
    }
}
