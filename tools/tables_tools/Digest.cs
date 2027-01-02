using System.Security.Cryptography;

namespace Tables;

/// <summary>The digest of a file of the core: the same for one content, however git wrote its line ends on this computer.</summary>
public static class Digest
{
    /// <summary>SHA-256, lower-case hex, of the bytes without a leading byte order mark and with each CR LF as LF.</summary>
    public static string Of(byte[] bytes)
    {
        var kept = new List<byte>(bytes.Length);
        for (var at = bytes is [0xEF, 0xBB, 0xBF, ..] ? 3 : 0; at < bytes.Length; at++)
        {
            if (bytes[at] != 0x0D || at + 1 == bytes.Length || bytes[at + 1] != 0x0A)
            {
                kept.Add(bytes[at]);
            }
        }

        return Convert.ToHexStringLower(SHA256.HashData(kept.ToArray()));
    }
}
