using System.Text;

namespace AxKit.Core;

/// <summary>
/// A file written whole or not at all (bundle SPEC AX-5.7): the bytes go to a temporary file of its own name beside
/// the target, flushed to the disk, which then takes the target's place (Windows' replace: two renames). Every file
/// the user or the app depends on is written this way: a document an editor saves, an axTask item, a settings file,
/// the theme, a report, a key. A file made new for the user to fill (an export, a template) need not be.
/// A write into the temporary file that fails, whatever its cause, fails the save with the target as it was. Where
/// the temporary file cannot be made, flushed or closed, or put in place, the file is written in place, which
/// empties it first: so that write is made only where Windows says the folder has room for the bytes, and never
/// after a failure for lack of room; otherwise the save fails with the target as it was. Accepted: a save that would
/// have fitted in the old file's own room fails on a full disk all the same, and a write in place that fails half
/// way for another fault (a lost connection, which most often shows at the flush or the close) cuts the file. Where
/// the old file is gone and the new one is whole beside it, the new one is moved into its place once more, or kept
/// and named; a crash between the replace's two renames leaves the same state, and nothing looks for it. A save that
/// fails names the file saved, never the temporary one, but for that new one kept and named.
/// </summary>
public static class SafeFile
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>The text as UTF-8 without a byte order mark.</summary>
    public static void WriteAllText(string path, string text) => WriteAllBytes(path, Utf8.GetBytes(text));

    public static void WriteAllText(string path, string text, Encoding encoding) =>
        WriteAllBytes(path, [.. encoding.GetPreamble(), .. encoding.GetBytes(text)]);

    /// <summary>The bytes written whole or not at all, through the file door first (<see cref="ToolDoor.WriteFile(string)"/>): in a run through axKit Tools the user was not asked about, nothing is written and the refusal is thrown as <see cref="UnauthorizedAccessException"/>.</summary>
    public static void WriteAllBytes(string path, byte[] bytes)
    {
        ToolDoor.WriteFile(path);
        Write(path, bytes);
    }

    /// <summary>
    /// The text written as <see cref="WriteAllText(string, string)"/> writes it, through the door of a file axKit writes
    /// for itself at a place it chose (<see cref="ToolDoor.WriteOwnFile"/>): axChatLocal's models' preset in the settings
    /// folder, made from the user's own choices at each start of the server, which a run the user allowed may start. Never
    /// a path a tool named; <c>ToolDoorTests</c> holds the list of callers.
    /// </summary>
    public static void WriteOwnText(string path, string text)
    {
        ToolDoor.WriteOwnFile(path);
        Write(path, Utf8.GetBytes(text));
    }

    /// <summary>
    /// The text written as <see cref="WriteAllText(string, string)"/> writes it, past the file door: for the writes of
    /// <see cref="ToolDoor.Exceptions"/> (an item's edit, which Ctrl+Z undoes; the window's place), each caller named
    /// there with its reason, and AI help's guides in Claude's working folder, judged in <c>ToolDoorTests</c> (the
    /// program door holds the question they serve); <c>ToolDoorTests</c> holds the list of callers.
    /// </summary>
    public static void WritePastDoor(string path, string text) => Write(path, Utf8.GetBytes(text));

    /// <summary>The bytes written as <see cref="WriteAllBytes"/> writes them, past the file door, for the same callers as <see cref="WritePastDoor(string, string)"/>.</summary>
    public static void WritePastDoor(string path, byte[] bytes) => Write(path, bytes);

    private static void Write(string path, byte[] bytes)
    {
        var full = Path.GetFullPath(path);
        // Beside the target, so that the last step is a rename on one volume; a name of its own, so that two windows
        // saving the same file (the recently closed list, the settings of axKit Tools) never write one temporary file.
        var temporary = $"{full}.{Guid.NewGuid():N}.tmp";
        var existed = File.Exists(full);
        var stage = Stage.Make;
        try
        {
            // No buffer of the stream's own: the bytes reach the file in Write, so that a write that fails is told
            // from a flush that fails.
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 0))
            {
                stage = Stage.Fill;
                stream.Write(bytes);
                stage = Stage.Flush;
                // On the disk before the rename: the old file is given up only for a new one that is really there.
                stream.Flush(flushToDisk: true);
            }

            stage = Stage.Swap;
            (PutInPlaceInTests ?? PutInPlace)(temporary, full);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (stage == Stage.Swap && existed && !File.Exists(full) && File.Exists(temporary))
            {
                // The old file is gone and the new one is whole beside its place (what Windows' error 1176 leaves):
                // the new one is moved there once more, and kept, its name in the error, if that fails too.
                MoveOnceMore(temporary, full);
                return;
            }

            TryDelete(temporary);
            // A failure that is the save's refusal names the file the user saves, never the temporary one.
            var told = OfTarget(ex, temporary, full);
            if (stage == Stage.Fill)
            {
                // The bytes did not go into the temporary file: a write in place on the same medium would cut the target.
                if (told is not null)
                {
                    throw told;
                }

                throw;
            }

            // The temporary file could not be made (a folder that takes no new file, a name too long for the
            // temporary file's ending), not flushed, or not put in place (another program holds the target open in a
            // way that lets it be written but not replaced): the file is written in place, so that no save a plain
            // write can do fails; but only where the bytes have room (MayWriteInPlace), since a write in place empties
            // the target first. A target that cannot be written at all throws here.
            var free = FreeRoom(FreeRoomPath(full));
            if (!MayWriteInPlace(ex, free, bytes.Length))
            {
                if (!LackOfRoom(ex) && free is { } room && room < bytes.Length)
                {
                    // Windows' own words for error 112, in the language Windows speaks.
                    throw new IOException(new System.ComponentModel.Win32Exception(ErrorDiskFull).Message, DiskFull);
                }

                if (told is not null)
                {
                    throw told;
                }

                throw;
            }

            File.WriteAllBytes(full, bytes);
        }
    }

    /// <summary>How far a safe write got, for what its failure allows: the temporary file made, filled, flushed, put in place.</summary>
    private enum Stage
    {
        Make,
        Fill,
        Flush,
        Swap,
    }

    /// <summary>
    /// Whether the write in place may be made after <paramref name="failure"/> of the safe write: never after a failure
    /// for lack of room (the disk full, the account's quota spent: the same lack would cut the target), never when
    /// Windows cannot say how much room the folder has (<paramref name="freeRoom"/> null), and never when it has less
    /// than <paramref name="needed"/> bytes.
    /// </summary>
    internal static bool MayWriteInPlace(Exception failure, long? freeRoom, long needed) =>
        !LackOfRoom(failure) && freeRoom is { } free && free >= needed;

    /// <summary>
    /// A failure of the temporary file told of the target: Windows' own sentence with the target's path where it names
    /// the temporary file, of the same kind (a file or a folder not found, a path too long, access refused, else an
    /// <see cref="IOException"/> with the failure's HRESULT); null when the sentence does not name the temporary file.
    /// </summary>
    internal static Exception? OfTarget(Exception failure, string temporary, string target)
    {
        var temporaryName = Path.GetFileName(temporary);
        if (!failure.Message.Contains(temporaryName, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var message = failure.Message.Replace(temporary, target, StringComparison.OrdinalIgnoreCase)
            .Replace(temporaryName, Path.GetFileName(target), StringComparison.OrdinalIgnoreCase);
        return failure switch
        {
            UnauthorizedAccessException => new UnauthorizedAccessException(message, failure),
            FileNotFoundException => new FileNotFoundException(message, target, failure),
            DirectoryNotFoundException => new DirectoryNotFoundException(message, failure),
            PathTooLongException => new PathTooLongException(message, failure),
            _ => new IOException(message, failure.HResult),
        };
    }

    /// <summary>The new file moved into the place of the old one, which is gone; when that fails too, the new file stays where it is and the error names it.</summary>
    private static void MoveOnceMore(string temporary, string target)
    {
        try
        {
            File.Move(temporary, target);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new IOException($"{Path.GetFileName(target)} is not there any more: its new text could not be put in its place and is kept in {temporary}", ex);
        }
    }

    /// <summary>
    /// The folder of <paramref name="full"/> as <c>GetDiskFreeSpaceExW</c> wants it: with a backslash at its end, which
    /// Windows documents for a share's name, and with the long-path prefix (<c>\\?\</c>, <c>\\?\UNC\</c> for a share)
    /// when it is 260 characters or more.
    /// </summary>
    internal static string FreeRoomPath(string full)
    {
        var folder = Path.GetDirectoryName(full) ?? full;
        if (!Path.EndsInDirectorySeparator(folder))
        {
            folder += Path.DirectorySeparatorChar;
        }

        if (folder.Length >= 260 && !folder.StartsWith(@"\\?\", StringComparison.Ordinal))
        {
            folder = folder.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + folder[2..] : @"\\?\" + folder;
        }

        return folder;
    }

    /// <summary>Whether a write failed for lack of room: Windows' disk full (112), handle disk full (39) or quota spent (1295), as the exception's HRESULT.</summary>
    internal static bool LackOfRoom(Exception failure) => failure.HResult is DiskFull or HandleDiskFull or QuotaSpent;

    private const int ErrorDiskFull = 112;
    private const int DiskFull = unchecked((int)0x80070070);
    private const int HandleDiskFull = unchecked((int)0x80070027);
    private const int QuotaSpent = unchecked((int)0x8007050F);

    /// <summary>
    /// The room a write into this folder (<see cref="FreeRoomPath"/>) may take, in bytes, as Windows gives it to this
    /// account (its quota counted; <c>GetDiskFreeSpaceExW</c>, asked of the folder itself); null when Windows cannot
    /// say. A test puts its own answer in place for its own folder.
    /// </summary>
    internal static Func<string, long?> FreeRoom { get; set; } = FreeRoomOnDisk;

    /// <summary>A test's own step that puts the temporary file in place (its arguments the temporary file and the target), for its own target alone; null in the program.</summary>
    internal static Action<string, string>? PutInPlaceInTests { get; set; }

    internal static long? FreeRoomOnDisk(string folder) =>
        GetDiskFreeSpaceExW(folder, out var available, out _, out _) ? (long)Math.Min(available, long.MaxValue) : null;

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool GetDiskFreeSpaceExW(string directory, out ulong availableToCaller, out ulong total, out ulong totalFree);

    /// <summary>The temporary file becomes the target. An existing target is replaced with its attributes and its creation time kept (File.Replace); where the volume cannot do that (some network shares), by a move over it.</summary>
    internal static void PutInPlace(string temporary, string target)
    {
        if (!File.Exists(target))
        {
            File.Move(temporary, target);
            return;
        }

        try
        {
            File.Replace(temporary, target, destinationBackupFileName: null, ignoreMetadataErrors: true);
        }
        catch (Exception ex) when (ex is IOException or PlatformNotSupportedException)
        {
            // A target that went away in between, or a volume without the replace operation.
            File.Move(temporary, target, overwrite: true);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The write's own failure is the one to report.
        }
    }
}
