using System.Security.Cryptography;
using System.Text;
using AxKit.Core;

namespace AxChatLocal.Core;

/// <summary>
/// The key of a connection, kept for this Windows account alone (SPEC.md CH-7.3, CH-D7): one file a server address in
/// <see cref="AppPaths.ChatKeysFolder"/>, its text protected with DPAPI (<see cref="UserSecret"/>), its name the first
/// half of the SHA-256 of the address: a name any address can have as a file, which hides nothing (a kept connection
/// holds its address in the settings file, and a local address is soon found from its hash). The key itself is never
/// in a settings file, a log, a report or Copy diagnostics, and never shown again: the form says one is kept. Kept
/// only after the server accepted it; a key the server refused is forgotten (CH-2.3). The folder is handed in, for
/// the tests.
/// </summary>
public static class ChatKeys
{
    /// <summary>Whether an answer's status says the server refused the key (401, 403): a kept key is then forgotten, at Go and at a reply alike (CH-2.3).</summary>
    public static bool Refused(int status) => status is 401 or 403;

    /// <summary>The purpose a key is protected for (DPAPI's extra entropy, <see cref="UserSecret"/>): a blob of another of axChatLocal's purposes is no key. Its words hold the name the app had until 2026-12-02: the purpose is part of the protection, and a key kept before the rename opens only with it.</summary>
    public const string Purpose = "axChat key";

    /// <summary>The file of an address's key.</summary>
    public static string FileFor(string folder, Uri address) => Path.Combine(folder, NameFor(address));

    /// <summary>The name of an address's key file, without its folder: pure, so that the form names its Key field as the address is typed without reading the disk.</summary>
    public static string NameFor(Uri address)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(address.AbsoluteUri.TrimEnd('/').ToLowerInvariant()));
        return Convert.ToHexString(hash, 0, 16).ToLowerInvariant() + ".key";
    }

    /// <summary>
    /// The names of the key files kept (<see cref="NameFor"/>) that this Windows account can read, read once as the
    /// connection form opens, off the window's thread (root rule 3), so that the form says whether a key is kept for
    /// the address typed without a read at each key press; empty when the folder is not there or cannot be read.
    /// </summary>
    public static IReadOnlySet<string> KeptNames(string folder)
    {
        try
        {
            return Directory.Exists(folder)
                ? Directory.GetFiles(folder, "*.key").Where(file => UserSecret.Unprotect(File.ReadAllText(file).Trim(), Purpose) is not null)
                    .Select(file => Path.GetFileName(file).ToLowerInvariant()).ToHashSet(StringComparer.Ordinal)
                : new HashSet<string>();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new HashSet<string>();
        }
    }

    /// <summary>The key kept for the address; null when none is, or the file is not this account's.</summary>
    public static string? Read(string folder, Uri address)
    {
        var file = FileFor(folder, address);
        try
        {
            return File.Exists(file) ? UserSecret.Unprotect(File.ReadAllText(file).Trim(), Purpose) : null;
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
            // Data written, the connections' keys: their folder, made if it is not there yet.
            Directory.CreateDirectory(folder);
            // Data written, the connections' keys: the key the server took, protected for this Windows account (CH-7.3).
            SafeFile.WriteAllText(FileFor(folder, address), UserSecret.Protect(key, Purpose));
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

            // Data written, the connections' keys: a key forgotten, its file removed (CH-2.3, CH-7.3).
            File.Delete(file);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
