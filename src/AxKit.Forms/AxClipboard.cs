using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// The one piece that reads and changes the Windows clipboard (docs/axKit/mcp.md MC-7):
/// every window's copy, paste, cut of files and template's {clipboard} goes through here, each with its door
/// (<see cref="ToolDoor"/>, <see cref="Door.ReadClipboard"/> and <see cref="Door.WriteClipboard"/>). In a run through
/// axKit Tools the user was not asked about a read finds nothing and a change does nothing, and the refusal is said once
/// in the window; the user's own copy and paste and a run he allowed are exactly Windows' calls, which throw as they
/// always did. <c>ToolDoorTests</c> fails on a call of the clipboard anywhere else.
/// </summary>
public static class AxClipboard
{
    // Security rule SR-19: The clipboard is neither read nor changed in a run through axKit Tools the user was not asked about.
    public static bool ContainsText() => ToolDoor.Check(Door.ReadClipboard) is null && Clipboard.ContainsText();

    /// <summary>The clipboard's text, empty when it holds none or a run through the tools is refused it.</summary>
    public static string GetText() => ToolDoor.Check(Door.ReadClipboard) is null ? Clipboard.GetText() : string.Empty;

    public static bool ContainsImage() => ToolDoor.Check(Door.ReadClipboard) is null && Clipboard.ContainsImage();

    public static Image? GetImage() => ToolDoor.Check(Door.ReadClipboard) is null ? Clipboard.GetImage() : null;

    public static IDataObject? GetDataObject() => ToolDoor.Check(Door.ReadClipboard) is null ? Clipboard.GetDataObject() : null;

    public static void SetText(string text)
    {
        if (ToolDoor.Check(Door.WriteClipboard) is null)
        {
            Clipboard.SetText(text);
        }
    }

    public static void SetDataObject(object data, bool copy)
    {
        if (ToolDoor.Check(Door.WriteClipboard) is null)
        {
            Clipboard.SetDataObject(data, copy);
        }
    }

    public static void Clear()
    {
        if (ToolDoor.Check(Door.WriteClipboard) is null)
        {
            Clipboard.Clear();
        }
    }
}
