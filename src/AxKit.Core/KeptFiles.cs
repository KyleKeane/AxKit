using System.Text.RegularExpressions;

namespace AxKit.Core;

/// <summary>
/// Pictures axKit writes that are not kept for good. axHelp's screenshots: after a new one is written, the newest few of
/// a folder stay and the older ones are deleted (<see cref="KeepNewest"/>). The pictures read from the clipboard: each
/// lives as long as the window that read it (<see cref="HoldPicture"/>, <see cref="ReleasePictures"/>), and a window
/// that starts deletes what no living window holds (<see cref="DeleteLeftPictures"/>). Nothing here leaves its folder or
/// touches a name its caller does not accept.
/// </summary>
public static partial class KeptFiles
{
    /// <summary>How many pictures stay: the number axHelp's screenshots have (HE-3.2).</summary>
    public const int PicturesKept = 20;

    /// <summary>The name the clipboard's picture is written under: clipboard-yyyyMMdd-HHmmss.png, and no other.</summary>
    [GeneratedRegex(@"^clipboard-\d{8}-\d{6}\.png$", RegexOptions.CultureInvariant)]
    private static partial Regex ClipboardNameRegex();

    /// <summary>True for a file name the clipboard's picture is written under.</summary>
    public static bool IsClipboardPicture(string fileName) => ClipboardNameRegex().IsMatch(fileName);

    /// <summary>
    /// The files directly in <paramref name="folder"/> that match <paramref name="pattern"/> and <paramref name="accepts"/>,
    /// the newest <paramref name="keep"/> by name (the names are time stamps, compared ordinally) left, the others
    /// deleted. A delete that fails (the file open elsewhere, refused) is skipped without a word and tried again at the
    /// next call; a missing folder is nothing to do. The deletes are axKit's own write at a place it chose
    /// (<see cref="ToolDoor.SkipsOwnFile"/>): in a run through axKit Tools the user was not asked about nothing is deleted,
    /// without a word, and the next picture prunes the folder. Returns how many files could not be deleted.
    /// </summary>
    public static int KeepNewest(string folder, string pattern, int keep, Func<string, bool>? accepts = null)
    {
        if (ToolDoor.SkipsOwnFile(folder))
        {
            return 0;
        }

        var failed = 0;
        FileInfo[] files;
        try
        {
            files = new DirectoryInfo(folder).GetFiles(pattern, SearchOption.TopDirectoryOnly);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return 0;
        }

        foreach (var old in files
            .Where(file => accepts is null || accepts(file.Name))
            .OrderByDescending(file => file.Name, StringComparer.Ordinal)
            .Skip(keep))
        {
            try
            {
                old.Delete();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                failed++;
            }
        }

        return failed;
    }

    /// <summary>True for a path whose file is directly in <paramref name="folder"/> under the name a clipboard picture has.</summary>
    public static bool IsClipboardPicturePath(string path, string folder) =>
        IsClipboardPicture(Path.GetFileName(path))
        && string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)), Path.GetFullPath(folder).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// A picture read from the clipboard lives as long as the window that read it: the window opens the file for
    /// reading, sharing reading alone, and keeps that handle until it closes. Nothing can delete the file meanwhile,
    /// and the reader, F5 and another window still read it. Null when the file cannot be opened (it is then not held,
    /// and the next window's start deletes it).
    /// </summary>
    public static FileStream? HoldPicture(string path)
    {
        try
        {
            return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// The window is closing: the handles are closed and their files deleted. A run through axKit Tools the user was not
    /// asked about deletes nothing (<see cref="ToolDoor.SkipsOwnFile"/>), and a delete that fails is skipped with one
    /// line of the log naming the kind of failure, never the path (a picture can show anything); the next window's
    /// start (<see cref="DeleteLeftPictures"/>) deletes what stays. Never throws.
    /// </summary>
    public static void ReleasePictures(IEnumerable<FileStream> held)
    {
        foreach (var stream in held)
        {
            string path;
            try
            {
                path = stream.Name;
                stream.Dispose();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            if (!IsClipboardPicture(Path.GetFileName(path)) || ToolDoor.SkipsOwnFile(path))
            {
                continue;
            }

            try
            {
                File.Delete(path); // Data written, clipboard-picture: the picture a window read, deleted as it closes.
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Info("A clipboard picture could not be deleted when its window closed: " + ex.GetType().Name);
            }
        }
    }

    /// <summary>
    /// A window starts: every file of <paramref name="folder"/> named as a clipboard picture is tried for deletion. One a
    /// living window holds open refuses by Windows' own sharing rule and is passed over without a word; the open handle
    /// alone decides, no age, no count. Nothing of another name is touched, and nothing below the folder. Nothing is
    /// deleted in a run through axKit Tools the user was not asked about. Returns how many files went. Meant for a task,
    /// never the window's thread.
    /// </summary>
    public static int DeleteLeftPictures(string folder)
    {
        if (ToolDoor.SkipsOwnFile(folder))
        {
            return 0;
        }

        FileInfo[] files;
        try
        {
            files = new DirectoryInfo(folder).GetFiles("clipboard-*.png", SearchOption.TopDirectoryOnly);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return 0;
        }

        var deleted = 0;
        foreach (var file in files.Where(file => IsClipboardPicture(file.Name)))
        {
            try
            {
                file.Delete(); // Data written, clipboard-picture: a picture a window that ended badly left, deleted.
                deleted++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Held open by a living window, or refused: left, without a word.
            }
        }

        return deleted;
    }
}
