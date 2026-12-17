using System.IO.Compression;
using AxKit.Core;

namespace AxFile.Core;

/// <summary>
/// Zip files the window makes and opens (SPEC.md AF-4.12), through .NET's own <see cref="ZipFile"/>, no package: the
/// entries compressed into a new zip in their folder, and a zip extracted into a new folder next to it. Both pick a
/// name that is free, "name - 2.zip" (<see cref="FileOperations.FreeName"/>), rather than write over anything, and
/// both count their files for the operation's line in the status bar (AF-9.2) through the <c>progress</c> callback, called on the
/// caller's thread after each file with the files done and the total.
/// </summary>
public static class Archives
{
    public static bool IsZip(string path) => string.Equals(System.IO.Path.GetExtension(path), ".zip", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Compresses files and folders into a new zip in <paramref name="folder"/>, named after the one entry without
    /// its extension, or after the folder for several; a folder's contents go under its name, an empty folder as an
    /// entry of its own. The name is taken at once with an empty file, so that a second compress running meanwhile
    /// picks the next one (AF-4.5); the zip is written to a temporary name and moved over it. Returns the zip's path.
    /// </summary>
    public static string Compress(IReadOnlyList<string> sources, string folder, Action<int, int>? progress = null)
    {
        // In a run through axKit Tools every file and folder the zip would read is judged first, as a read of it is:
        // one refused refuses the whole, before anything is written.
        foreach (var read in sources.SelectMany(Reads))
        {
            if (ToolDoor.PathCheck(read) is { } refused)
            {
                throw new UnauthorizedAccessException(refused);
            }
        }

        var stem = sources.Count == 1 ? System.IO.Path.GetFileNameWithoutExtension(sources[0]) : AxKit.Core.PathName.Of(folder);
        var zip = ItemFiles.FreePath(folder, stem.Length == 0 ? "archive" : stem, ".zip");
        var temporary = zip + ".tmp";
        ToolDoor.WriteFile(zip, temporary);
        File.WriteAllBytes(zip, []); // Data written, user-files: an archive the user asked for, or its files.
        var total = sources.Sum(CountFiles);
        var done = 0;
        var written = false;
        try
        {
            using (var archive = ZipFile.Open(temporary, ZipArchiveMode.Create)) // Data written, user-files: an archive the user asked for, or its files.
            {
                foreach (var source in sources)
                {
                    Add(archive, source, System.IO.Path.GetFileName(System.IO.Path.TrimEndingDirectorySeparator(source)), () => progress?.Invoke(++done, total));
                }
            }

            File.Move(temporary, zip, overwrite: true); // Data written, user-files: an archive the user asked for, or its files.
            written = true;
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary); // Data written, user-files: an archive the user asked for, or its files.
            }

            if (!written && File.Exists(zip))
            {
                File.Delete(zip); // Data written, user-files: an archive the user asked for, or its files.
            }
        }

        return zip;
    }

    private static int CountFiles(string path) =>
        Directory.Exists(path) ? Directory.EnumerateFileSystemEntries(path).Where(child => !IsLink(child)).Sum(CountFiles) : 1;

    /// <summary>
    /// Every place a compress of the source reads, the source first, then each file and folder under it that
    /// <see cref="Add"/> reads (links inside left out, as there); asked only in a run through axKit Tools, where each is
    /// judged.
    /// </summary>
    private static IEnumerable<string> Reads(string source)
    {
        if (ToolScope.State == ToolRunState.Outside)
        {
            yield break;
        }

        yield return source;
        if (!Directory.Exists(source))
        {
            yield break;
        }

        foreach (var child in Directory.EnumerateFileSystemEntries(source).Where(child => !IsLink(child)))
        {
            foreach (var read in Reads(child))
            {
                yield return read;
            }
        }
    }

    /// <summary>
    /// A link or a junction inside a folder being compressed: left out, never followed, since it can lead anywhere,
    /// into the user's own private folders or to a share (security rule SR-75). A link the user chose itself is kept.
    /// </summary>
    private static bool IsLink(string path) => (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;

    private static void Add(ZipArchive archive, string path, string name, Action fileDone)
    {
        if (!Directory.Exists(path))
        {
            archive.CreateEntryFromFile(path, name, CompressionLevel.Optimal); // Data written, user-files: an archive the user asked for, or its files.
            fileDone();
            return;
        }

        var any = false;
        // Security rule SR-75: A link inside a folder being compressed is left out of the zip.
        foreach (var child in Directory.EnumerateFileSystemEntries(path).Where(child => !IsLink(child)))
        {
            Add(archive, child, name + "/" + System.IO.Path.GetFileName(child), fileDone);
            any = true;
        }

        if (!any)
        {
            archive.CreateEntry(name + "/");
        }
    }

    /// <summary>
    /// Extracts a zip into a new folder in <paramref name="folder"/> named after the zip, "name - 2" when taken, so
    /// that nothing is written over; an entry that would land outside the folder is refused. Returns the folder's
    /// path.
    /// </summary>
    public static string Extract(string zip, string folder, Action<int, int>? progress = null)
    {
        var stem = System.IO.Path.GetFileNameWithoutExtension(zip);
        var target = ItemFiles.FreePath(folder, stem.Length == 0 ? "archive" : stem, string.Empty);
        if (ToolDoor.PathCheck(zip) is { } refusedZip)
        {
            throw new UnauthorizedAccessException(refusedZip);
        }

        using var archive = ZipFile.OpenRead(zip);
        var root = System.IO.Path.GetFullPath(target + System.IO.Path.DirectorySeparatorChar);
        var destinations = new List<string>();
        foreach (var entry in archive.Entries)
        {
            var destination = System.IO.Path.GetFullPath(System.IO.Path.Combine(target, entry.FullName.Replace('/', System.IO.Path.DirectorySeparatorChar)));
            // Security rule SR-76: axFile's Extract refuses a zip whose entry would land outside the new folder.
            if (!destination.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            {
                throw new IOException($"{entry.FullName} would land outside the folder");
            }

            destinations.Add(destination);
        }

        // Where every entry lands is judged before anything is written: a zip's .git\config, .claude\settings.json,
        // CLAUDE.md or .mcp.json is never planted by a run through axKit Tools.
        ToolDoor.WriteFile(target, destinations);
        var total = archive.Entries.Count(entry => !IsFolderEntry(entry));
        var done = 0;
        var zone = DownloadMark(zip);
        Directory.CreateDirectory(target); // Data written, user-files: an archive the user asked for, or its files.
        for (var i = 0; i < destinations.Count; i++)
        {
            var entry = archive.Entries[i];
            var destination = destinations[i];
            if (IsFolderEntry(entry))
            {
                Directory.CreateDirectory(destination); // Data written, user-files: an archive the user asked for, or its files.
                continue;
            }

            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(destination)!); // Data written, user-files: an archive the user asked for, or its files.
            entry.ExtractToFile(destination, overwrite: false); // Data written, user-files: an archive the user asked for, or its files.
            if (zone is not null)
            {
                MarkAsDownloaded(destination, zone);
            }

            progress?.Invoke(++done, total);
        }

        return target;
    }

    /// <summary>
    /// The zip's mark of the web (its <c>Zone.Identifier</c> stream), which Windows puts on a downloaded file; null
    /// when there is none or the drive keeps no such streams. Each extracted file gets it too, as File Explorer does,
    /// so that SmartScreen and Office's Protected View still warn about a file that came from the internet (security
    /// rule SR-74).
    /// </summary>
    public static string? DownloadMark(string path)
    {
        try
        {
            var mark = path + ":Zone.Identifier";
            return File.Exists(mark) ? File.ReadAllText(mark) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return null;
        }
    }

    private static void MarkAsDownloaded(string path, string zone)
    {
        try
        {
            // Security rule SR-74: Files taken out of a downloaded zip keep the zip's mark of the web.
            // The file's own path: its stream is a part of it (ToolDoor judges a stream's spelling as a place of its own).
            ToolDoor.WriteFile(path);
            File.WriteAllText(path + ":Zone.Identifier", zone); // Data written, user-files: an archive the user asked for, or its files.
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            // A drive without streams (FAT, a share that refuses them): the file stays unmarked, as Explorer leaves it.
        }
    }

    /// <summary>A folder entry ends in a slash; older Windows tools wrote a backslash.</summary>
    private static bool IsFolderEntry(ZipArchiveEntry entry) => entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\');
}
