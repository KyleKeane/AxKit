using System.Text.RegularExpressions;

namespace AxKit.Core;

/// <summary>
/// Pictures axKit writes by the time that are not kept for good: after a new one is written, the newest few of a folder
/// stay and the older ones are deleted. The one pruning of axHelp's screenshots and of the pictures read from the
/// clipboard; it never leaves its folder and never touches a name its caller does not accept.
/// </summary>
public static partial class KeptFiles
{
    /// <summary>How many pictures stay: the number axHelp's screenshots have (HE-3.2), the same for the clipboard's.</summary>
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

    /// <summary>The clipboard's pictures in <paramref name="folder"/>: the newest <see cref="PicturesKept"/> stay.</summary>
    public static int KeepNewestClipboardPictures(string folder) =>
        KeepNewest(folder, "clipboard-*.png", PicturesKept, IsClipboardPicture);
}
