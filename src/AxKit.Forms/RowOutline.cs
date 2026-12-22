using System.Runtime.InteropServices;
using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// The look of a list's current row, the window's side of <see cref="ListRowLook"/> (docs/axKit/SPEC.md AX-7.7a): filled
/// while the keyboard is in the list, outlined alone while it is elsewhere. Every list class of the bundle (the bundle's
/// list and the control area's two) draws its rows through here in the same few lines, which <c>ListTests</c> holds:
/// the list draws its own rows (<see cref="DrawMode.OwnerDrawFixed"/>, the strings kept, so that what NVDA reads of a
/// row is its text as before), a row as high as the list box made it for the font (<see cref="FitRows"/>), and the
/// current row drawn again as the focus comes or goes (<see cref="Redraw"/>). Only the rows Windows asks for are drawn.
/// </summary>
public static class RowOutline
{
    /// <summary>The highest row a list box takes (LB_SETITEMHEIGHT refuses more).</summary>
    private const int MaxRowHeight = 255;

    /// <summary>
    /// The height of a row of <paramref name="list"/> as the list box makes it when Windows draws its rows: the text
    /// metric's height of the font the list box holds (WM_GETFONT), read as the list box reads it, one to 255; 0 when
    /// it cannot be read. Measured against a plain list box for five fonts at ten sizes each, 2026-12-22 (equal every
    /// time; DrawText's measure of a line was a pixel or two off at some sizes), and held by <c>RowOutlineTests</c>.
    /// </summary>
    public static int RowHeight(ListBox list)
    {
        var dc = GetDC(list.Handle);
        if (dc == IntPtr.Zero)
        {
            return 0;
        }

        try
        {
            var font = User32.SendMessage(list.Handle, WM_GETFONT, IntPtr.Zero, IntPtr.Zero);
            var old = font == IntPtr.Zero ? IntPtr.Zero : SelectObject(dc, font);
            var height = GetTextMetricsW(dc, out var metrics) ? Math.Clamp(metrics.tmHeight, 1, MaxRowHeight) : 0;
            if (old != IntPtr.Zero)
            {
                SelectObject(dc, old);
            }

            return height;
        }
        finally
        {
            ReleaseDC(list.Handle, dc);
        }
    }

    /// <summary>
    /// The rows of <paramref name="list"/> as high as the list box made them before it drew them itself, called once its
    /// handle is made and at each change of font. Before the handle nothing is set, so that a height read then (a
    /// form's list sized by its rows) is what it was.
    /// </summary>
    public static void FitRows(ListBox list)
    {
        if (list.IsHandleCreated && list.DrawMode == DrawMode.OwnerDrawFixed && RowHeight(list) is > 0 and var height)
        {
            list.ItemHeight = height;
        }
    }

    /// <summary>The current row of <paramref name="list"/> drawn again: the focus came to the list or left it.</summary>
    public static void Redraw(ListBox list)
    {
        var index = list.SelectedIndex;
        if (list.IsHandleCreated && index >= 0 && index < list.Items.Count)
        {
            list.Invalidate(list.GetItemRectangle(index));
        }
    }

    /// <summary>A row of <paramref name="list"/> drawn in its look: <paramref name="keyboardIn"/> when the keyboard is in the list.</summary>
    public static void Draw(ListBox list, DrawItemEventArgs e, bool keyboardIn) =>
        ThemePainter.DrawRow(list, e, ListRowLook.Of((e.State & DrawItemState.Selected) != 0, keyboardIn));

    /// <summary>
    /// A row of a list that draws its rows itself (the control area's check list, a <see cref="CheckedListBox"/>):
    /// <paramref name="draw"/>, the list's own drawing, does the row, unselected where it is outlined, and the outline
    /// goes over it.
    /// </summary>
    public static void DrawOwn(ListBox list, DrawItemEventArgs e, bool keyboardIn, Action<DrawItemEventArgs> draw)
    {
        if (ListRowLook.Of((e.State & DrawItemState.Selected) != 0, keyboardIn) != RowLook.Outlined)
        {
            draw(e);
            return;
        }

        draw(new DrawItemEventArgs(e.Graphics, e.Font, e.Bounds, e.Index, e.State & ~DrawItemState.Selected, list.ForeColor, list.BackColor));
        ThemePainter.DrawOutline(e.Graphics, e.Bounds, ThemePainter.OutlineColour(list));
    }

    private const int WM_GETFONT = 0x0031;

    /// <summary>The text metric of a font, its height first (the rest only for the structure's size).</summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct TEXTMETRICW
    {
        public int tmHeight;
        public int tmAscent;
        public int tmDescent;
        public int tmInternalLeading;
        public int tmExternalLeading;
        public int tmAveCharWidth;
        public int tmMaxCharWidth;
        public int tmWeight;
        public int tmOverhang;
        public int tmDigitizedAspectX;
        public int tmDigitizedAspectY;
        public char tmFirstChar;
        public char tmLastChar;
        public char tmDefaultChar;
        public char tmBreakChar;
        public byte tmItalic;
        public byte tmUnderlined;
        public byte tmStruckOut;
        public byte tmPitchAndFamily;
        public byte tmCharSet;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr gdiObject);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetTextMetricsW(IntPtr hdc, out TEXTMETRICW metrics);
}
