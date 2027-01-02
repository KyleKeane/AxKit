using System.Runtime.InteropServices;

namespace Tables;

/// <summary>Windows' own protection of data for the current user (DPAPI), called directly: .NET has it as a package only.</summary>
public static class WindowsProtection
{
    private const int NoWindow = 0x1;

    public static byte[] Close(byte[] open) => Call(open, closes: true) ?? throw new Fault("Windows did not protect the key");

    /// <summary>The bytes back; null when they were closed for another user or computer, or are damaged.</summary>
    public static byte[]? Open(byte[] closed) => Call(closed, closes: false);

    private static byte[]? Call(byte[] bytes, bool closes)
    {
        var given = new Blob { Size = bytes.Length, Data = Marshal.AllocHGlobal(Math.Max(1, bytes.Length)) };
        var made = default(Blob);
        try
        {
            Marshal.Copy(bytes, 0, given.Data, bytes.Length);
            var done = closes
                ? CryptProtectData(ref given, null, 0, 0, 0, NoWindow, out made)
                : CryptUnprotectData(ref given, 0, 0, 0, 0, NoWindow, out made);
            if (!done)
            {
                return null;
            }

            var result = new byte[made.Size];
            Marshal.Copy(made.Data, result, 0, made.Size);
            return result;
        }
        finally
        {
            // One of the two is the open key: both are wiped before their memory goes back.
            Wipe(given);
            Marshal.FreeHGlobal(given.Data);
            if (made.Data != 0)
            {
                Wipe(made);
                LocalFree(made.Data);
            }
        }
    }

    private static void Wipe(Blob blob) => Marshal.Copy(new byte[blob.Size], 0, blob.Data, blob.Size);

    [StructLayout(LayoutKind.Sequential)]
    private struct Blob
    {
        public int Size;
        public nint Data;
    }

    [DllImport("crypt32.dll", CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(ref Blob given, string? description, nint entropy, nint reserved, nint prompt, int flags, out Blob made);

    [DllImport("crypt32.dll")]
    private static extern bool CryptUnprotectData(ref Blob given, nint description, nint entropy, nint reserved, nint prompt, int flags, out Blob made);

    [DllImport("kernel32.dll")]
    private static extern nint LocalFree(nint memory);
}
