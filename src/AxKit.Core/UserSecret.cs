using System.Runtime.InteropServices;
using System.Text;

namespace AxKit.Core;

/// <summary>
/// Text kept on disk that only this Windows account can read back (security audit S-21): Windows' data protection
/// (DPAPI, <c>CryptProtectData</c>), called directly so that no package is needed. A copy of the file on another
/// computer, in a backup, or read by another user is useless; a program running as the same user can still ask Windows
/// to unprotect it, which no file-based protection prevents. Used for axClip's kept history. A <c>purpose</c> (axChat's
/// blobs, since 2026-11-30) is given to Windows as the protection's extra entropy: a blob protected for a purpose is not
/// read back for another, nor without it. A blob protected without a purpose is read only without one; axChat's
/// readers read their own older blobs that way as well (protected before 2026-11-30, without a purpose), so until such
/// a blob is written again with its purpose, a blob of another kind without a purpose could stand in its place. axChat
/// writes such a blob again with its purpose where it reads it for use: a key at a connection, a kept conversation at
/// its opening (the second look at C4b, L-c).
/// </summary>
public static class UserSecret
{
    /// <summary>The text protected for the current user, as base64.</summary>
    public static string Protect(string text) => Protect(text, null);

    /// <summary>The text protected for the current user and <paramref name="purpose"/> (DPAPI's extra entropy), as base64; read back only with the same purpose.</summary>
    public static string Protect(string text, string? purpose)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        var input = new DataBlob(bytes);
        var entropy = Entropy(purpose);
        try
        {
            var done = entropy.Data == 0
                ? CryptProtectData(ref input, null, 0, 0, 0, UiForbidden, out var output)
                : CryptProtectData(ref input, null, ref entropy, 0, 0, UiForbidden, out output);
            if (!done)
            {
                throw new InvalidOperationException("Windows could not protect the data: " + Marshal.GetLastPInvokeErrorMessage());
            }

            try
            {
                return Convert.ToBase64String(output.ToArray());
            }
            finally
            {
                LocalFree(output.Data);
            }
        }
        finally
        {
            input.Free();
            entropy.Free();
            Array.Clear(bytes);
        }
    }

    /// <summary>The text back from <see cref="Protect(string)"/>'s base64; null when it was protected for another user or computer, or is no such data.</summary>
    public static string? Unprotect(string protectedText) => Unprotect(protectedText, null);

    /// <summary>The text back from <see cref="Protect(string, string?)"/>'s base64 with the same <paramref name="purpose"/>; null for another purpose, another user or computer, or no such data.</summary>
    public static string? Unprotect(string protectedText, string? purpose)
    {
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(protectedText);
        }
        catch (FormatException)
        {
            return null;
        }

        var input = new DataBlob(bytes);
        var entropy = Entropy(purpose);
        try
        {
            var done = entropy.Data == 0
                ? CryptUnprotectData(ref input, 0, 0, 0, 0, UiForbidden, out var output)
                : CryptUnprotectData(ref input, 0, ref entropy, 0, 0, UiForbidden, out output);
            if (!done)
            {
                return null;
            }

            try
            {
                var plain = output.ToArray();
                var text = Encoding.UTF8.GetString(plain);
                Array.Clear(plain);
                return text;
            }
            finally
            {
                LocalFree(output.Data);
            }
        }
        finally
        {
            input.Free();
            entropy.Free();
        }
    }

    private const int UiForbidden = 0x1;

    /// <summary>The purpose as DPAPI's entropy blob; an empty blob (no memory) for none.</summary>
    private static DataBlob Entropy(string? purpose) =>
        string.IsNullOrEmpty(purpose) ? default : new DataBlob(Encoding.UTF8.GetBytes("axKit purpose: " + purpose));

    [StructLayout(LayoutKind.Sequential)]
    private struct DataBlob
    {
        public int Size;
        public nint Data;

        public DataBlob(byte[] bytes)
        {
            Size = bytes.Length;
            Data = Marshal.AllocHGlobal(Math.Max(1, bytes.Length));
            Marshal.Copy(bytes, 0, Data, bytes.Length);
        }

        public readonly byte[] ToArray()
        {
            var bytes = new byte[Size];
            Marshal.Copy(Data, bytes, 0, Size);
            return bytes;
        }

        public void Free()
        {
            if (Data != 0)
            {
                Marshal.FreeHGlobal(Data);
                Data = 0;
            }
        }
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(ref DataBlob dataIn, string? description, nint entropy, nint reserved, nint prompt, int flags, out DataBlob dataOut);

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(ref DataBlob dataIn, string? description, ref DataBlob entropy, nint reserved, nint prompt, int flags, out DataBlob dataOut);

    [DllImport("crypt32.dll", SetLastError = true)]
    private static extern bool CryptUnprotectData(ref DataBlob dataIn, nint description, nint entropy, nint reserved, nint prompt, int flags, out DataBlob dataOut);

    [DllImport("crypt32.dll", SetLastError = true)]
    private static extern bool CryptUnprotectData(ref DataBlob dataIn, nint description, ref DataBlob entropy, nint reserved, nint prompt, int flags, out DataBlob dataOut);

    [DllImport("kernel32.dll")]
    private static extern nint LocalFree(nint memory);
}
