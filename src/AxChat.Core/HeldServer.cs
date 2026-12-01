using System.Security.Cryptography;
using AxKit.Core;

namespace AxChat.Core;

/// <summary>
/// The server a conversation was held with (SPEC.md CH-2.4a, CH-5.3; the second look at C4, H1), so that a conversation
/// opened again never reaches another server silently. In memory it is the server's <see cref="Canonical"/> form; in a
/// kept conversation's file it is a <see cref="Mark"/>, a keyed hash (HMAC-SHA256) of that form with a key of this
/// Windows account's (<see cref="Key"/>, DPAPI through <see cref="UserSecret"/>), so that the file never holds the
/// address or the host, and a mark cannot be tried against a list of addresses without the key. The server axChat
/// starts is one server across its starts (its port is new at each), <see cref="StartedServer"/>.
/// </summary>
public static class HeldServer
{
    /// <summary>The canonical form of the server axChat starts: one server, whatever its port.</summary>
    public const string StartedServer = "the llama.cpp server axChat starts";

    /// <summary>The purpose the key is protected for (DPAPI's extra entropy, L5).</summary>
    public const string Purpose = "axChat server mark";

    /// <summary>An address as <see cref="AddressRule.Same"/> compares it: scheme, host, port and path, a last slash aside.</summary>
    public static string Canonical(Uri address) => address.AbsoluteUri.TrimEnd('/');

    /// <summary>The mark of a server's canonical form under the key: base64 of its HMAC-SHA256. Pure.</summary>
    public static string Mark(byte[] key, string canonical) => SettingsSeal.Hmac(key, "axChat server: " + canonical);

    /// <summary>Whether a file's mark is the mark of <paramref name="canonical"/> under the key, compared in constant time; an empty mark is no server's.</summary>
    public static bool IsMarkOf(string mark, byte[] key, string canonical) =>
        mark.Length > 0 && SettingsSeal.Same(mark, Mark(key, canonical));

    /// <summary>
    /// The key of the marks, read from its file, or made when there is none (put in place only if none came meanwhile,
    /// so that two windows end with one key) or when this account cannot read the one there (the marks made with it
    /// then match no server, and an opening asks); null when it can be neither read nor written.
    /// </summary>
    public static byte[]? Key(string keyFile)
    {
        if (Read(keyFile) is { } kept)
        {
            return kept;
        }

        try
        {
            // Data written, the server marks' key: 32 random bytes, protected for this Windows account before they are written.
            var text = UserSecret.Protect(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)), Purpose);
            // Data written, the server marks' key: its folder, made if it is not there yet.
            Directory.CreateDirectory(Path.GetDirectoryName(keyFile)!);
            if (File.Exists(keyFile))
            {
                // Data written, the server marks' key: one this account cannot read, replaced (the marks made with it match no server).
                SafeFile.WriteAllText(keyFile, text);
            }
            else
            {
                var temporary = $"{keyFile}.{Guid.NewGuid():N}.tmp";
                // Data written, the server marks' key: the new key, written beside its place first.
                File.WriteAllText(temporary, text);
                try
                {
                    // Data written, the server marks' key: put in place only when no other window put one there meanwhile.
                    File.Move(temporary, keyFile, overwrite: false);
                }
                catch (IOException)
                {
                    // Data written, the server marks' key: the temporary file of a key another window put in place first.
                    File.Delete(temporary);
                }
            }

            return Read(keyFile);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    private static byte[]? Read(string keyFile)
    {
        try
        {
            if (!File.Exists(keyFile) || UserSecret.Unprotect(File.ReadAllText(keyFile).Trim(), Purpose) is not { } text)
            {
                return null;
            }

            return Convert.FromBase64String(text) is { Length: 32 } key ? key : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException)
        {
            return null;
        }
    }
}
