using System.Buffers.Binary;
using System.Text;

namespace AxFile.Core;

/// <summary>An item of the Recycle Bin as its record tells it: where it came from and when it was deleted (a FILETIME).</summary>
public sealed record RecycleRecord(string OriginalPath, long DeletedAt);

/// <summary>
/// What axFile can tell before a delete of where the entries go (SPEC.md AF-4.3): to the Recycle Bin; not there,
/// since the drive has none; not there, since each entry alone is larger than the bin's maximum; or not known to fit,
/// for every other doubt. What did happen is looked up in the bin after the delete.
/// </summary>
public enum DeleteGoes
{
    ToRecycleBin,
    NoRecycleBin,
    TooLarge,
    NotKnownToFit,
}

/// <summary>
/// What the Recycle Bin remembers about an item (SPEC.md AF-4.14): a deleted file lives in the bin's folder as
/// <c>$R</c> followed by a random name, and next to it a <c>$I</c> file of the same name holds the original path and
/// the time of the deletion. The window reads the record of each item the shell lists to find the ones it deleted.
/// Before a delete, what can be told of where the entries go (<see cref="Where"/>): the drive's bin and its maximum.
/// </summary>
public static class RecycleBin
{
    private const long Version2 = 2;
    private const int HeaderSize = 24;

    /// <summary>
    /// The room the Recycle Bin's own path takes before what it keeps of an entry, in characters: "X:\$Recycle.Bin\"
    /// (16), the account's SID (52 at the longest, a domain's or an Entra ID account's: a prefix of eight and four
    /// parts of up to eleven), a backslash, and "$R" with six characters in place of the entry's name (8): 77, and
    /// three to spare. The entry's own name is counted on top of it, so the extension it keeps in the bin is covered.
    /// </summary>
    private const int BinPrefix = 80;

    /// <summary>The longest path Windows' shell takes, its last null included (MAX_PATH).</summary>
    private const int MaxPath = 260;

    /// <summary>
    /// Whether the drive of this path has a Recycle Bin that Windows uses (AF-4.3): false on a share, a mapped
    /// network drive and a removable drive (a USB stick), which have none, on a drive whose bin Windows was told not
    /// to use, and where a policy tells Windows to use none (<see cref="PolicyTurnsOff"/>); there the shell's delete
    /// "with undo allowed" deletes for good without a word. The drive's kind is asked first (it touches no network);
    /// only a drive of this computer is then asked for its bin (<c>SHQueryRecycleBinW</c> on its root). When Windows
    /// cannot say, the answer is no. Reads the disk: call it off the UI thread.
    /// </summary>
    public static bool Has(string path)
    {
        try
        {
            if (path.StartsWith(@"\\", StringComparison.Ordinal) || Path.GetPathRoot(Path.GetFullPath(path)) is not { Length: > 0 } root)
            {
                return false;
            }

            if (new DriveInfo(root).DriveType is not (DriveType.Fixed or DriveType.Ram))
            {
                return false;
            }

            var info = new SHQUERYRBINFO { cbSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf<SHQUERYRBINFO>() };
            return SHQueryRecycleBinW(root, ref info) == 0 && !TurnedOff(root) && !PolicyTurnsOff();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    /// <summary>
    /// What can be told before a delete of these entries, all of them in one folder, of where they go (AF-4.3): no
    /// Recycle Bin on the drive (<see cref="Has"/>); otherwise the drive's bin maximum in megabytes
    /// (<see cref="Maximum"/>, or a test's own, <see cref="MaximumInTests"/>) against the room each entry takes
    /// (<see cref="SizeUpTo"/> rounded to the cluster, the count stopping once over the maximum's smaller reading) and,
    /// for an entry over that, its plain length (counted up to the larger reading), decided by <see cref="Decide"/>. A
    /// volume mounted in a folder is weighed by its host drive's values. Reads the disk, a large folder for a while:
    /// call it off the UI thread; the count ends with an <see cref="OperationCanceledException"/> when
    /// <paramref name="token"/> is cancelled.
    /// </summary>
    public static DeleteGoes Where(IReadOnlyList<string> paths, CancellationToken token = default)
    {
        if (paths.Count == 0)
        {
            return DeleteGoes.ToRecycleBin;
        }

        if (!Has(paths[0]))
        {
            return DeleteGoes.NoRecycleBin;
        }

        try
        {
            var root = Path.GetPathRoot(Path.GetFullPath(paths[0]))!;
            var megabytes = MaximumInTests is { } test ? test(root) : Maximum(root);
            if (megabytes is not { } mb || Cluster(root) is not { } cluster)
            {
                return DeleteGoes.NotKnownToFit;
            }

            var rooms = new List<long?>();
            var lengths = new List<long?>();
            foreach (var path in paths)
            {
                var room = SizeUpTo(path, mb * SmallMegabyte, cluster, token);
                rooms.Add(room);
                if (room is not { } known)
                {
                    break;
                }

                // Over the smaller reading: the plain length tells whether it is over the larger one too.
                lengths.Add(known > mb * SmallMegabyte ? SizeUpTo(path, mb * LargeMegabyte, 1, token) : known);
            }

            return Decide(rooms, lengths, mb);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return DeleteGoes.NotKnownToFit;
        }
    }

    /// <summary>A test's own Recycle Bin maximum, in megabytes, for the drive's root it is given, in place of the registry's; null in the program.</summary>
    public static Func<string, int?>? MaximumInTests { get; set; }

    /// <summary>The two readings of the megabyte the bin's maximum is given in: 1,000,000 bytes and 1,048,576.</summary>
    private const long SmallMegabyte = 1_000_000;

    private const long LargeMegabyte = 1_048_576;

    /// <summary>
    /// What entries do with a Recycle Bin of <paramref name="megabytes"/>, as far as can be told (AF-4.3), from the room
    /// each takes on the disk (<paramref name="rooms"/>, rounded to the cluster) and its plain length
    /// (<paramref name="lengths"/>, the same position): each entry's plain length over the maximum read as
    /// N x 1,048,576 bytes: <see cref="DeleteGoes.TooLarge"/> (Windows deletes such an entry for good); all of them
    /// together within the maximum read as N x 1,000,000: <see cref="DeleteGoes.ToRecycleBin"/>; anything else, a size
    /// or the maximum not known (null), an entry between the two readings, entries that fit one by one but not
    /// together, some over and some within: <see cref="DeleteGoes.NotKnownToFit"/> (what Windows does with several
    /// entries that pass the maximum together is not known).
    /// </summary>
    public static DeleteGoes Decide(IReadOnlyList<long?> rooms, IReadOnlyList<long?> lengths, int? megabytes)
    {
        if (megabytes is not { } mb || mb < 0)
        {
            return DeleteGoes.NotKnownToFit;
        }

        if (rooms.Count == 0)
        {
            return DeleteGoes.ToRecycleBin;
        }

        var small = mb * SmallMegabyte;
        var large = mb * LargeMegabyte;
        long total = 0;
        var allOver = true;
        var togetherOver = false;
        for (var i = 0; i < rooms.Count; i++)
        {
            if (rooms[i] is not { } room)
            {
                return DeleteGoes.NotKnownToFit;
            }

            allOver &= i < lengths.Count && lengths[i] is { } length && length > large;
            if (room > small - total)
            {
                togetherOver = true;
            }
            else
            {
                total += room;
            }
        }

        return allOver ? DeleteGoes.TooLarge : togetherOver ? DeleteGoes.NotKnownToFit : DeleteGoes.ToRecycleBin;
    }

    /// <summary>
    /// The room an entry takes, in bytes, counted up to <paramref name="limit"/>: a file's length, or a folder's files
    /// all the way down, of every kind, hidden and system ones included, each rounded up to
    /// <paramref name="cluster"/> (the drive's, so that the count is never below the room the files take on the disk,
    /// whichever of the two Windows weighs; 1 for the plain length). A folder that is a link
    /// (<see cref="IsLink"/>: a junction, a mounted volume, a symbolic link) is not gone into and counts as nothing:
    /// the delete removes the link alone; any other folder is walked, a cloud provider's folder too (listing it
    /// downloads nothing). The count of a folder stops as soon as it is over the limit, and gives what it counted
    /// then. Null when the entry is not there, a folder inside it cannot be read, a link's target cannot be read, or a
    /// path inside it would be too long in the bin (<see cref="BinPrefix"/> and the path below the entry's folder,
    /// <see cref="Below"/>, reaching <see cref="MaxPath"/>).
    /// </summary>
    public static long? SizeUpTo(string path, long limit, long cluster, CancellationToken token = default)
    {
        try
        {
            var entry = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
            var below = Below(entry);
            if (BinPrefix + entry.Length - below >= MaxPath)
            {
                return null;
            }

            if (File.Exists(entry))
            {
                return OnDisk(new FileInfo(entry).Length, cluster);
            }

            if (!Directory.Exists(entry))
            {
                return null;
            }

            if (LinkAt(new DirectoryInfo(entry)))
            {
                return 0;
            }

            long size = 0;
            var folders = new Stack<string>();
            folders.Push(entry);
            while (folders.Count > 0)
            {
                foreach (var inside in new DirectoryInfo(folders.Pop()).EnumerateFileSystemInfos("*", OneFolder))
                {
                    token.ThrowIfCancellationRequested();
                    if (BinPrefix + inside.FullName.Length - below >= MaxPath)
                    {
                        return null;
                    }

                    if (inside is FileInfo file)
                    {
                        size += OnDisk(file.Length, cluster);
                        if (size > limit)
                        {
                            return size;
                        }
                    }
                    else if (!LinkAt(inside))
                    {
                        folders.Push(inside.FullName);
                    }
                }
            }

            return size;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return null;
        }
    }

    /// <summary>
    /// Whether a folder with these attributes and this link target is a link, which a delete removes alone: the
    /// reparse-point attribute and a target (.NET gives one for a junction, a mounted volume and a symbolic link, none
    /// for the other kinds of reparse point, a cloud provider's folder among them).
    /// </summary>
    public static bool IsLink(FileAttributes attributes, string? linkTarget) =>
        (attributes & FileAttributes.ReparsePoint) != 0 && linkTarget is not null;

    /// <summary>The folder as <see cref="IsLink"/> sees it, its target read only where it is a reparse point; a target that cannot be read throws, and the count is then not known.</summary>
    private static bool LinkAt(FileSystemInfo folder) =>
        IsLink(folder.Attributes, (folder.Attributes & FileAttributes.ReparsePoint) != 0 ? folder.LinkTarget : null);

    /// <summary>Where the path below an entry's folder begins in the entry's full path: after the folder and its backslash, which a drive's root already ends in.</summary>
    public static int Below(string entry) => Path.GetDirectoryName(entry) is { } parent
        ? Path.EndsInDirectorySeparator(parent) ? parent.Length : parent.Length + 1
        : 0;

    /// <summary>The entries of one folder, hidden and system ones too, never its subfolders' (the walk goes down itself); a folder that cannot be read throws, so that the count is never short.</summary>
    private static readonly EnumerationOptions OneFolder = new() { RecurseSubdirectories = false, IgnoreInaccessible = false, AttributesToSkip = 0 };

    private static long OnDisk(long length, long cluster) => length <= 0 ? 0 : (length + cluster - 1) / cluster * cluster;

    /// <summary>
    /// The drive's Recycle Bin maximum in megabytes, from the value <c>MaxCapacity</c> under the drive's volume key
    /// (<c>HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\BitBucket\Volume\{guid}</c>), read
    /// as <see cref="MaximumOf"/> reads it. Null when the key or the value is absent or cannot be read.
    /// </summary>
    private static int? Maximum(string root) => MaximumOf(VolumeValue(root, "MaxCapacity"));

    /// <summary>
    /// The maximum a <c>MaxCapacity</c> value gives, in megabytes: a DWORD (an int here), what the Recycle Bin's
    /// properties call "Maximum size (MB)", whose megabyte is not said (<see cref="Decide"/> takes both readings).
    /// Null for anything else (absent, negative, another kind of value): the maximum is then not known.
    /// </summary>
    public static int? MaximumOf(object? value) => value is int megabytes and >= 0 ? megabytes : null;

    /// <summary>The drive's cluster in bytes, from <c>GetDiskFreeSpaceW</c> on its root; null when Windows cannot say.</summary>
    private static long? Cluster(string root) =>
        GetDiskFreeSpaceW(root, out var sectorsPerCluster, out var bytesPerSector, out _, out _) && sectorsPerCluster > 0 && bytesPerSector > 0
            ? (long)sectorsPerCluster * bytesPerSector
            : null;

    /// <summary>
    /// Whether Windows was told to delete at once on this drive (the Recycle Bin's own properties, "Don't move files
    /// to the Recycle Bin"): the value <c>NukeOnDelete</c> under the drive's volume in the user's part of the registry.
    /// </summary>
    private static bool TurnedOff(string root) => VolumeValue(root, "NukeOnDelete") is int nuke && nuke != 0;

    /// <summary>
    /// Whether a policy tells Windows to use no Recycle Bin ("Do not move deleted files to the Recycle Bin"): the
    /// value <c>NoRecycleFiles</c>, not 0, under <c>Software\Microsoft\Windows\CurrentVersion\Policies\Explorer</c> in
    /// the user's or the computer's part of the registry. Read only. The policy that caps the bin's size
    /// (<c>RecycleBinSize</c>) is not read: the look in the bin after the delete says what happened.
    /// </summary>
    private static bool PolicyTurnsOff()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        foreach (var hive in new[] { Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine })
        {
            try
            {
                using var key = hive.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer");
                if (key?.GetValue("NoRecycleFiles") is int value && value != 0)
                {
                    return true;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                // A part of the registry that cannot be read sets no policy here.
            }
        }

        return false;
    }

    /// <summary>
    /// A value of the drive's Recycle Bin settings, under its volume's key in the user's part of the registry
    /// (<c>Software\Microsoft\Windows\CurrentVersion\Explorer\BitBucket\Volume\{guid}</c>); null when the drive has no
    /// volume name, the key or the value is absent, or it cannot be read. Read only.
    /// </summary>
    private static object? VolumeValue(string root, string value)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        try
        {
            var name = new StringBuilder(64);
            if (!GetVolumeNameForVolumeMountPointW(root, name, (uint)name.Capacity))
            {
                return null;
            }

            // "\\?\Volume{guid}\": the key is named by the braces and what is between them.
            var volume = name.ToString();
            var from = volume.IndexOf('{');
            var to = volume.IndexOf('}');
            if (from < 0 || to < from)
            {
                return null;
            }

            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\BitBucket\Volume\" + volume[from..(to + 1)]);
            return key?.GetValue(value);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return null;
        }
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool GetDiskFreeSpaceW(string rootPath, out uint sectorsPerCluster, out uint bytesPerSector, out uint freeClusters, out uint totalClusters);

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct SHQUERYRBINFO
    {
        public uint cbSize;
        public long i64Size;
        public long i64NumItems;
    }

    [System.Runtime.InteropServices.DllImport("shell32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int SHQueryRecycleBinW(string rootPath, ref SHQUERYRBINFO info);

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool GetVolumeNameForVolumeMountPointW(string mountPoint, StringBuilder name, uint length);

    /// <summary>
    /// Which of <paramref name="paths"/> the Recycle Bin holds from a delete made between <paramref name="from"/> and
    /// <paramref name="to"/> (FILETIMEs in UTC, as the records keep them), from the bin's <paramref name="records"/>:
    /// a path with a record of its own (the case not minded) whose time is inside, both ends included; a record before
    /// or after, or of another path, is another deletion. In the order of <paramref name="paths"/>.
    /// </summary>
    public static IReadOnlyList<string> DeletedBetween(IReadOnlyList<string> paths, IEnumerable<RecycleRecord> records, long from, long to)
    {
        var inside = new HashSet<string>(records.Where(record => record.DeletedAt >= from && record.DeletedAt <= to).Select(record => record.OriginalPath), StringComparer.OrdinalIgnoreCase);
        return [.. paths.Where(inside.Contains)];
    }

    /// <summary>The record of the item whose <c>$R…</c> path this is, read from its <c>$I…</c> file; null when the path is not such an item or the record cannot be read.</summary>
    public static RecycleRecord? ReadRecord(string recycledPath)
    {
        var name = Path.GetFileName(recycledPath);
        if (!name.StartsWith("$R", StringComparison.Ordinal) || Path.GetDirectoryName(recycledPath) is not { } folder)
        {
            return null;
        }

        try
        {
            return Parse(File.ReadAllBytes(Path.Combine(folder, "$I" + name[2..])));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// The record's bytes: a version (8 bytes), the size (8), the deletion time (8), then the path, with its length in
    /// characters (4 bytes) before it from version 2 (Windows 10) and as a fixed field before that; null when the
    /// bytes are not a record.
    /// </summary>
    public static RecycleRecord? Parse(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length <= HeaderSize)
        {
            return null;
        }

        var version = BinaryPrimitives.ReadInt64LittleEndian(bytes);
        var deleted = BinaryPrimitives.ReadInt64LittleEndian(bytes[16..]);
        string path;
        if (version == Version2)
        {
            if (bytes.Length < HeaderSize + 4)
            {
                return null;
            }

            var length = BinaryPrimitives.ReadInt32LittleEndian(bytes[HeaderSize..]);
            var available = bytes.Length - HeaderSize - 4;
            path = Encoding.Unicode.GetString(bytes.Slice(HeaderSize + 4, Math.Clamp(length * 2, 0, available)));
        }
        else
        {
            path = Encoding.Unicode.GetString(bytes[HeaderSize..]);
        }

        var end = path.IndexOf('\0');
        if (end >= 0)
        {
            path = path[..end];
        }

        return path.Length == 0 ? null : new RecycleRecord(path, deleted);
    }
}
