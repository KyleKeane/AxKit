namespace AxKit.Core;

/// <summary>
/// Whether a plain arrow in a text of several lines meets the text's edge (docs/axKit/SPEC.md AX-8.6; the maintainer,
/// 2026-12-22: "down on the bottom of a document anywhere should have the same bonk as in a list at the bottom. and
/// same for up at the top"): Down with no modifier on the control's last row, Up with no modifier on its first, with
/// nothing selected, where the key moves nothing and NVDA reads the same row again. The rows are the control's, word
/// wrap's rows when it is on. Pure and tested (<c>TextEdgeTests</c>); <c>AxKit.Forms/AxKitTextBox</c> asks it once the
/// window's own handlers have passed the key by, and raises the edge sound only when the caret and the text are as
/// they were after the control has handled the key.
/// </summary>
public static class TextEdge
{
    /// <summary>The virtual key codes of Up and Down.</summary>
    private const int VK_UP = 0x26, VK_DOWN = 0x28;

    /// <summary>
    /// Whether the key <paramref name="code"/> (a virtual key code) with its modifiers meets the first or the last of
    /// <paramref name="rowCount"/> rows from the caret's <paramref name="caretRow"/> (counted from 0): plain Up on the
    /// first row, plain Down on the last; never with a modifier or a selection (the key then selects or clears it).
    /// A text of one row is at both ends.
    /// </summary>
    public static bool Meets(int code, bool ctrl, bool shift, bool alt, bool selected, int caretRow, int rowCount) =>
        !ctrl && !shift && !alt && !selected && rowCount > 0
        && ((code == VK_UP && caretRow <= 0) || (code == VK_DOWN && caretRow >= rowCount - 1));
}
