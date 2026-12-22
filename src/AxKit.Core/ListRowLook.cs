namespace AxKit.Core;

/// <summary>How a row of a list is drawn (docs/axKit/SPEC.md AX-7.7a).</summary>
public enum RowLook
{
    /// <summary>Any row but the list's current one: the list's own colours.</summary>
    Plain,

    /// <summary>The current row while the keyboard is in the list: filled with the selection's colours.</summary>
    Filled,

    /// <summary>The current row while the keyboard is elsewhere: an outline alone, in the list's text colour, no fill.</summary>
    Outlined,
}

/// <summary>
/// The look of a list's rows (docs/axKit/SPEC.md AX-7.7a; the maintainer's words of 2026-12-22): the row the focus is
/// on, or will land on, is the list's one current row (the list box's own selection). With the keyboard in the list it
/// is filled, as Windows draws a selection; without it, it is outlined alone, so that the eye sees where the focus
/// will land and that the list has it not yet. The focus decides alone: no timer, no setting. The rows a user selected
/// with Space (<see cref="Marks"/>) are told by their words, ", selected", in either case, never by this look, so a
/// selected row is never taken for the current one. The window's side is <c>AxKit.Forms/RowOutline</c>.
/// </summary>
public static class ListRowLook
{
    /// <summary>The outline's thickness is the row's height divided by this: a part of the row, so that it grows with the text.</summary>
    public const int OutlineShare = 8;

    /// <summary>The look of a row: <paramref name="current"/> when it is the list's current row, <paramref name="keyboardIn"/> when the keyboard is in the list.</summary>
    public static RowLook Of(bool current, bool keyboardIn) => !current ? RowLook.Plain : keyboardIn ? RowLook.Filled : RowLook.Outlined;

    /// <summary>The outline's thickness in pixels for a row <paramref name="rowHeight"/> pixels high: an eighth of it, one at the least.</summary>
    public static int OutlineWidth(int rowHeight) => Math.Max(1, rowHeight / OutlineShare);
}
