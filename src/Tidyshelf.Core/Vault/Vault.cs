using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Tidyshelf.Core.Storage;

namespace Tidyshelf.Core.Vaults;

public record VaultEntry(Guid Id, string Name, long Size, DateTime Added);

public enum VaultStage { Writing, Verifying }

/// <summary>
/// Encrypted file store. A random data key encrypts everything with AES-256-GCM; that key is stored
/// twice, wrapped by the password and by a recovery key.
/// </summary>
public sealed class Vault(string folder)
{
    private const int Iterations = 600_000, ChunkSize = 64 * 1024, NonceSize = 12, TagSize = 16, KeySize = 32;
    private static readonly byte[] Magic = "TSVAULT1"u8.ToArray();
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    private sealed record Wrapped(byte[] Salt, int Iterations, byte[] Blob);
    private sealed record Header(Wrapped Password, Wrapped Recovery);

    private byte[]? _key;
    private List<VaultEntry> _entries = [];

    private string HeaderPath => Path.Combine(folder, "vault.json");
    private string IndexPath => Path.Combine(folder, "index.bin");
    private string FilePath(Guid id) => Path.Combine(folder, "files", id.ToString("N") + ".bin");

    public bool Exists => File.Exists(HeaderPath);
    public bool IsUnlocked => _key != null;
    public IReadOnlyList<VaultEntry> Entries => IsUnlocked ? _entries : throw Locked();

    private static InvalidOperationException Locked() => new("The private box is locked.");

    /// <returns>The recovery key. It is shown once and not stored in readable form.</returns>
    public static string Create(string folder, string password)
    {
        var vault = new Vault(folder);
        if (vault.Exists) throw new IOException("There is already a private box here.");
        if (password.Length == 0) throw new ArgumentException("The password cannot be empty.");
        Directory.CreateDirectory(Path.Combine(folder, "files"));

        var recovery = string.Join("-", Enumerable.Range(0, 6).Select(_ => new string(RandomNumberGenerator.GetItems<char>(Alphabet, 4))));
        vault._key = RandomNumberGenerator.GetBytes(KeySize);
        vault.SaveIndex([]);
        SafeFile.Write(vault.HeaderPath, Json.Write(new Header(Wrap(vault._key, password), Wrap(vault._key, Normalize(recovery)))));
        vault.Lock();
        return recovery;
    }

    public bool Unlock(string password) => Open(h => h.Password, password);

    public bool UnlockWithRecovery(string key) => Open(h => h.Recovery, Normalize(key));

    public void Lock()
    {
        if (_key != null) CryptographicOperations.ZeroMemory(_key);
        _key = null;
        _entries = [];
    }

    public void ChangePassword(string password)
    {
        if (_key == null) throw Locked();
        if (password.Length == 0) throw new ArgumentException("The password cannot be empty.");
        var header = ReadHeader() with { Password = Wrap(_key, password) };
        SafeFile.Write(HeaderPath, Json.Write(header), HeaderPath + ".backup");
    }

    /// <summary>
    /// Moves a file in: encrypt, read the copy back, compare, record it, and only then delete the original.
    /// The deletion does not securely erase the disk.
    /// </summary>
    public VaultEntry AddFile(string path, Action<VaultStage>? progress = null)
    {
        if (_key == null) throw Locked();
        var full = Path.GetFullPath(path);
        if (full.StartsWith(Path.GetFullPath(folder) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Files of the private box cannot be added to it.");

        var id = Guid.NewGuid();
        var stored = FilePath(id);
        try
        {
            VaultEntry entry;
            // Held open without write sharing, so it cannot change between copying and deleting.
            using (var source = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            {
                byte[] hash;
                using (var target = new FileStream(stored, FileMode.CreateNew, FileAccess.Write))
                {
                    hash = Encrypt(source, target, id, progress);
                    target.Flush(true);
                }
                progress?.Invoke(VaultStage.Verifying);
                using (var check = SHA256.Create())
                using (var sink = new CryptoStream(Stream.Null, check, CryptoStreamMode.Write))
                {
                    Decrypt(stored, sink, id);
                    sink.FlushFinalBlock();
                    if (!check.Hash!.AsSpan().SequenceEqual(hash)) throw new CryptographicException("The copy does not match the original.");
                }
                entry = new VaultEntry(id, Path.GetFileName(full), source.Length, DateTime.UtcNow);
                SaveIndex([.. _entries, entry]);
                File.Delete(full);
            }
            return entry;
        }
        catch
        {
            // Unless the file made it into the index, the half-made copy is removed.
            if (_entries.All(e => e.Id != id)) File.Delete(stored);
            throw;
        }
    }

    /// <summary>Writes a decrypted copy. An existing file is never overwritten.</summary>
    public void Export(Guid id, string destination)
    {
        if (_key == null) throw Locked();
        if (File.Exists(destination)) throw new IOException("A file with that name already exists.");
        var temp = destination + ".tmp";
        try
        {
            using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write)) Decrypt(FilePath(id), output, id);
            File.Move(temp, destination);
        }
        catch (CryptographicException)
        {
            File.Delete(temp);
            throw;
        }
    }

    public void Remove(Guid id)
    {
        if (_key == null) throw Locked();
        SaveIndex(_entries.Where(e => e.Id != id).ToList());
        File.Delete(FilePath(id));
    }

    private Header ReadHeader()
    {
        try
        {
            if (JsonSerializer.Deserialize<Header>(File.ReadAllText(HeaderPath), Json.Options) is { Password: not null, Recovery: not null } header)
                return header;
        }
        catch (JsonException) { }
        throw new InvalidDataException("The private box header is damaged.");
    }

    private bool Open(Func<Header, Wrapped> pick, string secret)
    {
        var wrapped = pick(ReadHeader());
        byte[] key;
        try { key = Open(Derive(secret, wrapped.Salt, wrapped.Iterations), wrapped.Blob, Magic); }
        catch (CryptographicException) { return false; }
        // Read the list before unlocking, so a damaged one can never be replaced by an empty one.
        var entries = ReadIndex(key, IndexPath);
        if (entries == null)
        {
            entries = ReadIndex(key, IndexPath + ".backup")
                      ?? throw new InvalidDataException("The private box file list is damaged. The encrypted files are still in its folder.");
            File.Copy(IndexPath, Path.Combine(folder, "index.damaged"), true);
            File.Copy(IndexPath + ".backup", IndexPath, true);
        }
        (_key, _entries) = (key, entries);
        return true;
    }

    private static List<VaultEntry>? ReadIndex(byte[] key, string path)
    {
        if (!File.Exists(path)) return null;
        try { return JsonSerializer.Deserialize<List<VaultEntry>>(Open(key, File.ReadAllBytes(path), Magic), Json.Options); }
        catch (Exception e) when (e is CryptographicException or JsonException) { return null; }
    }

    private void SaveIndex(List<VaultEntry> entries)
    {
        var sealedIndex = Seal(_key!, Encoding.UTF8.GetBytes(Json.Write(entries)), Magic);
        var temp = IndexPath + ".tmp";
        using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write))
        {
            stream.Write(sealedIndex);
            stream.Flush(true);
        }
        if (File.Exists(IndexPath)) File.Replace(temp, IndexPath, IndexPath + ".backup");
        else File.Move(temp, IndexPath);
        _entries = entries;
    }

    private static string Normalize(string recovery) => new(recovery.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());

    private static byte[] Derive(string secret, byte[] salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(secret, salt, iterations, HashAlgorithmName.SHA256, KeySize);

    private static Wrapped Wrap(byte[] key, string secret)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        return new(salt, Iterations, Seal(Derive(secret, salt, Iterations), key, Magic));
    }

    /// <summary>nonce, tag, ciphertext.</summary>
    private static byte[] Seal(byte[] key, ReadOnlySpan<byte> plain, ReadOnlySpan<byte> bound)
    {
        var result = new byte[NonceSize + TagSize + plain.Length];
        var nonce = result.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, plain, result.AsSpan(NonceSize + TagSize), result.AsSpan(NonceSize, TagSize), bound);
        return result;
    }

    private static byte[] Open(byte[] key, ReadOnlySpan<byte> blob, ReadOnlySpan<byte> bound)
    {
        if (blob.Length < NonceSize + TagSize) throw new CryptographicException("Damaged data.");
        var plain = new byte[blob.Length - NonceSize - TagSize];
        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(blob[..NonceSize], blob[(NonceSize + TagSize)..], blob.Slice(NonceSize, TagSize), plain, bound);
        return plain;
    }

    /// <summary>Each chunk is tied to its file, position and whether it is the last, so none can be moved or cut.</summary>
    private static byte[] Bound(Guid id, long index, bool last)
    {
        var data = new byte[25];
        id.TryWriteBytes(data);
        BinaryPrimitives.WriteInt64LittleEndian(data.AsSpan(16), index);
        data[24] = last ? (byte)1 : (byte)0;
        return data;
    }

    private byte[] Encrypt(Stream source, Stream target, Guid id, Action<VaultStage>? progress)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        target.Write(Magic);
        var buffer = new byte[ChunkSize];
        var next = new byte[ChunkSize];
        var length = source.ReadAtLeast(buffer, ChunkSize, false);
        var size = new byte[4];
        for (long index = 0; ; index++)
        {
            progress?.Invoke(VaultStage.Writing);
            var following = length == ChunkSize ? source.ReadAtLeast(next, ChunkSize, false) : 0;
            var last = following == 0;
            hash.AppendData(buffer, 0, length);
            var sealedChunk = Seal(_key!, buffer.AsSpan(0, length), Bound(id, index, last));
            BinaryPrimitives.WriteInt32LittleEndian(size, sealedChunk.Length);
            target.Write(size);
            target.Write(sealedChunk);
            if (last) return hash.GetHashAndReset();
            (buffer, next) = (next, buffer);
            length = following;
        }
    }

    private void Decrypt(string path, Stream output, Guid id)
    {
        using var input = File.OpenRead(path);
        var magic = new byte[Magic.Length];
        var size = new byte[4];
        if (input.ReadAtLeast(magic, magic.Length, false) != magic.Length || !magic.AsSpan().SequenceEqual(Magic))
            throw new CryptographicException("Damaged file.");
        for (long index = 0; ; index++)
        {
            if (input.ReadAtLeast(size, 4, false) != 4) throw new CryptographicException("The file is cut short.");
            var length = BinaryPrimitives.ReadInt32LittleEndian(size);
            if (length < NonceSize + TagSize || length > NonceSize + TagSize + ChunkSize) throw new CryptographicException("Damaged file.");
            var chunk = new byte[length];
            if (input.ReadAtLeast(chunk, length, false) != length) throw new CryptographicException("The file is cut short.");
            var last = input.Position == input.Length;
            output.Write(Open(_key!, chunk, Bound(id, index, last)));
            if (last) return;
        }
    }
}
