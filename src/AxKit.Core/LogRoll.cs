namespace AxKit.Core;

/// <summary>
/// The one roll-over of the bundle's logs (the app's <see cref="Log"/>, the log of events, the log of axKit Tools): a
/// file that has passed <see cref="Bytes"/> becomes <c>&lt;name&gt;.old.log</c>, replacing the one before, so that a log is
/// two files at most. A roll that cannot be made (the old file locked, another window moving the same file, the disk
/// refusing) is let go: the line is then written to the file as it is, and nothing is thrown.
/// </summary>
public static class LogRoll
{
    /// <summary>A megabyte: the size past which a log becomes the old one.</summary>
    public const long Bytes = 1024 * 1024;

    /// <summary>Moves the file to its old name when it has passed <see cref="Bytes"/>; never throws on an I/O refusal.</summary>
    public static void IfFull(string path)
    {
        try
        {
            if (File.Exists(path) && new FileInfo(path).Length > Bytes)
            {
                File.Move(path, Path.ChangeExtension(path, ".old.log"), overwrite: true); // Data written, log: the roll-over of a log (the app's, the events', axKit Tools').
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Another window holds or moves the file at this moment, or the disk refuses: the file grows a little past the size and the next write tries again.
        }
    }
}
