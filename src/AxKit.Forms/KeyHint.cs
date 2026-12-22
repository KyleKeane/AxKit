namespace AxKit.Forms;

/// <summary>
/// A few short lines of keys over a list, for the eye (the maintainer's ask of 2026-12-21: axFile's address field typed
/// in and not gone to shows "Enter, go to this folder.", "Escape, put the path back.", "Tab, back to the list."). It is
/// the navigator's (<see cref="ItemForm"/>, which shows the lines an app gives, docs/axKit/framework.md FW-4.7): no
/// window of its own (AX-7.2), a child over the list in its corner. It never takes the focus, is no stop for Tab, and
/// lets every click through to the list under it, so it takes nothing from the keyboard or the mouse; nothing is said
/// as it comes or goes (the maintainer's rule: announce on demand only), and its lines are its accessible name, for a
/// screen reader's own look at the window. Its look follows the list it covers: the list's font (the text size) and
/// colours (the theme), its background the list's own blended a little toward the list's text, which reads as a veil
/// over the list on a light and a dark theme alike.
/// </summary>
public sealed class KeyHint : Control
{
    private const int WM_NCHITTEST = 0x0084;
    private const int HTTRANSPARENT = -1;

    /// <summary>The room between the lines and the edge, and between the hint and the list's corner, in pixels.</summary>
    private const int Room = 6;

    /// <summary>How much of the list's text colour is mixed into the list's background for the hint's own: a light veil.</summary>
    private const double VeilShare = 0.14;

    private readonly Control _beneath;
    private IReadOnlyList<string> _lines = [];

    /// <param name="beneath">The list the hint stands over; it takes its font and colours from it.</param>
    public KeyHint(Control beneath)
    {
        _beneath = beneath;
        SetStyle(ControlStyles.Selectable, false);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        TabStop = false;
        Visible = false;
        Anchor = AnchorStyles.Top | AnchorStyles.Right;
        AccessibleRole = AccessibleRole.StaticText;
        // Its colours are the list's, read as it paints (OnPaint): the theme painter leaves it alone.
        ThemePainter.Mark(this, ThemePainter.Fixed);
    }

    /// <summary>The lines shown now; empty while the hint is hidden.</summary>
    public IReadOnlyList<string> Lines => Visible ? _lines : [];

    /// <summary>
    /// The hint shown with <paramref name="lines"/>, in the list's top right corner, sized to them in the list's font;
    /// hidden for none. Nothing is said either way.
    /// </summary>
    public void ShowLines(IReadOnlyList<string> lines)
    {
        if (lines.Count == 0)
        {
            Visible = false;
            return;
        }

        if (Visible && lines.SequenceEqual(_lines) && Font.Equals(_beneath.Font))
        {
            return;
        }

        _lines = [.. lines];
        AccessibleName = string.Join(" ", _lines);
        Font = _beneath.Font;
        var width = 0;
        var height = 0;
        foreach (var line in _lines)
        {
            var size = TextRenderer.MeasureText(line, Font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            width = Math.Max(width, size.Width);
            height += size.Height;
        }

        Size = new Size(width + 2 * Room, height + 2 * Room);
        // The list's client area leaves out its scroll bar, so the hint never covers it.
        var right = _beneath.Left + _beneath.ClientSize.Width - Room;
        Location = new Point(Math.Max(_beneath.Left, right - Width), _beneath.Top + Room);
        Visible = true;
        BringToFront();
        Invalidate();
    }

    /// <summary>The hint hidden.</summary>
    public void HideLines() => Visible = false;

    protected override void OnPaint(PaintEventArgs e)
    {
        var back = _beneath.BackColor;
        var fore = _beneath.ForeColor;
        // The veil and the border are mixed from the list's two colours by the painter, the one place that names a colour.
        e.Graphics.Clear(ThemePainter.Blend(back, fore, VeilShare));
        ControlPaint.DrawBorder(e.Graphics, ClientRectangle, ThemePainter.Blend(back, fore, 0.5), ButtonBorderStyle.Solid);
        var top = Room;
        foreach (var line in _lines)
        {
            TextRenderer.DrawText(e.Graphics, line, Font, new Point(Room, top), fore, TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            top += TextRenderer.MeasureText(line, Font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Height;
        }
    }

    /// <summary>Every click goes through to the list under the hint (HTTRANSPARENT): the hint takes nothing from the mouse.</summary>
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_NCHITTEST)
        {
            m.Result = HTTRANSPARENT;
            return;
        }

        base.WndProc(ref m);
    }
}
