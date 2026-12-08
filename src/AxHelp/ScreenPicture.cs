using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using AxHelp.Core;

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
        ScreenshotWindow.Area? rectangle = window != 0 && GetWindowRect(window, out var rect) ? new(rect.Left, rect.Top, rect.Right, rect.Bottom) : null;
        var screen = window != 0 ? Screen.FromHandle(window).Bounds : primary;
        var (picture, own) = ScreenshotWindow.PictureOf(rectangle, AreaOf(screen), AreaOf(primary));
        return (Rectangle.FromLTRB(picture.Left, picture.Top, picture.Right, picture.Bottom), own);
    }

    private static ScreenshotWindow.Area AreaOf(Rectangle bounds) => new(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);

    /// <summary>Takes the picture of <paramref name="bounds"/> (<see cref="Bounds"/>) into <paramref name="path"/>, the folder made; the reason when it could not be taken, null when it was.</summary>
    public static string? Capture(Rectangle bounds, string path)
    {
        try
        {
            AxKit.Core.ToolDoor.WriteFile(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var bitmap = new Bitmap(bounds.Width, bounds.Height);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size);
            }

            bitmap.Save(path, ImageFormat.Png);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or ArgumentException or ExternalException)
        {
            return ex.Message;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint hWnd, out RECT rect);
}
