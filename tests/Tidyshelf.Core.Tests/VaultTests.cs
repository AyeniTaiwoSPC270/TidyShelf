using System.Security.Cryptography;
using Tidyshelf.Core.Vaults;

namespace Tidyshelf.Core.Tests;

public sealed class VaultTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private readonly string _folder;

    public VaultTests() => _folder = Path.Combine(_temp.Path, "vault");

    public void Dispose() => _temp.Dispose();

    private string Source(int size = 200_000)
    {
        var path = Path.Combine(_temp.Path, "secret.bin");
        File.WriteAllBytes(path, RandomNumberGenerator.GetBytes(size));
        return path;
    }

    private (Vault, string) New()
    {
        var recovery = Vault.Create(_folder, "pass word");
        var vault = new Vault(_folder);
        Assert.True(vault.Unlock("pass word"));
        return (vault, recovery);
    }

    private string StoredFile() => Assert.Single(Directory.GetFiles(Path.Combine(_folder, "files")));

    [Theory]
    [InlineData(0)]
    [InlineData(65536)]
    [InlineData(200_000)]
    public void Round_trip(int size)
    {
        var (vault, _) = New();
        var source = Source(size);
        var original = File.ReadAllBytes(source);
        var entry = vault.AddFile(source);
        Assert.False(File.Exists(source));

        var reopened = new Vault(_folder);
        Assert.True(reopened.Unlock("pass word"));
        Assert.Equal("secret.bin", Assert.Single(reopened.Entries).Name);
        var output = Path.Combine(_temp.Path, "out.bin");
        reopened.Export(entry.Id, output);
        Assert.Equal(original, File.ReadAllBytes(output));
    }

    [Fact]
    public void Wrong_password_fails_and_names_are_not_readable()
    {
        var (vault, _) = New();
        vault.AddFile(Source(10));
        var other = new Vault(_folder);
        Assert.False(other.Unlock("wrong"));
        Assert.False(other.IsUnlocked);
        Assert.Throws<InvalidOperationException>(() => other.Entries);
        Assert.All(Directory.GetFiles(_folder, "*", SearchOption.AllDirectories),
            f => Assert.DoesNotContain("secret", File.ReadAllText(f)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Tampered_or_truncated_file_fails_and_leaves_no_output(bool truncate)
    {
        var (vault, _) = New();
        var entry = vault.AddFile(Source());
        var bytes = File.ReadAllBytes(StoredFile());
        if (truncate) bytes = bytes[..(8 + 4 + 12 + 16 + 65536)]; // exactly the first chunk
        else bytes[^1] ^= 1;
        File.WriteAllBytes(StoredFile(), bytes);

        var output = Path.Combine(_temp.Path, "out.bin");
        Assert.ThrowsAny<CryptographicException>(() => vault.Export(entry.Id, output));
        Assert.False(File.Exists(output));
        Assert.False(File.Exists(output + ".tmp"));
    }

    [Fact]
    public void Recovery_key_works_and_password_can_be_changed()
    {
        var (_, recovery) = New();
        var vault = new Vault(_folder);
        Assert.False(vault.UnlockWithRecovery("AAAA-BBBB"));
        Assert.True(vault.UnlockWithRecovery(recovery.ToLowerInvariant()));
        vault.ChangePassword("new one");
        Assert.False(new Vault(_folder).Unlock("pass word"));
        Assert.True(new Vault(_folder).Unlock("new one"));
        Assert.True(new Vault(_folder).UnlockWithRecovery(recovery));
    }

    [Fact]
    public void Original_is_deleted_only_after_verified_copy()
    {
        var (vault, _) = New();
        var source = Source();
        Assert.ThrowsAny<CryptographicException>(() => vault.AddFile(source, stage =>
        {
            if (stage != VaultStage.Verifying) return;
            var bytes = File.ReadAllBytes(StoredFile());
            bytes[100] ^= 1;
            File.WriteAllBytes(StoredFile(), bytes);
        }));
        Assert.True(File.Exists(source));
        Assert.Empty(vault.Entries);
        Assert.Empty(Directory.GetFiles(Path.Combine(_folder, "files")));
    }

    [Theory]
    [InlineData(VaultStage.Writing)]
    [InlineData(VaultStage.Verifying)]
    public void Interrupted_add_loses_nothing(VaultStage when)
    {
        var (vault, _) = New();
        var source = Source();
        var original = File.ReadAllBytes(source);
        Assert.Throws<OperationCanceledException>(() => vault.AddFile(source, stage => { if (stage == when) throw new OperationCanceledException(); }));
        Assert.Equal(original, File.ReadAllBytes(source));
        Assert.Empty(vault.Entries);
    }

    [Fact]
    public void Export_never_overwrites_and_lock_forgets()
    {
        var (vault, _) = New();
        var entry = vault.AddFile(Source(10));
        var existing = _temp.File("existing.txt", "keep");
        Assert.Throws<IOException>(() => vault.Export(entry.Id, existing));
        Assert.Equal("keep", File.ReadAllText(existing));
        vault.Lock();
        Assert.Throws<InvalidOperationException>(() => vault.Export(entry.Id, existing + "2"));
    }

    [Fact]
    public void Creating_over_an_existing_vault_is_refused()
    {
        New();
        Assert.Throws<IOException>(() => Vault.Create(_folder, "again"));
    }

    [Fact]
    public void A_damaged_file_list_falls_back_to_the_previous_one_and_nothing_is_overwritten()
    {
        var (vault, _) = New();
        vault.AddFile(Source(10));
        vault.AddFile(_temp.File("second.txt"));
        var index = Path.Combine(_folder, "index.bin");
        File.WriteAllText(index, "damaged");

        var reopened = new Vault(_folder);
        Assert.True(reopened.Unlock("pass word"));
        Assert.Equal("secret.bin", Assert.Single(reopened.Entries).Name);
        Assert.True(File.Exists(Path.Combine(_folder, "index.damaged")));
    }

    [Fact]
    public void With_no_readable_file_list_the_box_stays_locked()
    {
        var (vault, _) = New();
        vault.AddFile(Source(10));
        File.WriteAllText(Path.Combine(_folder, "index.bin"), "damaged");
        File.WriteAllText(Path.Combine(_folder, "index.bin.backup"), "damaged");
        var reopened = new Vault(_folder);
        Assert.Throws<InvalidDataException>(() => reopened.Unlock("pass word"));
        Assert.False(reopened.IsUnlocked);
    }

    [Fact]
    public void A_damaged_header_is_reported_as_damaged_data()
    {
        New();
        File.WriteAllText(Path.Combine(_folder, "vault.json"), "{ half");
        Assert.Throws<InvalidDataException>(() => new Vault(_folder).Unlock("pass word"));
    }
}
