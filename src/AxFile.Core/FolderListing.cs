using AxKit.Core;

namespace AxFile.Core;

/// <summary>One entry of a folder (SPEC.md AF-2.2): its name, its full path, whether it is a folder, its size in bytes (0 for a folder) and when it was last written; a drive of This PC is a folder entry marked as a drive (AF-3.10).</summary>
public sealed record Entry(string Name, string Path, bool IsFolder, long Size, DateTime Modified, bool IsDrive = false)
{
    /// <summary>The list item: a file by its name as it is, a folder as "name, folder", a drive as "Local Disk (C:), drive".</summary>
    public string Label => Name + Kind;

    /// <summary>
    /// The row's words in the folder list (AF-2.2, AF-3.9): the label, with "bookmark" after the entry's type when the
    /// entry is one (the maintainer's round of 2026-12-21: "say bookmark after the item type"), "Music, folder,
    /// bookmark", "notes.txt, bookmark" (a file's type is no word), "Local Disk (C:), drive, bookmark". The name itself
    /// never changes, so that type-to-find, find, a rename and the paths go by the name alone.
    /// </summary>
    public string RowLabel(bool bookmark) => bookmark ? Label + BookmarkWord : Label;

    /// <summary>The word a bookmark's row and a bookmark's completion end with, after the entry's type (AF-3.9).</summary>
    public const string BookmarkWord = ", bookmark";

    /// <summary>What follows the name in the item: ", drive", ", folder", or nothing for a file.</summary>
    private string Kind => IsDrive ? ", drive" : IsFolder ? ", folder" : string.Empty;
}

/// <summary>A folder as read (AF-2.2): the entries shown, and how many hidden ones and how many starting with a period were left out.</summary>
public sealed record Listing(IReadOnlyList<Entry> Entries, int Hidden, int Dot);

/// <summary>The order of the list (AF-3.8): folders first in each; then by name, by date (newest first) or by size (largest first).</summary>
public enum SortBy
{
    Name,
    Date,
    Size,
}

/// <summary>
/// A folder's entries as the list shows them (SPEC.md AF-2.2): folders first, then files, each group in Windows'
/// natural order, hidden and system entries left out unless asked for; the sort orders and the filter (AF-3.8);
/// what Enter does with an entry; the list's name; the information line; the parent; and the reading of a typed
/// path. Pure apart from the file system reads.
/// </summary>
public static class FolderListing
{
    /// <summary>The level above the drives' roots (AF-3.10), shown in the title and the list's name; not a path.</summary>
    public const string ThisPC = "This PC";

    public static bool IsThisPC(string? folder) => string.Equals(folder, ThisPC, StringComparison.Ordinal);

    /// <summary>
    /// The ready drives as the entries of This PC (AF-3.10), in letter order: "Local Disk (C:)", the volume's label or
    /// the kind's name, each a folder entry marked as a drive. A mapped network drive is asked whether it is ready
    /// and for its label only with <paramref name="askNetworkDrives"/>, which a caller on a task passes: the
    /// question can take the network's time limit when the server is away. Without it such a drive is listed by its
    /// letter alone, "Network Drive (Z:)", ready or not, so that what runs on the window's own thread (the Drives
    /// menu as it opens, the drive in hand) never waits (asked there, an unreachable mapped drive would freeze the
    /// window as it started and whenever Drives opened). A drive's kind is asked of Windows alone and touches no
    /// network.
    /// </summary>
    public static IReadOnlyList<Entry> Drives(bool askNetworkDrives)
    {
        var drives = new List<Entry>();
        foreach (var drive in DriveInfo.GetDrives())
        {
            if (DriveEntry(drive.Name, drive.DriveType, askNetworkDrives, () => drive.IsReady ? drive.VolumeLabel : null) is { } entry)
            {
                drives.Add(entry);
            }
        }

        return drives;
    }

    /// <summary>
    /// One drive as an entry of This PC, or null for one that is not ready. <paramref name="label"/> asks the drive
    /// (null when it is not ready); it is not called for a network drive unless <paramref name="askNetworkDrives"/>.
    /// </summary>
    public static Entry? DriveEntry(string root, DriveType kind, bool askNetworkDrives, Func<string?> label)
    {
        var given = string.Empty;
        if (kind != DriveType.Network || askNetworkDrives)
        {
            try
            {
                if (label() is not { } asked)
                {
                    return null;
                }

                given = asked;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        if (given.Length == 0)
        {
            given = kind switch
            {
                DriveType.Removable => "Removable Disk",
                DriveType.CDRom => "CD Drive",
                DriveType.Network => "Network Drive",
                _ => "Local Disk",
            };
        }

        return new Entry($"{given} ({root.TrimEnd('\\')})", root, IsFolder: true, Size: 0, Modified: DateTime.MinValue, IsDrive: true);
    }

    /// <summary>
    /// The entries of <paramref name="folder"/>, sorted, and how many were left out: the hidden and system ones unless
    /// <paramref name="showHidden"/>, those whose name starts with a period unless <paramref name="showDotFiles"/>
    /// (AF-2.2). Throws what the file system throws (a folder gone, access denied), and, in a run through axKit Tools, a
    /// folder no tool reaches as access denied with the door's words (docs/axKit/mcp.md MC-7.0; the window asks the door
    /// first, and this holds every other reader).
    /// </summary>
    public static Listing Read(string folder, bool showHidden, bool showDotFiles)
    {
        if (AxKit.Core.ToolDoor.PathCheck(folder) is { } refused)
        {
            throw new UnauthorizedAccessException(refused);
        }

        var entries = new List<Entry>();
        var hidden = 0;
        var dot = 0;
        foreach (var info in new DirectoryInfo(folder).EnumerateFileSystemInfos())
        {
            if (!showHidden && (info.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0)
            {
                hidden++;
                continue;
            }

            if (!showDotFiles && info.Name.StartsWith('.'))
            {
                dot++;
                continue;
            }

            var isFolder = (info.Attributes & FileAttributes.Directory) != 0;
            var size = !isFolder && info is FileInfo file ? file.Length : 0;
            entries.Add(new Entry(info.Name, info.FullName, isFolder, size, info.LastWriteTime));
        }

        return new Listing(Sort(entries), hidden, dot);
    }

    /// <summary>"Not shown: 3 hidden, 2 starting with a period": the list's last line when entries were left out (AF-2.2).</summary>
    public static string NotShownText(int hidden, int dot)
    {
        var parts = new List<string>();
        if (hidden > 0)
        {
            parts.Add($"{hidden} hidden");
        }

        if (dot > 0)
        {
            parts.Add($"{dot} starting with a period");
        }

        return "Not shown: " + string.Join(", ", parts);
    }

    /// <summary>Folders first, then files, each group in natural order (2 before 10), the way File Explorer sorts by name.</summary>
    public static IReadOnlyList<Entry> Sort(IEnumerable<Entry> entries) => Sort(entries, SortBy.Name);

    /// <summary>Folders first, then files, each group by name, by date newest first, or by size largest first, ties by name (AF-3.8).</summary>
    public static IReadOnlyList<Entry> Sort(IEnumerable<Entry> entries, SortBy by)
    {
        var groups = entries.OrderByDescending(entry => entry.IsFolder);
        var ordered = by switch
        {
            SortBy.Date => groups.ThenByDescending(entry => entry.Modified),
            SortBy.Size => groups.ThenByDescending(entry => entry.Size),
            _ => groups,
        };
        return ordered.ThenBy(entry => entry.Name, NaturalOrder.Instance).ToList();
    }

    // The filter of the list (AF-3.8) is the item window's, the same in every navigator
    // (docs/axKit/framework.md FW-4.10a): the names that contain a text, in any case. The orders are here.

    /// <summary>"name", "date", "size": the order's word for the announcement and the menu.</summary>
    public static string SortName(SortBy by) => by.ToString().ToLowerInvariant();

    /// <summary>"24 items", "1 item", "Empty": the list's accessible name (AF-2.1), the folder's name being the window's. Under a filter the item window adds the text and how many are shown (AF-3.8).</summary>
    public static string ListName(int count) => count switch
    {
        0 => "Empty",
        1 => "1 item",
        _ => $"{count} items",
    };

    /// <summary>"report.pdf, 1.2 MB, modified 2026-10-18 14:02" or "docs, folder, modified 2026-10-18 14:02" (AF-2.4); a drive: "Local Disk (C:), 120 GB free of 476 GB".</summary>
    public static string Information(Entry entry)
    {
        if (entry.IsDrive)
        {
            try
            {
                var drive = new DriveInfo(entry.Path);
                return $"{entry.Name}, {FileSize.Text(drive.AvailableFreeSpace)} free of {FileSize.Text(drive.TotalSize)}";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return entry.Name + ", drive";
            }
        }

        return $"{entry.Name}, {(entry.IsFolder ? "folder" : FileSize.Text(entry.Size))}, modified {entry.Modified:yyyy-MM-dd HH:mm}";
    }

    /// <summary>The folder above; null at a drive's root (AF-3.1).</summary>
    public static string? Parent(string folder) =>
        System.IO.Path.GetDirectoryName(System.IO.Path.TrimEndingDirectorySeparator(folder));

    /// <summary>
    /// A typed path (AF-3.3) with environment variables expanded, a relative one in <paramref name="folder"/> (the
    /// folder shown; null at This PC): the folder to show and, when the path names a file, the file to select; null
    /// when there is no such place. The path is made as axKit Tools judge a tool's text (<c>ToolPaths.Resolve</c>,
    /// docs/axKit/mcp.md MC-7.0), so that what a tool's run was judged by is what opens.
    /// </summary>
    public static (string Folder, string? File)? Resolve(string text, string? folder)
    {
        if (AxKit.Core.ToolPaths.Resolve(text, folder) is not { } full)
        {
            return null;
        }

        // "C:\x\" is the folder C:\x; a drive's root keeps its separator.
        if (System.IO.Path.GetPathRoot(full) != full)
        {
            full = System.IO.Path.TrimEndingDirectorySeparator(full);
        }

        if (Directory.Exists(full))
        {
            return (full, null);
        }

        if (File.Exists(full) && System.IO.Path.GetDirectoryName(full) is { } fileFolder)
        {
            return (fileFolder, full);
        }

        return null;
    }
}
