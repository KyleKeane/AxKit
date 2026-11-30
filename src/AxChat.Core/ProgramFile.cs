using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace AxChat.Core;

/// <summary>
/// Which file a program is, as Windows names it for good: the volume's serial number and the file's id on it
/// (<c>FILE_ID_INFO</c>), the same through every path, junction or link that leads to the file, and different for
/// any other file, a copy of it among them.
/// </summary>
public sealed record FileIdentity(ulong Volume, string Id);

/// <summary>
/// The server program as a file (docs/axChat/local-system.md section 6; SPEC.md CH-10.6; the second look at C3, H1 and
/// H2): held open while the server runs, so that it can be neither renamed, written nor replaced (<see cref="Hold"/>,
/// others may read it, and the model processes start from it); the path Windows gives for the held file, every
/// junction and link resolved (<see cref="FinalPath"/>, <see cref="StartPath"/>), from which the server is started; the
/// file's identity (<see cref="IdentityOf"/>), and the identity of the file a process runs (<see cref="ImageOf"/>),
/// asked through Windows' own device path of the image, which no drive letter of this session can turn elsewhere.
/// Windows calls, but for <see cref="StartPath"/>, which is pure.
/// </summary>
public static class ProgramFile
{
    /// <summary>The program's file opened for reading, others allowed to read it alone: while it is open, no program renames, writes, replaces or removes it. Throws as <see cref="FileStream"/> does.</summary>
    public static FileStream Hold(string program) => new FileStream(program, FileMode.Open, FileAccess.Read, FileShare.Read);

    /// <summary>The identity of an open file; null when Windows does not give it (a share that has no file ids, among others).</summary>
    public static FileIdentity? IdentityOf(SafeFileHandle file)
    {
        var info = new byte[24];
        if (!GetFileInformationByHandleEx(file, FileIdInfo, info, info.Length))
        {
            return null;
        }

        // FILE_ID_INFO: the volume's serial number (eight bytes), then the file's id (sixteen).
        return new FileIdentity(BitConverter.ToUInt64(info, 0), Convert.ToHexString(info, 8, 16));
    }

    /// <summary>The path Windows gives for an open file, every junction, link and short name resolved (<c>\\?\C:\...</c>); null when it gives none.</summary>
    public static string? FinalPath(SafeFileHandle file)
    {
        var path = new char[32768];
        var length = GetFinalPathNameByHandleW(file, path, path.Length, 0);
        return length is > 0 and < 32768 ? new string(path, 0, (int)length) : null;
    }

    /// <summary>
    /// A final path as a program is started from: <c>\\?\C:\x</c> as <c>C:\x</c>, <c>\\?\UNC\server\share\x</c> as
    /// <c>\\server\share\x</c>, so that the program finds its own folder as usual; anything else as it is.
    /// </summary>
    public static string StartPath(string finalPath) =>
        finalPath.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase) ? @"\\" + finalPath[8..]
        : finalPath.StartsWith(@"\\?\", StringComparison.Ordinal) && finalPath.Length > 6 && finalPath[5] == ':' ? finalPath[4..]
        : finalPath;

    /// <summary>The identity of the file the process of this id runs; null when Windows will not say (the process has ended, or refuses to be asked).</summary>
    public static FileIdentity? ImageOf(int processId)
    {
        var process = OpenProcess(QueryLimitedInformation, false, processId);
        if (process == 0)
        {
            return null;
        }

        try
        {
            return ImageOf(process);
        }
        finally
        {
            CloseHandle(process);
        }
    }

    /// <summary>The identity of the file the process of this handle runs, a process started suspended among them; null when Windows will not say.</summary>
    public static FileIdentity? ImageOf(nint process)
    {
        var name = new char[32768];
        var size = name.Length;
        // The native name (\Device\HarddiskVolume3\...), opened under Windows' global root, so that no drive letter
        // defined in this session can lead the open to another file.
        if (!QueryFullProcessImageNameW(process, NativeName, name, ref size))
        {
            return null;
        }

        try
        {
            using var image = File.OpenHandle(@"\\?\GLOBALROOT" + new string(name, 0, size), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return IdentityOf(image);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    private const int FileIdInfo = 18;
    private const uint QueryLimitedInformation = 0x1000;
    private const int NativeName = 1;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetFileInformationByHandleEx(SafeFileHandle file, int informationClass, byte[] information, int size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandleW(SafeFileHandle file, char[] path, int size, int flags);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenProcess(uint access, bool inherit, int id);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool QueryFullProcessImageNameW(nint process, int flags, char[] name, ref int size);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);
}
