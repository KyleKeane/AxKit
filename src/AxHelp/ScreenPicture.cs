using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using AxHelp.Core;
using AxKit.Core;
using static AxKit.Forms.User32;

namespace AxHelp;

/// <summary>
/// The picture of a window (docs/axHelp/SPEC.md HE-3.1): what is on the screen inside the window's rectangle, as a PNG
/// file, taken by axHelp's screenshot hotkey while the window is still in front (docs/axHelp/SPEC.md HE-3.1). A window
/// that gives no rectangle (gone), or whose rectangle does not meet its screen (minimised, off the screen), means a whole
/// screen. The process is per-monitor DPI aware, so the rectangle and the copy are in the same physical pixels.
/// </summary>
public static class ScreenPicture
{
    /// <summary>
    /// The part of the screen the picture of <paramref name="window"/> copies, and whether it is the window's own
    /// rectangle (<see cref="ScreenshotWindow.PictureOf"/>): its rectangle kept to its screen, or that whole screen, or
    /// the primary screen for none. Asked before the copy, so that what lies inside it is judged first, and every window
    /// of axKit's on view when it is not the window's own (HE-3.1a).
    /// </summary>
    public static (Rectangle Bounds, bool Own) Bounds(nint window)
    {
        var primary = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1024, 768);
        var rectangle = window != 0 ? WindowArea(window) : null;
        var screen = window != 0 ? Screen.FromHandle(window).Bounds : primary;
        var (picture, own) = ScreenshotWindow.PictureOf(rectangle, AreaOf(screen), AreaOf(primary));
        return (Rectangle.FromLTRB(picture.Left, picture.Top, picture.Right, picture.Bottom), own);
    }

    /// <summary>A rectangle of the screen as the screenshot's judgement takes it (<see cref="ScreenArea"/>).</summary>
    public static ScreenArea AreaOf(Rectangle bounds) => new(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);

    /// <summary>
    /// Takes the picture of <paramref name="bounds"/> (<see cref="Bounds"/>) into <paramref name="path"/>, the folder made;
    /// the reason when it could not be taken, null when it was. The reason is the kind of the failure (the exception's
    /// type), never its message: the message of a file error holds the full path, and the reason goes to the log.
    /// </summary>
    public static string? Capture(Rectangle bounds, string path)
    {
        try
        {
            AxKit.Core.ToolDoor.WriteFile(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!); // Data written, screenshots: the picture of the screen sent with a question.
            using var bitmap = new Bitmap(bounds.Width, bounds.Height);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size);
            }

            bitmap.Save(path, ImageFormat.Png); // Data written, screenshots: the picture of the screen sent with a question.
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or ArgumentException or ExternalException)
        {
            return ex.GetType().Name;
        }
    }
}
