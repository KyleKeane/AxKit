using System.Globalization;
using System.IO.Enumeration;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Win32.SafeHandles;

namespace AxGit.Core;

/// <summary>
/// The one way axGIT reads a path that came from a repository (SPEC.md AG-1.6a; the review's fifth pass of
/// 2026-11-28, P2): a <c>.git</c> file's folder, a commondir, the alternates, the includes, the hooks folder, every
/// file a setting names, the repositories inside and <c>.git/modules</c>, the index, the pre-push hook, an untracked
/// file. Every read goes through <see cref="Place"/> first, and a path it refuses is never touched: not its
/// attributes, not its content (<c>RepositoryFilesTests</c> holds that the scan's files use no other way to the
/// disk).
///
/// A path is read only in a positive local form: its full path is a plain path on a drive of this computer
/// (<c>X:\</c>, not a network drive) with no link on its way from the drive's root, or it lies under the
/// repository's own folder, the one the user opened, with no link on its way from there. Anything else is a place
/// axGIT does not read: a share in any spelling (<c>\\host</c>, <c>//host</c>, <c>\\?\UNC\</c>, <c>\??\UNC\</c>), a
/// device path (<c>\\?\</c>, <c>\\.\</c>, <c>\??\</c>), an alternate stream (a colon after the drive's), a name
/// Windows takes for a device (<c>NUL</c>, <c>COM1</c>), a junction or a symbolic link on the way (each folder's own
/// attributes read from the top down, never what it points at). Tried with git 2.53 and .NET 10 through this
/// computer's own share: until then <c>\??\UNC\localhost\C$</c>, <c>\\.\C:</c>, <c>\??\C:</c>, a stream and a
/// junction were each read. Since the review's eleventh pass (H1) a path is read only under the names it really has:
/// a part ending in a dot or a space, a short name with a tilde that <see cref="Path.GetFullPath(string)"/> undoes,
/// and an entry whose written name is not the one its folder lists (a short name of any form) are places axGIT does
/// not read (<see cref="FullPath"/>, <c>ByListedNames</c>).
/// </summary>
public static class RepositoryFiles
{
    /// <summary>What a place this refuses is named as: "include.path names a place axGIT does not read".</summary>
    public const string NotRead = "a place axGIT does not read";

    /// <summary>The names Windows takes for a device in any folder.</summary>
    private static readonly HashSet<string> DeviceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>
    /// The full path of <paramref name="path"/> when it may be read, null when it is a place axGIT does not read.
    /// <paramref name="root"/>: the repository's own folder (a full path), under which a path is read wherever that
    /// folder lies; null for none. Its own attributes are the only ones read: of each folder on the way, which a
    /// link is told by.
    /// </summary>
    public static string? Place(string path, string? root) => Place(path, root, lastMayBeLink: false);

    /// <summary><see cref="Place"/>; <paramref name="lastMayBeLink"/>: the entry itself may be a link, for a read of its own attributes alone (which tell a link).</summary>
    private static string? Place(string path, string? root, bool lastMayBeLink) =>
        Positive(path, root) is { } place && NoLinkBetween(place.Top, place.Full, lastMayBeLink) && ByListedNames(place.Top, place.Full) ? place.Full : null;

    /// <summary>
    /// The full path of <paramref name="path"/>, a relative one from <paramref name="start"/>, when Windows reads it
    /// under the names as they are written (the review's eleventh pass, H1); null otherwise, or when it is no path.
    /// <see cref="Path.GetFullPath(string, string)"/> undoes a short name with a tilde (<c>REPOSI~1</c>) and drops a
    /// trailing dot or space (<c>repo.</c>), so that the text then names a folder (in the work tree, for example) that
    /// the written path did not seem to: such a path is refused. What the text alone cannot tell, a short name without a
    /// tilde, <see cref="Place"/> refuses when it reads (<see cref="ByListedNames"/>).
    /// </summary>
    public static string? FullPath(string path, string start)
    {
        try
        {
            var full = Path.GetFullPath(path, start);
            return AsWritten(path, start, full) ? full : null;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>
    /// Whether <paramref name="full"/>, what <see cref="Path.GetFullPath(string)"/> made of <paramref name="path"/>
    /// (relative from <paramref name="start"/>), has the parts the written path has once <c>.</c> and <c>..</c> are taken
    /// as they are (H1): no part ending in a dot or a space, none of them expanded from a short name. Compared without
    /// case, as Windows names them.
    /// </summary>
    private static bool AsWritten(string path, string start, string full)
    {
        var separators = new[] { '\\', '/' };
        var written = new List<string>();
        if (!Path.IsPathRooted(path))
        {
            var from = Path.GetFullPath(start);
            written.AddRange(from[Path.GetPathRoot(from)!.Length..].Split(separators, StringSplitOptions.RemoveEmptyEntries));
        }
        else if (!Path.IsPathFullyQualified(path) && path.Length >= 2 && path[1] == ':')
        {
            // A drive with no separator, relative to that drive's own current folder: not a form read.
            return false;
        }

        foreach (var part in path[Path.GetPathRoot(path)!.Length..].Split(separators, StringSplitOptions.RemoveEmptyEntries))
        {
            if (part == ".")
            {
                continue;
            }

            if (part == "..")
            {
                if (written.Count > 0)
                {
                    written.RemoveAt(written.Count - 1);
                }

                continue;
            }

            if (part[^1] is '.' or ' ')
            {
                return false;
            }

            written.Add(part);
        }

        var parts = full[Path.GetPathRoot(full)!.Length..].Split(separators, StringSplitOptions.RemoveEmptyEntries);
        return parts.SequenceEqual(written, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Whether every entry below <paramref name="top"/> on the way to <paramref name="full"/> is named by its listed
    /// long name (H1 of the review's eleventh pass): Windows opens an entry by its short name too, also one without a
    /// tilde that fsutil gave (<c>QQ</c>), and then the text names a folder that is not the one read, a folder in the
    /// work tree taken for one outside it. Each name is the one its folder lists (<c>FindFirstFileExW</c>'s
    /// <c>cFileName</c>, on the path as written, <c>\\?\</c>), compared without case; an entry that is not there ends
    /// the look (nothing below it is), one only in the cloud too (nothing below it is listed), and one that cannot be
    /// looked up is not read.
    /// </summary>
    private static bool ByListedNames(string top, string full)
    {
        var relative = Path.GetRelativePath(top, full);
        if (relative == ".")
        {
            return true;
        }

        var at = top;
        foreach (var part in relative.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            at = Path.Combine(at, part);
            var lookedUp = at.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + at[2..] : @"\\?\" + at;
            var handle = FindFirstFileExW(lookedUp, FindExInfoBasic, out var found, FindExSearchNameMatch, IntPtr.Zero, 0);
            if (handle == InvalidHandle)
            {
                var error = Marshal.GetLastWin32Error();
                return error is ErrorFileNotFound or ErrorPathNotFound;
            }

            FindClose(handle);
            if (!string.Equals(found.FileName, part, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (InCloud((FileAttributes)found.Attributes))
            {
                return true;
            }
        }

        return true;
    }

    private const int FindExInfoBasic = 1;

    private const int FindExSearchNameMatch = 0;

    private const int ErrorFileNotFound = 2;

    private const int ErrorPathNotFound = 3;

    private static readonly IntPtr InvalidHandle = new(-1);

    /// <summary>WIN32_FIND_DATAW: the attributes, three times of two words each, the size, two reserved words, the name and the short name.</summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct FindData
    {
        public uint Attributes;
        public uint CreationLow;
        public uint CreationHigh;
        public uint AccessLow;
        public uint AccessHigh;
        public uint WriteLow;
        public uint WriteHigh;
        public uint SizeHigh;
        public uint SizeLow;
        public uint Reserved0;
        public uint Reserved1;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string FileName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)]
        public string AlternateFileName;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindFirstFileExW(string fileName, int infoLevel, out FindData findData, int searchOp, IntPtr searchFilter, int additionalFlags);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool FindClose(IntPtr findFile);

    /// <summary>
    /// The full path of <paramref name="path"/> and the folder its look for links starts from (the repository's
    /// folder, or the drive's root) when it is in a positive local form by its text alone; null otherwise. Nothing on
    /// the disk is read but whether its drive is a network drive.
    /// </summary>
    private static (string Full, string Top)? Positive(string path, string? root)
    {
        string full;
        try
        {
            if (path.Length == 0 || IsDevicePath(path))
            {
                return null;
            }

            full = Path.GetFullPath(path);

            // H1 (the review's eleventh pass): read only under the names as written, never a short name undone or a
            // trailing dot dropped.
            if (!AsWritten(path, Environment.CurrentDirectory, full))
            {
                return null;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }

        // A colon anywhere after a drive's is a stream; a share has none at all.
        if (IsDevicePath(full) || full.IndexOf(':', 2) >= 0)
        {
            return null;
        }

        var parts = full.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Any(part => DeviceNames.Contains(part.Split('.')[0].TrimEnd(' '))))
        {
            return null;
        }

        // Under the repository's own folder, wherever that lies (a repository opened on a share reads its own files there).
        if (root is not null && Under(root, full))
        {
            return (full, root);
        }

        if (full.Length < 3 || !char.IsAsciiLetter(full[0]) || full[1] != ':' || full[2] != Path.DirectorySeparatorChar || IsNetworkDrive(full[0]))
        {
            return null;
        }

        return (full, full[..3]);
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

    /// <summary>Whether a full path is <paramref name="root"/> or lies under it.</summary>
    public static bool Under(string root, string path)
    {
        var relative = Path.GetRelativePath(root, path);
        return relative == "." || (!relative.StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(relative));
    }

    /// <summary>
    /// Whether no folder or file from below <paramref name="top"/> down to <paramref name="full"/> is a link, each
    /// read by its own attributes from the top down; what does not exist ends the look (nothing below it does).
    /// </summary>
    private static bool NoLinkBetween(string top, string full, bool lastMayBeLink)
    {
        var relative = Path.GetRelativePath(top, full);
        if (relative == ".")
        {
            return true;
        }

        var at = top;
        var parts = relative.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in lastMayBeLink ? parts[..^1] : parts)
        {
            at = Path.Combine(at, part);
            FileAttributes kind;
            try
            {
                kind = File.GetAttributes(at);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Not there: nothing below it is either. Not readable: neither is what is below it.
                return ex is FileNotFoundException or DirectoryNotFoundException;
            }

            // L4 (the review's ninth pass): an entry only in the cloud is told from its attributes and never opened to
            // ask whether it is a link; it may end the path, which is then read no further than its attributes, and
            // nothing below it is looked at (that would fetch its listing).
            if (InCloud(kind))
            {
                return string.Equals(at, full, StringComparison.OrdinalIgnoreCase);
            }

            if (kind.HasFlag(FileAttributes.ReparsePoint) && IsLink(at, kind))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Whether an entry with a reparse point is a link to another place (a symbolic link or a junction); a folder
    /// or file of a cloud drive carries one too and is no link. One that cannot be told is taken for a link, and so is
    /// one whose attributes <paramref name="kind"/> mark it as only in the cloud (L4 of the ninth pass): telling would
    /// open it.
    /// </summary>
    public static bool IsLink(string path, FileAttributes kind)
    {
        if (InCloud(kind))
        {
            return true;
        }

        if (!kind.HasFlag(FileAttributes.ReparsePoint))
        {
            return false;
        }

        try
        {
            return (kind.HasFlag(FileAttributes.Directory) ? new DirectoryInfo(path).LinkTarget : new FileInfo(path).LinkTarget) is not null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    // ---- Files the cloud may fetch (the review's eighth pass, N4) ----

    /// <summary>
    /// The marks Windows gives a file or folder that is not wholly on this disk: <c>FILE_ATTRIBUTE_OFFLINE</c>,
    /// <c>FILE_ATTRIBUTE_RECALL_ON_OPEN</c> (a cloud folder fetches its listing when opened) and
    /// <c>FILE_ATTRIBUTE_RECALL_ON_DATA_ACCESS</c> (a cloud file fetches its content when read).
    /// </summary>
    private const FileAttributes Cloudy = FileAttributes.Offline | (FileAttributes)0x40000 | (FileAttributes)0x400000;

    /// <summary>Whether attributes, read from a directory entry or through <see cref="Attributes"/> (neither opens the file), mark an entry the cloud would fetch when it is opened or read: never opened before trust.</summary>
    public static bool InCloud(FileAttributes attributes) => (attributes & Cloudy) != 0;

    /// <summary>
    /// Whether <paramref name="path"/>, or a folder on its way from the repository's root (or from its drive's root),
    /// is marked as only in the cloud (<see cref="InCloud(FileAttributes)"/>): each read by its own attributes, from
    /// the top down, stopping at the first that is, or at one that is not there, or at a reparse point that is not (a
    /// link: never followed, nor opened to tell it, L4 of the ninth pass). The root itself is looked at too. False for a
    /// place whose text <see cref="Place"/> refuses, which is never read anyway.
    /// </summary>
    public static bool InCloudOnTheWay(string path, string? root)
    {
        // A place Place refuses by its text is never touched, not even its attributes (P2).
        if (Positive(path, root) is not { } place)
        {
            return false;
        }

        var full = place.Full;
        var top = Path.GetFullPath(place.Top);
        var at = top;
        var parts = Path.GetRelativePath(top, full) is var relative && relative != "." ? relative.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries) : [];
        foreach (var part in parts.Prepend(string.Empty))
        {
            at = part.Length == 0 ? at : Path.Combine(at, part);
            try
            {
                var kind = File.GetAttributes(at);
                if (InCloud(kind))
                {
                    return true;
                }

                if (kind.HasFlag(FileAttributes.ReparsePoint) && part.Length > 0)
                {
                    return false;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return false;
            }
        }

        return false;
    }

    // ---- The reads, each through Place ----

    /// <summary>An entry's own attributes (a link's, never what it points at); null when there is none or it is a place axGIT does not read.</summary>
    public static FileAttributes? Attributes(string path, string? root)
    {
        if (Place(path, root, lastMayBeLink: true) is not { } full)
        {
            return null;
        }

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
    /// An entry's own attributes, as <see cref="Attributes"/> gives them, and whether Windows said there is no such
    /// entry (<paramref name="Missing"/>; the review's ninth pass, L5): no attributes and not missing is an entry axGIT
    /// cannot read, or a place it does not read, never taken for one that is not there.
    /// </summary>
    public static (FileAttributes? Kind, bool Missing) Look(string path, string? root)
    {
        if (Place(path, root, lastMayBeLink: true) is not { } full)
        {
            return (null, false);
        }

        try
        {
            return (File.GetAttributes(full), false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return (null, ex is FileNotFoundException or DirectoryNotFoundException);
        }
    }

    /// <summary>
    /// A folder's entries, each with whether it is a folder and its own attributes: none for a folder that is empty, is
    /// not there or is no folder; null (the review's ninth pass, M1) when it cannot be listed (Windows refused it, which
    /// until then gave none, the folder taken for empty), is a place axGIT does not read, or is only in the cloud (N4:
    /// listing it would fetch it; the scan names it first).
    /// </summary>
    public static List<(string Name, bool IsFolder, FileAttributes Attributes)>? Entries(string folder, string? root)
    {
        if (Place(folder, root) is not { } full)
        {
            return null;
        }

        var (kind, missing) = Look(full, root);
        if (missing || kind is { } there && !there.HasFlag(FileAttributes.Directory))
        {
            return [];
        }

        if (kind is not { } known || InCloud(known))
        {
            return null;
        }

        try
        {
            return [.. new FileSystemEnumerable<(string, bool, FileAttributes)>(full,
                (ref FileSystemEntry entry) => (entry.FileName.ToString(), entry.IsDirectory, entry.Attributes),
                new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false, ReturnSpecialDirectories = false })];
        }
        catch (DirectoryNotFoundException)
        {
            // Gone since its attributes were read: nothing in it.
            return [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// The first <paramref name="limit"/> characters of a file as text, and whether it goes on; null when it is not
    /// there, is a folder or a link, cannot be read, or is a place axGIT does not read.
    /// </summary>
    public static (string Text, bool Cut)? Text(string path, string? root, int limit = 4096)
    {
        if (Place(path, root) is not { } full || Attributes(full, root) is not { } kind || kind.HasFlag(FileAttributes.Directory) || kind.HasFlag(FileAttributes.ReparsePoint))
        {
            return null;
        }

        try
        {
            using var reader = new StreamReader(full);
            var buffer = new char[limit];
            var read = reader.ReadBlock(buffer, 0, limit);
            return (new string(buffer, 0, read), reader.Peek() >= 0);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// A reader of a file as text (UTF-8 unless it starts with another encoding's mark), for a read of the caller's
    /// own measure; null when it is a folder or a link, or a place axGIT does not read. Throws as opening a file does.
    /// </summary>
    public static StreamReader? Reader(string path, string? root)
    {
        if (Place(path, root) is not { } full || Attributes(full, root) is { } kind && (kind.HasFlag(FileAttributes.Directory) || kind.HasFlag(FileAttributes.ReparsePoint)))
        {
            return null;
        }

        return new StreamReader(full, detectEncodingFromByteOrderMarks: true);
    }

    /// <summary>A file's bytes, whole, up to <paramref name="limit"/>; null when it is not there, is larger, cannot be read, is only in the cloud (N4: never opened) or is a place axGIT does not read.</summary>
    public static byte[]? Bytes(string path, string? root, long limit)
    {
        if (Place(path, root) is not { } full || Attributes(full, root) is not { } kind || kind.HasFlag(FileAttributes.Directory) || kind.HasFlag(FileAttributes.ReparsePoint) || InCloud(kind))
        {
            return null;
        }

        try
        {
            using var stream = File.OpenRead(full);
            if (stream.Length > limit)
            {
                return null;
            }

            var bytes = new byte[stream.Length];
            stream.ReadExactly(bytes);
            return bytes;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// A file's content as its SHA-256: "none" when there is no such file; and words that are no content, which the
    /// scan never lets stand for one (<see cref="IsContent"/>; the eighth pass, N1): "link" for a link or another
    /// reparse point (never read through), "cloud" for a file only in the cloud (N4: never opened), "unread" when it
    /// cannot be read, "not read" for a place axGIT does not read.
    /// </summary>
    public static string Hash(string path, string? root)
    {
        if (Place(path, root) is not { } full)
        {
            return "not read";
        }

        if (Attributes(full, root) is not { } kind || kind.HasFlag(FileAttributes.Directory))
        {
            return "none";
        }

        if (InCloud(kind))
        {
            return "cloud";
        }

        if (kind.HasFlag(FileAttributes.ReparsePoint))
        {
            return "link";
        }

        try
        {
            using var stream = File.OpenRead(full);
            return Convert.ToHexString(SHA256.HashData(stream));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "unread";
        }
    }

    /// <summary>Whether an answer of <see cref="Hash"/> stands for a file's content: a SHA-256, or "none" where there is no such file (N1 of the eighth pass).</summary>
    public static bool IsContent(string hash) => hash == "none" || (hash.Length == 64 && hash.All(char.IsAsciiHexDigitUpper));

    /// <summary>Why <see cref="Hash"/> gave no content, in words for the scan's problem: "a link", "only in the cloud".</summary>
    public static string WhyNotHashed(string hash) => hash switch
    {
        "link" => GitTrust.ALink,
        "cloud" => GitTrust.OnlyInTheCloud,
        "not read" => NotRead,
        _ => GitTrust.Unreadable,
    };

    /// <summary>
    /// A link's target as it is written in the link, never followed (the review's seventh pass, T2: a link's risk is
    /// marked with it): "none" when there is no link there, "unread" when it cannot be read, "not read" for a place axGIT
    /// does not read.
    /// </summary>
    public static string LinkTarget(string path, string? root)
    {
        if (Place(path, root, lastMayBeLink: true) is not { } full)
        {
            return "not read";
        }

        try
        {
            if (Attributes(full, root) is not { } kind)
            {
                return "none";
            }

            // L4 (the ninth pass): an entry only in the cloud is never opened, not even to read a link's target.
            if (InCloud(kind))
            {
                return "cloud";
            }

            return (kind.HasFlag(FileAttributes.Directory) ? new DirectoryInfo(full).LinkTarget : new FileInfo(full).LinkTarget) ?? "none";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "unread";
        }
    }

    // ---- A folder's identity (the review's seventh pass, T1) ----

    /// <summary>
    /// Which folder <paramref name="path"/> is (<see cref="FolderIdentity"/>): its file system's name, from
    /// <c>GetVolumeInformationByHandleW</c>, and its volume's serial number and file ID, from
    /// <c>GetFileInformationByHandleEx</c> with <c>FileIdInfo</c> (128 bits, which ReFS needs; the 64 bits of
    /// <c>GetFileInformationByHandle</c> are not unique there). The handle is opened for its attributes alone, with
    /// backup semantics, which a folder needs, and on the entry itself, never what a final link points at. Null when it
    /// is a place axGIT does not read or cannot be opened; an identity with no file ID when the volume gives none.
    /// </summary>
    public static FolderIdentity? Identity(string path, string? root)
    {
        // L4 (the ninth pass): the attributes first; an entry only in the cloud is never opened.
        if (Place(path, root, lastMayBeLink: true) is not { } full || Attributes(full, root) is not { } kind || InCloud(kind))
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

        // N3 (the eighth pass): on another computer, by its path (a share, a network drive) or by the handle itself,
        // which a link on the way to a share or a drive mapped some other way cannot hide: Windows gives a file's
        // remote protocol only for a file on another computer.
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
