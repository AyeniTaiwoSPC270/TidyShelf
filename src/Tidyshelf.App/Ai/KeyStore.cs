using System.Security.Cryptography;
using System.Text;

namespace Tidyshelf.App.Ai;

/// <summary>API keys, encrypted for this Windows user with DPAPI, in their own files.</summary>
internal static class KeyStore
{
    private static string PathOf(string name) => Path.Combine(App.DataFolder, name + ".key");

    public static string? Read(string name)
    {
        try
        {
            return File.Exists(PathOf(name))
                ? Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(PathOf(name)), null, DataProtectionScope.CurrentUser))
                : null;
        }
        catch (CryptographicException) { return null; } // copied from another PC or user
    }

    public static void Write(string name, string key)
    {
        if (key.Length == 0) { File.Delete(PathOf(name)); return; }
        Directory.CreateDirectory(App.DataFolder);
        File.WriteAllBytes(PathOf(name), ProtectedData.Protect(Encoding.UTF8.GetBytes(key), null, DataProtectionScope.CurrentUser));
    }
}
