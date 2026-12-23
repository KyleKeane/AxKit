using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using AxKit.Core;

namespace AxFile.Core;

/// <summary>
/// The operations (SPEC.md AF-4): a new folder, a rename, a delete to the Recycle Bin, a copy or a move into a
/// folder with the free names chosen first ("name - 2"), and the check of a typed name. The delete, the copy and the
/// move are the shell's own operations, with undo allowed and no window of theirs, run on a thread of their own since
/// the shell wants a single-threaded apartment. Each throws, or answers with a message, and the window turns that into
/// one announcement, "Failed: …" (AF-4.5).
/// </summary>
public static class FileOperations
{
    /// <summary>Why a typed name cannot be used, or null when it can (AF-4.1, AF-4.2).</summary>
    public static string? CheckName(string name)
    {
        if (name.Trim().Length == 0)
        {
            return "Type a name";
        }

        if (name is "." or "..")
        {
            return "That name is not allowed";
        }

        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return "A name cannot contain \\ / : * ? \" < > |";
        }

        return null;
    }

    /// <summary>
    /// The name among <paramref name="names"/> that reads the same as <paramref name="name"/> without being the same
    /// name (AF-4.2): the two differ only in case, in a trailing or doubled space, in the kind of space, in an
    /// invisible character (a zero-width space, a joiner, a mark), or in an accent written as one or two characters.
    /// Windows keeps both as two files; a screen reader hears one name twice. Null when none does.
    /// </summary>
    public static string? Lookalike(string name, IEnumerable<string> names)
    {
        var key = ReadingKey(name);
        return names.FirstOrDefault(other => !string.Equals(other, name.Trim(), StringComparison.OrdinalIgnoreCase) && ReadingKey(other) == key);
    }

    /// <summary>
    /// How a name is heard: upper-cased, an accent written as a second character joined to its letter (the program
    /// runs without the globalization data, so <see cref="Accents"/> composes the European letters), every kind of
    /// white space one space, invisible characters dropped, trimmed.
    /// </summary>
    private static string ReadingKey(string name)
    {
        var text = new StringBuilder(name.Length);
        var space = false;
        foreach (var c in name)
        {
            if (char.IsWhiteSpace(c))
            {
                space = true;
                continue;
            }

            var category = char.GetUnicodeCategory(c);
            if (category == UnicodeCategory.NonSpacingMark && text.Length > 0 && Accents.Compose(text[^1], c) is { } composed)
            {
                text[^1] = composed;
                continue;
            }

            if (category is UnicodeCategory.Format or UnicodeCategory.Control or UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark)
            {
                continue;
            }

            if (space && text.Length > 0)
            {
                text.Append(' ');
            }

            space = false;
            text.Append(char.ToUpperInvariant(c));
        }

        return text.ToString();
    }

    /// <summary>Makes the folder inside <paramref name="folder"/> and returns its path; a name already taken is an error.</summary>
    public static string CreateFolder(string folder, string name)
    {
        var path = Path.Combine(folder, name.Trim());
        ToolDoor.WriteFile(path);
        if (Directory.Exists(path) || File.Exists(path))
        {
            throw new IOException($"There is already an entry named {name.Trim()}");
        }

        Directory.CreateDirectory(path); // Data written, user-files: the user's own files, at the user's command.
        return path;
    }

    /// <summary>
    /// Makes an empty file in <paramref name="folder"/>, "New file.txt", or "New file - 2.txt" when that is taken
    /// (AF-4.1), with <paramref name="extension"/> in place of ".txt" for another kind (".md", ".json"), and returns its path.
    /// </summary>
    public static string CreateFile(string folder, string extension = ".txt")
    {
        var path = ItemFiles.FreePath(folder, "New file", extension);
        ToolDoor.WriteFile(path);
        File.WriteAllBytes(path, []); // Data written, user-files: the user's own files, at the user's command.
        return path;
    }

    /// <summary>Renames the file or folder at <paramref name="path"/> inside its folder and returns the new path; a name already taken is an error, a changed case is a rename.</summary>
    public static string Rename(string path, string newName)
    {
        newName = newName.Trim();
        var folder = Path.GetDirectoryName(path) ?? throw new IOException("The entry has no folder");
        var target = Path.Combine(folder, newName);
        ToolDoor.WriteFile(path, target);
        var sameName = string.Equals(Path.GetFileName(path), newName, StringComparison.Ordinal);
        if (sameName)
        {
            return path;
        }

        var caseOnly = string.Equals(Path.GetFileName(path), newName, StringComparison.OrdinalIgnoreCase);
        if (!caseOnly && (Directory.Exists(target) || File.Exists(target)))
        {
            throw new IOException($"There is already an entry named {newName}");
        }

        if (Directory.Exists(path))
        {
            Directory.Move(path, target); // Data written, user-files: the user's own files, at the user's command.
        }
        else
        {
            File.Move(path, target); // Data written, user-files: the user's own files, at the user's command.
        }

        return target;
    }

    /// <summary>
    /// Sends files and folders to the Recycle Bin (AF-4.3), so that they can come back, in one operation. Null when it
    /// succeeded, the reason otherwise. Where the bin cannot take an entry (the drive has none, the entry is too large
    /// for it, its names too long) the shell deletes it for good and says nothing of it: the caller asks first in the
    /// words of what it can tell (<see cref="RecycleBin.Where"/>) and looks in the bin afterwards
    /// (<see cref="DeleteAndLookAsync"/>).
    /// </summary>
    public static Task<string?> DeleteToRecycleBinAsync(IReadOnlyList<string> paths) =>
        RunShellOperationAsync(FO_DELETE, paths, null, "The deletion");

    /// <summary>
    /// What a delete through the shell ended with (AF-4.3): the reason when the shell refused it; otherwise the
    /// entries the Recycle Bin holds from this delete (<paramref name="InBin"/>; empty where the drive has no bin and
    /// nothing was looked for), or null when the bin could not be read.
    /// </summary>
    public sealed record DeleteDone(string? Failed, IReadOnlyList<string>? InBin);

    /// <summary>
    /// How far before the delete's start and after its end a record's time still counts as this delete's, in FILETIME
    /// units (two seconds): a margin for the clock read on either side of the shell's call. A deletion of the same
    /// path inside it could be taken for this one.
    /// </summary>
    private const long RecordSlack = 2 * TimeSpan.TicksPerSecond;

    /// <summary>
    /// Deletes the entries through the shell (<see cref="DeleteToRecycleBinAsync"/>), then, on a drive with a
    /// Recycle Bin (<paramref name="driveHasBin"/>), asks <paramref name="lookInBin"/> which of them the bin holds from
    /// a deletion between this one's start and its end, each with <see cref="RecordSlack"/> (its second and third
    /// arguments, FILETIMEs in UTC), on a single-threaded apartment thread of its own as the shell wants (the window
    /// gives the shell's own search of the bin, <c>Shell.InRecycleBin</c>; a test its own). A look that throws (the
    /// shell's COM objects: <see cref="ExternalException"/>, which <see cref="COMException"/> is; a cast of a shell
    /// object: <see cref="InvalidCastException"/>; a record's file: <see cref="IOException"/>,
    /// <see cref="UnauthorizedAccessException"/>) is a bin that could not be read: the delete was made, and is never
    /// said failed. So what is said after a delete is what happened, whatever was told before it.
    /// </summary>
    public static async Task<DeleteDone> DeleteAndLookAsync(IReadOnlyList<string> paths, bool driveHasBin, Func<IReadOnlyList<string>, long, long, IReadOnlyList<string>?> lookInBin)
    {
        var from = DateTime.UtcNow.ToFileTimeUtc() - RecordSlack;
        if (await DeleteToRecycleBinAsync(paths) is { } reason)
        {
            return new DeleteDone(reason, null);
        }

        var to = DateTime.UtcNow.ToFileTimeUtc() + RecordSlack;
        if (!driveHasBin)
        {
            return new DeleteDone(null, []);
        }

        try
        {
            return new DeleteDone(null, await OnShellThreadAsync(() => lookInBin(paths, from, to)));
        }
        catch (Exception ex) when (ex is ExternalException or InvalidCastException or IOException or UnauthorizedAccessException)
        {
            return new DeleteDone(null, null);
        }
    }

    /// <summary>
    /// What is said after a delete and what Ctrl+Z may bring back (AF-4.3): the line, the entries the step holds
    /// (empty: no step), and how many the bin holds (null: it could not be read).
    /// </summary>
    public sealed record DeleteSaid(string Line, IReadOnlyList<string> Step, int? InBin);

    /// <summary>
    /// The line and the step after a delete of <paramref name="paths"/>, said as <paramref name="what"/> (AF-4.3), from
    /// what the look in the bin found (<paramref name="found"/>, null: the bin could not be read) and whether the drive
    /// has a bin: without one, "Deleted notes for good" and no step; otherwise <see cref="DeletedLine"/>, and a step
    /// holding only the entries the bin holds; none when it holds none or could not be read.
    /// </summary>
    public static DeleteSaid AfterDelete(string what, IReadOnlyList<string> paths, IReadOnlyList<string>? found, bool driveHasBin)
    {
        if (!driveHasBin)
        {
            return new DeleteSaid($"Deleted {what} for good", [], 0);
        }

        if (found is null)
        {
            return new DeleteSaid(DeletedLine(what, paths.Count, null), [], null);
        }

        var held = new HashSet<string>(found, StringComparer.OrdinalIgnoreCase);
        IReadOnlyList<string> step = [.. paths.Where(held.Contains)];
        return new DeleteSaid(DeletedLine(what, paths.Count, step.Count), step, step.Count);
    }

    /// <summary>Whether Cancel is the default answer of the question before a delete (AF-4.3): for every answer but the Recycle Bin's.</summary>
    public static bool CancelIsDefault(DeleteGoes goes) => goes != DeleteGoes.ToRecycleBin;

    /// <summary>
    /// The line after a delete on a drive with a Recycle Bin (AF-4.3), from how many entries were deleted and how
    /// many of them the bin holds (null: the bin could not be read): "Deleted notes" when the bin holds them all;
    /// "Deleted notes for good: it did not go to the Recycle Bin" when it holds none; "Deleted 3 items, 1 of them for
    /// good: it did not go to the Recycle Bin" when it holds some; "Deleted notes, perhaps for good: the Recycle Bin
    /// could not be read".
    /// </summary>
    public static string DeletedLine(string what, int deleted, int? inBin) => inBin switch
    {
        null => $"Deleted {what}, perhaps for good: the Recycle Bin could not be read",
        var all when all >= deleted => $"Deleted {what}",
        0 => deleted == 1 ? $"Deleted {what} for good: it did not go to the Recycle Bin" : $"Deleted {what} for good: they did not go to the Recycle Bin",
        var some => $"Deleted {what}, {deleted - some} of them for good: " + (deleted - some == 1 ? "it did not go to the Recycle Bin" : "they did not go to the Recycle Bin"),
    };

    /// <summary>
    /// What a command on entries names them by, in its sentences and its line in the window's history (AF-4, AF-9.2):
    /// the one name, "notes.md", or the count, "3 items". The names are the entries' as they are said (a drive's
    /// "Local Disk (C:)"), or the file names of the paths.
    /// </summary>
    public static string What(IReadOnlyList<string> names) => names.Count == 1 ? names[0] : $"{names.Count} items";

    /// <summary>The first of these entries that is not there any more, or null (AF-4.3): asked before the delete's question, off the UI thread.</summary>
    public static string? FirstGone(IReadOnlyList<string> paths) => paths.FirstOrDefault(path => !File.Exists(path) && !Directory.Exists(path));

    /// <summary>
    /// The title of the question before a delete (AF-4.3): "Delete notes?" where it goes to the Recycle Bin, "Delete
    /// notes for good?" where it cannot (no bin, too large), "Delete notes, perhaps for good?" where it is not known.
    /// </summary>
    public static string DeleteTitle(DeleteGoes goes, string what) => goes switch
    {
        DeleteGoes.ToRecycleBin => $"Delete {what}?",
        DeleteGoes.NotKnownToFit => $"Delete {what}, perhaps for good?",
        _ => $"Delete {what} for good?",
    };

    /// <summary>
    /// What the question before a delete says of where the entries go (AF-4.3), one sentence for each answer of
    /// <see cref="RecycleBin.Where"/>: to the Recycle Bin; deleted for good, after a clause that says why (the drive
    /// has no Recycle Bin, too large for it); or, where it is not known, that the bin may not take them, naming no
    /// cause and claiming nothing more.
    /// </summary>
    public static string DeleteText(DeleteGoes goes, bool several, bool anyFolder)
    {
        if (goes == DeleteGoes.NotKnownToFit)
        {
            return (several, anyFolder) switch
            {
                (true, true) => "The Recycle Bin may not take them: they may be deleted for good, the folders with everything in them, and then cannot be brought back.",
                (true, false) => "The Recycle Bin may not take them: they may be deleted for good and then cannot be brought back.",
                (false, true) => "The Recycle Bin may not take it: it may be deleted for good with everything in it and then cannot be brought back.",
                (false, false) => "The Recycle Bin may not take it: it may be deleted for good and then cannot be brought back.",
            };
        }

        var why = goes switch
        {
            DeleteGoes.ToRecycleBin => null,
            DeleteGoes.NoRecycleBin => "This drive has no Recycle Bin",
            _ => "Too large for the Recycle Bin",
        };
        return (why, several, anyFolder) switch
        {
            (null, true, true) => "They go to the Recycle Bin, the folders with everything in them.",
            (null, true, false) => "They go to the Recycle Bin.",
            (null, false, true) => "It goes to the Recycle Bin with everything in it.",
            (null, false, false) => "It goes to the Recycle Bin.",
            (_, true, true) => $"{why}: they are deleted for good, the folders with everything in them, and cannot be brought back.",
            (_, true, false) => $"{why}: they are deleted for good and cannot be brought back.",
            (_, false, true) => $"{why}: it is deleted for good with everything in it and cannot be brought back.",
            (_, false, false) => $"{why}: it is deleted for good and cannot be brought back.",
        };
    }

    /// <summary>
    /// Where each source lands when copied or moved into <paramref name="folder"/> (AF-4.8): under its own name, or
    /// "name - 2" when that is taken by the folder, by an earlier source, or by <paramref name="reserved"/>, the
    /// paths an operation still running is writing (AF-4.5), so that two pastes at once never meet.
    /// </summary>
    public static IReadOnlyList<string> Destinations(IReadOnlyList<string> sources, string folder, IEnumerable<string>? reserved = null)
    {
        var taken = new List<string>(reserved ?? []);
        var destinations = new List<string>();
        foreach (var source in sources)
        {
            var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(source));
            var isFolder = Directory.Exists(source);
            var path = Path.Combine(folder, name);
            if (File.Exists(path) || Directory.Exists(path) || taken.Contains(path, StringComparer.OrdinalIgnoreCase))
            {
                path = isFolder
                    ? ItemFiles.FreePath(folder, name, string.Empty, taken: taken)
                    : ItemFiles.FreePath(folder, Path.GetFileNameWithoutExtension(name), Path.GetExtension(name), taken: taken);
            }

            destinations.Add(path);
            taken.Add(path);
        }

        return destinations;
    }

    /// <summary>
    /// Whether <paramref name="target"/> is a name directly in <paramref name="folder"/> (AF-4.13): Move to folder makes
    /// a new folder only there. In a drive's root too, whose path ends in a backslash, and whatever the case.
    /// </summary>
    public static bool InFolder(string target, string folder) =>
        string.Equals(Path.TrimEndingDirectorySeparator(Path.GetDirectoryName(target) ?? string.Empty), Path.TrimEndingDirectorySeparator(folder), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Whether every source is in <paramref name="folder"/> already (AF-4.13): a move into the folder the entries
    /// are in changes nothing but their names ("name - 2"), so the window refuses it, "Already in this folder".
    /// Both sides as whole paths, case and a backslash at the end not minded.
    /// </summary>
    public static bool AlreadyIn(IReadOnlyList<string> sources, string folder)
    {
        var into = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        return sources.Count > 0 && sources.All(source =>
            Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(source))) is { } parent
            && string.Equals(Path.TrimEndingDirectorySeparator(parent), into, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Copies, or moves, files and folders to <paramref name="destinations"/>, one per source, from
    /// <see cref="Destinations"/> (AF-4.8), the shell's way, so that the move or copy can be undone from File
    /// Explorer. Null when it succeeded, the reason otherwise.
    /// </summary>
    public static Task<string?> CopyOrMoveAsync(IReadOnlyList<string> sources, IReadOnlyList<string> destinations, bool move) =>
        RunShellOperationAsync(move ? FO_MOVE : FO_COPY, sources, destinations, move ? "The move" : "The copy");

    /// <summary>
    /// Why an operation cannot be taken back now (AF-4.14), or null when it can: an entry it made or moved is gone or
    /// renamed since ("Not undone: <name> has changed"), a new folder or file has been filled meanwhile, or the place
    /// an entry would go back to is taken.
    /// </summary>
    public static string? CheckUndo(Operation operation)
    {
        for (var i = 0; i < operation.After.Count; i++)
        {
            var path = operation.After[i];
            if (!Exists(path))
            {
                return $"Not undone: {Path.GetFileName(path)} has changed";
            }

            // What the undo would remove (a copy, a zip, an extracted folder) is removed only as the operation left
            // it: its size and write time are compared, a folder's all the way down, so that a copy edited since never
            // goes to the Recycle Bin with the edit.
            if (operation.UndoRemoves && operation.Made is { } made && i < made.Count && EntryStamp.Of(path) != made[i])
            {
                return $"Not undone: {Path.GetFileName(path)} has changed";
            }
        }

        switch (operation.Kind)
        {
            case OperationKind.NewFolder when !Directory.Exists(operation.After[0]):
            case OperationKind.NewFile when !File.Exists(operation.After[0]):
                // A folder where the file was, or a file where the folder was: not what the operation made.
                return $"Not undone: {Path.GetFileName(operation.After[0])} has changed";
            case OperationKind.NewFolder when Directory.EnumerateFileSystemEntries(operation.After[0]).Any():
                return $"Not undone: {Path.GetFileName(operation.After[0])} has files now";
            case OperationKind.NewFile when new FileInfo(operation.After[0]).Length > 0:
                return $"Not undone: {Path.GetFileName(operation.After[0])} has content now";
            case OperationKind.Rename when string.Equals(operation.Before[0], operation.After[0], StringComparison.OrdinalIgnoreCase):
                // A change of case only: the old name is the same file, not a taken place.
                break;
            case OperationKind.Rename or OperationKind.Move or OperationKind.Delete:
                foreach (var path in operation.Before)
                {
                    if (Exists(path))
                    {
                        return $"Not undone: {Path.GetFileName(path)} is already here";
                    }
                }

                break;
        }

        return null;
    }

    private static bool Exists(string path) => File.Exists(path) || Directory.Exists(path);

    /// <summary>
    /// The operation taken back (AF-4.14): a rename renamed back; a new folder or file, still empty, deleted; a move
    /// moved back, the folder it made removed when empty again. The window does the other two kinds: a delete is the
    /// shell's own Restore on the Recycle Bin's item; what a paste that copied, a compress or an extract made is
    /// deleted through the shell with a look in the bin afterwards (<see cref="DeleteAndLookAsync"/>), so that the
    /// undo's words say where it went. The reason when it fails, null when done.
    /// </summary>
    public static async Task<string?> UndoAsync(Operation operation)
    {
        try
        {
            // Every path the undo changes, before and after, and the folder a move made.
            ToolDoor.WriteFile(operation.Folder, [.. operation.Before, .. operation.After, .. operation.MadeFolder is { } madeFolder ? [madeFolder] : Array.Empty<string>()]);
            switch (operation.Kind)
            {
                case OperationKind.Rename:
                    await Task.Run(() => Rename(operation.After[0], Path.GetFileName(operation.Before[0])));
                    return null;
                case OperationKind.NewFolder:
                    await Task.Run(() => Directory.Delete(operation.After[0])); // Data written, user-files: the user's own files, at the user's command.
                    return null;
                case OperationKind.NewFile:
                    await Task.Run(() => File.Delete(operation.After[0])); // Data written, user-files: the user's own files, at the user's command.
                    return null;
                case OperationKind.Move:
                    if (await CopyOrMoveAsync(operation.After, operation.Before, move: true) is { } reason)
                    {
                        return reason;
                    }

                    if (operation.MadeFolder is { } made && Directory.Exists(made) && !Directory.EnumerateFileSystemEntries(made).Any())
                    {
                        await Task.Run(() => Directory.Delete(made)); // Data written, user-files: the user's own files, at the user's command.
                    }

                    return null;
                case OperationKind.Copy or OperationKind.Compress or OperationKind.Extract:
                    throw new InvalidOperationException("What an operation made is removed through DeleteAndLookAsync, never UndoAsync");
                default:
                    throw new InvalidOperationException("A delete is undone through the Recycle Bin's Restore (Shell.Undelete), never UndoAsync");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Message(ex);
        }
    }

    /// <summary>
    /// Windows' "being used by another process" (AF-4.5), said with what it means here: a folder that is some
    /// process's current directory (a terminal or an app started in it, axTerminal or axChatCloud opened on it) cannot be
    /// renamed or moved while that process runs, nor a file that a program holds open.
    /// </summary>
    public const string InUse = "In use by another program: a terminal or an app runs in it, or the file is open";

    /// <summary>Windows' "access denied" from a move of a folder with an open file inside it, which is what it most often is here.</summary>
    public const string AccessDenied = "Access denied: a file inside is open in another program, or Windows protects the place";

    private const int SharingViolation = unchecked((int)0x80070020);
    private const int LockViolation = unchecked((int)0x80070021);
    private const int AccessDeniedCode = unchecked((int)0x80070005);

    /// <summary>One line for the user from what the file system threw.</summary>
    public static string Message(Exception exception) => exception switch
    {
        // A door's refusal (AxKit.Core/ToolDoor) is said in its own words.
        UnauthorizedAccessException { Message: var refused } when refused.StartsWith("Not done: ", StringComparison.Ordinal) => refused,
        UnauthorizedAccessException => "Access denied",
        DirectoryNotFoundException => "The folder is gone",
        FileNotFoundException => "The file is gone",
        IOException { HResult: SharingViolation or LockViolation } => InUse,
        IOException { HResult: AccessDeniedCode } => AccessDenied,
        _ => exception.Message.Replace("\r\n", " ").Replace('\n', ' ').Trim(),
    };

    /// <summary>
    /// A test's own delete in place of the shell's, asked after the door has passed, so that a test carries a delete out
    /// without the user's Recycle Bin: the paths, and the reason or null. Null in the program. What the bin then holds
    /// is the test's own word too: the look <see cref="DeleteAndLookAsync"/> is given.
    /// </summary>
    public static Func<IReadOnlyList<string>, string?>? DeleteInTests { get; set; }

    private static Task<string?> RunShellOperationAsync(uint function, IReadOnlyList<string> sources, IReadOnlyList<string>? destinations, string what) =>
        OnShellThreadAsync(() => RunShellOperation(function, sources, destinations, what));

    /// <summary>Runs shell work that wants a single-threaded apartment on a thread of its own, off the window's thread: what it gives back (a reason or null, the entries found in the bin).</summary>
    public static Task<T> OnShellThreadAsync<T>(Func<T> work)
    {
        var done = new TaskCompletionSource<T>();
        var thread = new Thread(() =>
        {
            try
            {
                done.SetResult(work());
            }
            catch (Exception ex)
            {
                // The thread's exception goes to the awaiting task, as Task.Run would hand it on.
                done.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        return done.Task;
    }

    private static string? RunShellOperation(uint function, IReadOnlyList<string> sources, IReadOnlyList<string>? destinations, string what)
    {
        if (sources.Count == 0)
        {
            return null;
        }

        // The shell's copy, move and delete write files: a run through axKit Tools the user was not asked about is
        // refused, and any run through the tools that would touch axKit's own folders (its settings), on either side (ToolDoor).
        if (ToolDoor.WriteCheck(sources[0], [.. sources, .. destinations ?? []]) is { } refused)
        {
            return refused;
        }

        if (function == FO_DELETE && DeleteInTests is { } delete)
        {
            return delete(sources);
        }

        var flags = FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT | FOF_NOERRORUI;
        if (destinations is not null)
        {
            // One destination path per source, chosen free beforehand, so that nothing is written over or asked.
            flags |= FOF_MULTIDESTFILES | FOF_NOCONFIRMMKDIR;
        }

        var operation = new SHFILEOPSTRUCT
        {
            wFunc = function,
            // Each list of paths ends in a second null; the marshaller adds the first.
            pFrom = string.Join("\0", sources) + "\0",
            pTo = destinations is null ? null : string.Join("\0", destinations) + "\0",
            fFlags = (ushort)flags,
        };
        var code = SHFileOperationW(ref operation); // Data written, user-files: the user's own files, at the user's command.
        if (code == 0)
        {
            return operation.fAnyOperationsAborted ? $"{what} was interrupted" : null;
        }

        return ShellMessage(code, what);
    }

    /// <summary>The shell's own codes for a file operation, and Windows' message for the rest.</summary>
    public static string ShellMessage(int code, string what) => code switch
    {
        0x20 or 0x21 => InUse,
        0x71 => "The source and the destination are the same",
        0x74 => $"{what} of a drive's root is not allowed",
        0x75 => $"{what} was cancelled",
        0x76 => "A folder cannot go inside itself",
        0x78 => "Access denied",
        0x7C => "The path is not valid",
        0x7E or 0x80 => "A file and a folder of that name are in the way",
        0x81 => "The name is too long",
        0x402 => $"{what} failed",
        < 0x71 => new System.ComponentModel.Win32Exception(code).Message,
        _ => $"{what} failed (code {code:X})",
    };

    private const uint FO_MOVE = 1;
    private const uint FO_COPY = 2;
    private const uint FO_DELETE = 3;
    private const ushort FOF_MULTIDESTFILES = 0x0001;
    private const ushort FOF_SILENT = 0x0004;
    private const ushort FOF_NOCONFIRMATION = 0x0010;
    private const ushort FOF_ALLOWUNDO = 0x0040;
    private const ushort FOF_NOCONFIRMMKDIR = 0x0200;
    private const ushort FOF_NOERRORUI = 0x0400;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEOPSTRUCT
    {
        public nint hwnd;
        public uint wFunc;
        public string pFrom;
        public string? pTo;
        public ushort fFlags;
        [MarshalAs(UnmanagedType.Bool)]
        public bool fAnyOperationsAborted;
        public nint hNameMappings;
        public string? lpszProgressTitle;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperationW(ref SHFILEOPSTRUCT operation);
}
