using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace AxGit.Core;

/// <summary>
/// The few files axGIT itself reads in a repository, after the user said to run git in it (SPEC.md AG-1.6): an
/// untracked file shown in the details (<see cref="UntrackedFile"/>) and the hooks Repository hooks shows
/// (<see cref="RepositoryHooks"/>), each through <see cref="Place"/>; and the identity of the root's <c>.git</c>,
/// which a kept answer is kept with (<see cref="Identity"/>). Before the question nothing here is read but the root's
/// own <c>.git</c> entry. Since the prune of 2026-11-30 axGIT reads none of git's settings files or paths: git does
/// (<see cref="GitTrust"/>); this class lost the reads of the scan that did, and its checks of links, short names,
/// device names and the cloud on the way to a path.
/// </summary>
public static class RepositoryFiles
{
    /// <summary>What a place this refuses is named as.</summary>
    public const string NotRead = "a place axGIT does not read";

    /// <summary>
    /// The full path of <paramref name="path"/> when axGIT may open it, null when it is a place axGIT does not read:
    /// a share in any spelling (<c>\\host</c>, <c>//host</c>), a device path (<c>\\?\</c>, <c>\\.\</c>, <c>\??\</c>), an
    /// alternate stream, a network drive. A path under <paramref name="root"/>, the repository's own folder, is read
    /// wherever that folder lies (a repository opened on a share reads its own files there). Pure but for whether a
    /// drive is a network drive.
    /// </summary>
    public static string? Place(string path, string? root)
    {
        string full;
        try
        {
            if (path.Length == 0 || IsDevicePath(path))
            {
                return null;
            }

            full = Path.GetFullPath(path);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }

        if (IsDevicePath(full))
        {
            return null;
        }

        if (root is not null && Under(root, full))
        {
            return full.IndexOf(':', Path.GetPathRoot(full)!.Length) >= 0 ? null : full;
        }

        // A colon anywhere after a drive's is a stream; a share has none of its own.
        if (full.Length < 3 || !char.IsAsciiLetter(full[0]) || full[1] != ':' || full[2] != Path.DirectorySeparatorChar || full.IndexOf(':', 2) >= 0 || IsNetworkDrive(full[0]))
        {
            return null;
        }

        return full;
    }

    /// <summary>Whether a path is written as a device path: it starts with <c>\\?\</c>, <c>\\.\</c> or <c>\??\</c>, with either slash.</summary>
    private static bool IsDevicePath(string path) =>
        path.Length >= 4 && path[0] is '\\' or '/' && path[3] is '\\' or '/'
        && ((path[1] is '\\' or '/' && path[2] is '?' or '.') || (path[1] == '?' && path[2] == '?'));

    /// <summary>Whether a drive letter is a network drive, as Windows says.</summary>
    public static bool IsNetworkDrive(char letter)
    {
        try
        {
            return new DriveInfo(letter + ":\\").DriveType == DriveType.Network;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    /// <summary>
    /// Whether <paramref name="path"/> lies on another computer (the one look at the allow-list, H2): written as a share
    /// or a device path (it starts with two slashes, either way), on a network drive, or, for an entry that is there,
    /// on another computer by its handle (<see cref="Identity"/>, which a link on the way cannot hide). A path that
    /// cannot be read counts as away. Not on the window's thread: it may wait on the network.
    /// </summary>
    public static bool OnAnotherComputer(string path)
    {
        string full;
        try
        {
            full = Path.GetFullPath(path);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return true;
        }

        return full.Length < 3 || full[0] is '\\' or '/' || IsNetworkDrive(full[0]) || Identity(full, full) is { Remote: true };
    }

    /// <summary>Whether a full path is <paramref name="root"/> or lies under it.</summary>
    public static bool Under(string root, string path)
    {
        var relative = Path.GetRelativePath(root, path);
        return relative == "." || (!relative.StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(relative));
    }

    /// <summary>An entry's own attributes (a link's, never what it points at); null when there is none or it cannot be read.</summary>
    public static FileAttributes? Attributes(string full)
    {
        try
        {
            return File.GetAttributes(full);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>
    /// A reader of a file as text (UTF-8 unless it starts with another encoding's mark), for a read of the caller's
    /// own measure; null when it is a folder or a link (never read through), or a place axGIT does not read
    /// (<see cref="Place"/>). Throws as opening a file does.
    /// </summary>
    public static StreamReader? Reader(string path, string? root)
    {
        if (Place(path, root) is not { } full || Attributes(full) is { } kind && (kind.HasFlag(FileAttributes.Directory) || kind.HasFlag(FileAttributes.ReparsePoint)))
        {
            return null;
        }

        return new StreamReader(full, detectEncodingFromByteOrderMarks: true);
    }

    /// <summary>The names of the files in <paramref name="folder"/>, a full path <see cref="Place"/> gave, for the hooks Repository hooks shows. Throws as a folder's listing does.</summary>
    public static IReadOnlyList<string> FileNames(string folder) => [.. Directory.EnumerateFiles(folder).Select(Path.GetFileName).OfType<string>()];

    /// <summary>The first <paramref name="limit"/> bytes of a file and its whole size, for a hook's text in Repository hooks. Throws as a file's read does.</summary>
    public static (byte[] Start, long Size) Start(string path, int limit)
    {
        using var stream = File.OpenRead(path);
        var bytes = new byte[Math.Min(stream.Length, limit)];
        stream.ReadExactly(bytes);
        return (bytes, stream.Length);
    }

    // ---- The identity of the root's .git (the answer to the question is kept with it) ----

    /// <summary>
    /// Which folder <paramref name="path"/> is (<see cref="FolderIdentity"/>): its file system's name, from
    /// <c>GetVolumeInformationByHandleW</c>, and its volume's serial number and file ID, from
    /// <c>GetFileInformationByHandleEx</c> with <c>FileIdInfo</c> (128 bits, which ReFS needs; the 64 bits of
    /// <c>GetFileInformationByHandle</c> are not unique there), and whether it lies on another computer. The handle is
    /// opened for its attributes alone, with backup semantics, which a folder needs, and on the entry itself, never what
    /// a link points at. Null when it is a place axGIT does not read (<see cref="Place"/>) or cannot be opened; an
    /// identity with no file ID when the volume gives none.
    /// </summary>
    public static FolderIdentity? Identity(string path, string? root)
    {
        if (Place(path, root) is not { } full || Attributes(full) is null)
        {
            return null;
        }

        using var handle = CreateFileW(full, FileReadAttributes, FileShareAll, IntPtr.Zero, OpenExisting, FileFlagBackupSemantics | FileFlagOpenReparsePoint, IntPtr.Zero);
        if (handle.IsInvalid)
        {
            return null;
        }

        var name = new char[MaxPath + 1];
        var fileSystem = GetVolumeInformationByHandleW(handle, null, 0, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, name, name.Length)
            ? new string(name, 0, Array.IndexOf(name, '\0') is >= 0 and var end ? end : name.Length)
            : string.Empty;

        // On another computer by its path (a share, a network drive) or by the handle itself, which a link on the way
        // to a share cannot hide: Windows gives a file's remote protocol only for a file on another computer.
        var protocol = new byte[RemoteProtocolInfoSize];
        var remote = full.StartsWith(@"\\", StringComparison.Ordinal) || IsNetworkDrive(full[0])
            || GetFileInformationByHandleEx(handle, FileRemoteProtocolInfoClass, protocol, protocol.Length);
        if (!GetFileInformationByHandleEx(handle, FileIdInfoClass, out var id, Marshal.SizeOf<FileIdInfo>()) || (id.Low == 0 && id.High == 0))
        {
            return new FolderIdentity(fileSystem, string.Empty, string.Empty, remote);
        }

        return new FolderIdentity(fileSystem, id.Volume.ToString("X16", CultureInfo.InvariantCulture), id.High.ToString("X16", CultureInfo.InvariantCulture) + id.Low.ToString("X16", CultureInfo.InvariantCulture), remote);
    }

    /// <summary>FILE_REMOTE_PROTOCOL_INFO's size: eight fields of 20 bytes, then 8 and 16 reserved four-byte words.</summary>
    private const int RemoteProtocolInfoSize = 116;

    private const int FileRemoteProtocolInfoClass = 13;

    private const uint FileReadAttributes = 0x80;

    private const uint FileShareAll = 0x7;

    private const uint OpenExisting = 3;

    private const uint FileFlagBackupSemantics = 0x02000000;

    private const uint FileFlagOpenReparsePoint = 0x00200000;

    private const int FileIdInfoClass = 18;

    private const int MaxPath = 260;

    /// <summary>FILE_ID_INFO: the volume's serial number and the 128 bits of the file ID, low half first.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct FileIdInfo
    {
        public ulong Volume;
        public ulong Low;
        public ulong High;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string fileName, uint desiredAccess, uint shareMode, IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool GetVolumeInformationByHandleW(SafeFileHandle file, char[]? volumeName, int volumeNameSize, IntPtr serialNumber, IntPtr maximumComponentLength, IntPtr fileSystemFlags, [Out] char[] fileSystemName, int fileSystemNameSize);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetFileInformationByHandleEx(SafeFileHandle file, int informationClass, out FileIdInfo information, int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetFileInformationByHandleEx(SafeFileHandle file, int informationClass, [Out] byte[] information, int size);
}
