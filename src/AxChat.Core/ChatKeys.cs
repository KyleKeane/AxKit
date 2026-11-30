using System.Security.Cryptography;
using System.Text;
using AxKit.Core;

namespace AxChat.Core;

/// <summary>
/// The key of a connection, kept for this Windows account alone (SPEC.md CH-7.3, CH-D7): one file a server address in
/// <see cref="AppPaths.ChatKeysFolder"/>, its text protected with DPAPI (<see cref="UserSecret"/>), its name the first
/// half of the SHA-256 of the address, so that not even the address is written in the clear. Never in a settings file,
/// a log, a report or Copy diagnostics, and never shown again: the form says one is kept. Kept only after the server
/// accepted it; a key the server refused is forgotten (CH-2.3). The folder is handed in, for the tests.
/// </summary>
public static class ChatKeys
{
    /// <summary>The file of an address's key.</summary>
    public static string FileFor(string folder, Uri address)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(address.AbsoluteUri.TrimEnd('/').ToLowerInvariant()));
        return Path.Combine(folder, Convert.ToHexString(hash, 0, 16).ToLowerInvariant() + ".key");
    }

    /// <summary>The key kept for the address; null when none is, or the file is not this account's.</summary>
    public static string? Read(string folder, Uri address)
    {
        var file = FileFor(folder, address);
        try
        {
            return File.Exists(file) ? UserSecret.Unprotect(File.ReadAllText(file).Trim()) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Keeps the key for the address, protected; true when it was written.</summary>
    public static bool Keep(string folder, Uri address, string key)
    {
        try
        {
            Directory.CreateDirectory(folder);
            SafeFile.WriteAllText(FileFor(folder, address), UserSecret.Protect(key));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>Forgets the address's key; true when one was kept.</summary>
    public static bool Forget(string folder, Uri address)
    {
        var file = FileFor(folder, address);
        try
        {
            if (!File.Exists(file))
            {
                return false;
            }

            File.Delete(file);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
