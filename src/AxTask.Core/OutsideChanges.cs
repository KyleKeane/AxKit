using AxKit.Core;

namespace AxTask.Core;

/// <summary>What a level of axTask is made of on disk (<see cref="LookKind"/>).</summary>
public enum LookKind
{
    /// <summary>A list's level: the files and folders right in its folder, its history left out.</summary>
    List,

    /// <summary>A top level or a smart list: the top folder's files and folders, and each folder in it as a list.</summary>
    Top,

    /// <summary>The search's level: the files it found, each read again on every fill.</summary>
    Files,
}

/// <summary>The part of the disk a level is read from: the folder of a list or of the top, or the files the search found.</summary>
public sealed record LookScope(LookKind Kind, string Folder, IReadOnlyList<string> Files);

/// <summary>
/// A level's files and folders as they were at one moment: each by its name under the scope's folder (a folder with a
/// backslash after its name), with its last write time; a folder has none, since its time changes with what is in it.
/// </summary>
public sealed record LookPicture(IReadOnlyDictionary<string, DateTime> Entries);

/// <summary>How many names came, changed their write time or went between two pictures.</summary>
public sealed record LookDifference(int New, int Changed, int Removed)
{
    public bool Any => New > 0 || Changed > 0 || Removed > 0;
}

/// <summary>
/// axTask reads its level again as its window comes to the front (SPEC.md TK-4.5d), pure: the picture of a level's
/// files taken as the window fills it (<see cref="Take"/>, on the window's thread with the fill, and again off it as the
/// window comes back), the two compared by name and write time (<see cref="Compare"/>: a name not there before is
/// new, a name there with another write time changed, a name gone removed, so a rename by another program is one
/// removed and one new), and the one line said when they differ (<see cref="Said"/>). The window reads again and says
/// it only then; what it reads is <c>TaskForm.ReadLevel</c>'s, and the picture holds what that reads and no more.
/// </summary>
public static class OutsideChanges
{
    /// <summary>
    /// The picture of a scope now; null when its folder could not be read to the end (a share gone for a moment), so
    /// that a fault of reading is never taken for every file removed. A folder that is not there is an empty picture.
    /// </summary>
    public static LookPicture? Take(LookScope scope)
    {
        var entries = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        try
        {
            switch (scope.Kind)
            {
                case LookKind.List:
                    AddList(entries, scope.Folder, string.Empty);
                    break;
                case LookKind.Top:
                    AddTop(entries, scope.Folder);
                    break;
                default:
                    foreach (var path in scope.Files)
                    {
                        var file = new FileInfo(path);
                        if (file.Exists)
                        {
                            entries[path] = file.LastWriteTimeUtc;
                        }
                    }

                    break;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        return new LookPicture(entries);
    }

    /// <summary>What came, changed and went between <paramref name="before"/> and <paramref name="now"/>, counted by name.</summary>
    public static LookDifference Compare(LookPicture before, LookPicture now)
    {
        var added = 0;
        var changed = 0;
        foreach (var (name, time) in now.Entries)
        {
            if (!before.Entries.TryGetValue(name, out var was))
            {
                added++;
            }
            else if (was != time)
            {
                changed++;
            }
        }

        var removed = before.Entries.Keys.Count(name => !now.Entries.ContainsKey(name));
        return new LookDifference(added, changed, removed);
    }

    /// <summary>
    /// "List changed, 2 new", "List changed, 1 changed", "List changed, 1 removed", and together in that order, "List
    /// changed, 2 new, 1 changed, 1 removed"; a part whose count is zero is left out. Null when nothing differs.
    /// </summary>
    public static string? Said(LookDifference difference)
    {
        if (!difference.Any)
        {
            return null;
        }

        var parts = new List<string>();
        if (difference.New > 0)
        {
            parts.Add($"{difference.New} new");
        }

        if (difference.Changed > 0)
        {
            parts.Add($"{difference.Changed} changed");
        }

        if (difference.Removed > 0)
        {
            parts.Add($"{difference.Removed} removed");
        }

        return "List changed, " + string.Join(", ", parts);
    }

    /// <summary>
    /// A list's folder as <see cref="ItemFolder.Read"/> reads it: every file but its history (an item, its
    /// configuration, a damaged item, a file counted as not shown) and every folder in it (counted as not shown),
    /// hidden and dot entries left out. With <paramref name="listsInside"/> (the Archive, whose folders are the archived
    /// lists the top level reads and counts) each folder in it is read as a list too.
    /// </summary>
    private static void AddList(Dictionary<string, DateTime> entries, string folder, string prefix, bool listsInside = false)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        foreach (var entry in new DirectoryInfo(folder).EnumerateFileSystemInfos())
        {
            if (ItemFolder.Hidden(entry) || entry.Name.Equals(ItemHistory.FileName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (entry is DirectoryInfo directory)
            {
                var name = prefix + entry.Name + Path.DirectorySeparatorChar;
                entries[name] = DateTime.MinValue;
                if (listsInside)
                {
                    AddList(entries, directory.FullName, name);
                }
            }
            else
            {
                entries[prefix + entry.Name] = entry.LastWriteTimeUtc;
            }
        }
    }

    /// <summary>
    /// A top folder as the top level and the smart lists read it (<see cref="ItemFolder.ReadTop"/>,
    /// <see cref="ItemFolder.ReadAll"/>, the smart lists' files): its files but a <c>list.json</c>, each folder in it
    /// as a list, and the Archive with the archived lists in it.
    /// </summary>
    private static void AddTop(Dictionary<string, DateTime> entries, string top)
    {
        if (!Directory.Exists(top))
        {
            return;
        }

        foreach (var entry in new DirectoryInfo(top).EnumerateFileSystemInfos())
        {
            if (ItemFolder.Hidden(entry))
            {
                continue;
            }

            if (entry is DirectoryInfo directory)
            {
                var name = entry.Name + Path.DirectorySeparatorChar;
                entries[name] = DateTime.MinValue;
                AddList(entries, directory.FullName, name, listsInside: entry.Name.Equals(ItemFolder.ArchiveName, StringComparison.OrdinalIgnoreCase));
            }
            else if (!entry.Name.Equals(ItemDocument.ListFile, StringComparison.OrdinalIgnoreCase))
            {
                entries[entry.Name] = entry.LastWriteTimeUtc;
            }
        }
    }
}
