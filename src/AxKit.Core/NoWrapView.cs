namespace AxKit.Core;

/// <summary>
/// The view of a text with word wrap off, one character at a time (docs/axKit/SPEC.md AX-8.9; the maintainer's ask of
/// 2026-11-30): when the caret passes the right or the left edge of the view, the view moves so that the caret stands
/// just inside that edge, never the Windows edit control's own jump by a large part of the width. The control has
/// moved the view by the time it is asked, so this says how many characters to scroll from where the control left it
/// to where it should be. Pure and tested (<c>NoWrapViewTests</c>); <c>AxKit.Forms/AxKitTextBox</c> measures and scrolls.
/// All places are in pixels from the start of the lines (the view's left edge is how far it is scrolled), and
/// <paramref name="unit"/> is the control's scroll step, its font's average character width.
/// </summary>
public static class NoWrapView
{
    /// <summary>
    /// The characters to scroll the view by (positive to the right) from <paramref name="leftAfter"/>, where the
    /// control left it, so that the caret at <paramref name="caret"/> is in a view <paramref name="width"/> wide: where
    /// it was (<paramref name="leftBefore"/>) when the caret is in that view; else with the caret just inside the
    /// edge it passed. 0 when the control did not move the view and the caret is in it.
    /// </summary>
    public static int Scroll(int leftBefore, int leftAfter, int caret, int width, int unit)
    {
        if (unit <= 0 || width <= unit)
        {
            return 0;
        }

        // The caret's last pixel column in the view: a caret drawn on the very edge would be cut off.
        var right = width - 1;
        if (caret > leftBefore + right)
        {
            // Past the right edge: the least whole steps that bring it in, so it stands within a step of the edge.
            return Ceiling(caret - right - leftAfter, unit);
        }

        if (caret < leftBefore)
        {
            // Past the left edge: the least whole steps that bring it in, so it stands within a step of the edge.
            return Floor(caret - leftAfter, unit);
        }

        // In the view as it was: back to where it was, as near as whole steps go, the caret kept in it.
        var steps = (int)Math.Round((leftBefore - leftAfter) / (double)unit);
        var left = leftAfter + (steps * unit);
        if (caret > left + right)
        {
            steps++;
        }
        else if (caret < left)
        {
            steps--;
        }

        return steps;
    }

    /// <summary>The whole characters between the caret and the view's right edge: 0 when it stands within a step of it (the window checks read this).</summary>
    public static int Room(int left, int caret, int width, int unit) =>
        unit <= 0 ? 0 : Math.Max(0, (left + width - 1 - caret) / unit);

    private static int Ceiling(int value, int unit) => (int)Math.Ceiling(value / (double)unit);

    private static int Floor(int value, int unit) => (int)Math.Floor(value / (double)unit);
}
