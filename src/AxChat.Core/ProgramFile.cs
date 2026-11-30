using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace AxChat.Core;

/// <summary>
/// Which file a program is, as Windows names it for good: the volume's serial number and the file's id on it
/// (<c>FILE_ID_INFO</c>), the same through every path, junction or link that leads to the file, and different for
/// any other file, a copy of it among them.
/// </summary>
public sealed record FileIdentity(ulong Volume, string Id);

/// <summary>What Windows said of the file a process runs (<see cref="ProgramFile.ImageOf(int)"/>).</summary>
public enum ImageState
{
    /// <summary>Windows gave the native name the process was created from.</summary>
    Named,

    /// <summary>The process has ended: Windows knows no process of the id, or its handle is signalled.</summary>
    Ended,

    /// <summary>A live process whose name Windows would not give: its access was refused, or the asking failed.</summary>
    Unreadable,
}

/// <summary>
/// The file a process runs, by the native name Windows recorded when it created the process
/// (<c>\Device\HarddiskVolume3\...\llama-server.exe</c>), which no later rename, link or swap of a path changes; or why
/// there is none (<see cref="State"/>).
/// </summary>
public sealed record ProcessImage(ImageState State, string Name)
{
    public static readonly ProcessImage Ended = new(ImageState.Ended, string.Empty);

    public static readonly ProcessImage Unreadable = new(ImageState.Unreadable, string.Empty);
}

/// <summary>
/// The server's files as Windows names them (docs/axChat/local-system.md section 6; SPEC.md CH-10.6; the second and
/// third looks at C3): a file held open so that it can be neither renamed, written nor replaced (<see cref="Hold"/>,
/// others may read it, and the server and its model processes run it); the file's identity (<see cref="IdentityOf"/>);
/// its native path, every junction and link resolved, with no drive letter (<see cref="NtPath"/>), from which the server
/// is started under Windows' global root (<see cref="StartPath"/>, <see cref="StartFolder"/>), so that no drive letter
/// of this session leads the start elsewhere; and the native name a process was created from (<see cref="ImageOf(int)"/>),
/// compared with the held file's native path (<see cref="IsSameImage"/>), never by opening a path again. Windows calls,
/// but for <see cref="StartPath"/>, <see cref="StartFolder"/> and <see cref="IsSameImage"/>, which are pure.
/// </summary>
public static class ProgramFile
{
    /// <summary>The prefix under which a native path is opened or started from: Windows' global root, which no drive letter of this session names (<c>\\?\GLOBALROOT</c> is refused by <c>CreateProcessW</c> with error 87, tried 2026-11-30; this form starts).</summary>
    public const string GlobalRoot = @"\\.\GLOBALROOT";

    /// <summary>A file opened for reading, others allowed to read it alone: while it is open, no program renames, writes, replaces or removes it, nor renames its folder. Throws as <see cref="FileStream"/> does.</summary>
    public static FileStream Hold(string file) => new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);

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

    /// <summary>The native path Windows gives for an open file (<c>\Device\HarddiskVolume3\...</c>), every junction, link and short name resolved, no drive letter; null when it gives none.</summary>
    public static string? NtPath(SafeFileHandle file)
    {
        var path = new char[32768];
        var length = GetFinalPathNameByHandleW(file, path, path.Length, VolumeNameNt);
        return length is > 0 and < 32768 ? new string(path, 0, (int)length) : null;
    }

    /// <summary>The path a program of this native path is started from, or a file of it opened: under Windows' global root (<see cref="GlobalRoot"/>).</summary>
    public static string StartPath(string ntPath) => GlobalRoot + ntPath;

    /// <summary>The folder of a path, without its last backslash: the working folder of a start from <see cref="StartPath"/>.</summary>
    public static string StartFolder(string path) => path.LastIndexOf('\\') is var at and > 0 ? path[..at] : path;

    /// <summary>
    /// Whether a process created from the native name <paramref name="imageName"/> runs the held file of the native path
    /// <paramref name="ntPath"/>: the same name, ignoring case as Windows does; a name with a colon (an alternate stream
    /// of a file, <c>llama-server.exe:x</c>, which has the file's identity) is another program, whatever else it is.
    /// </summary>
    public static bool IsSameImage(string imageName, string ntPath) =>
        !imageName.Contains(':') && imageName.Length > 0 && string.Equals(imageName, ntPath, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The file the process of this id runs (the third look at C3, H-c): its native name; <see cref="ImageState.Ended"/>
    /// when Windows knows no process of the id (error 87) or its handle is signalled; <see cref="ImageState.Unreadable"/>
    /// for a live process whose name Windows will not give (its access refused, or any other failure).
    /// </summary>
    public static ProcessImage ImageOf(int processId)
    {
        var process = OpenProcess(QueryLimitedInformation | Synchronize, false, processId);
        if (process == 0)
        {
            return Marshal.GetLastPInvokeError() == InvalidParameter ? ProcessImage.Ended : ProcessImage.Unreadable;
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

    /// <summary>The file the process of this handle runs (a handle with the right to query and to wait), a process started suspended among them; as <see cref="ImageOf(int)"/>.</summary>
    public static ProcessImage ImageOf(nint process)
    {
        if (WaitForSingleObject(process, 0) == WaitObject0)
        {
            return ProcessImage.Ended;
        }

        var name = new char[32768];
        var size = name.Length;
        if (QueryFullProcessImageNameW(process, NativeName, name, ref size))
        {
            return new ProcessImage(ImageState.Named, new string(name, 0, size));
        }

        return WaitForSingleObject(process, 0) == WaitObject0 ? ProcessImage.Ended : ProcessImage.Unreadable;
    }

    /// <summary>The identity of the file of a native name, opened under Windows' global root: the second condition at a start, after the name; null when it cannot be opened or Windows gives none.</summary>
    public static FileIdentity? IdentityOfImage(string imageName)
    {
        try
        {
            using var image = File.OpenHandle(@"\\?\GLOBALROOT" + imageName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return IdentityOf(image);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    private const int FileIdInfo = 18;
    private const int VolumeNameNt = 2;
    private const uint QueryLimitedInformation = 0x1000;
    private const uint Synchronize = 0x00100000;
    private const int NativeName = 1;
    private const int InvalidParameter = 87;
    private const uint WaitObject0 = 0;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetFileInformationByHandleEx(SafeFileHandle file, int informationClass, byte[] information, int size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandleW(SafeFileHandle file, char[] path, int size, int flags);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenProcess(uint access, bool inherit, int id);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool QueryFullProcessImageNameW(nint process, int flags, char[] name, ref int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint WaitForSingleObject(nint handle, uint milliseconds);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);
}
