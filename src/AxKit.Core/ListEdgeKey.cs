namespace AxKit.Core;

/// <summary>What a plain key that reached a list itself does there (docs/axKit/SPEC.md AX-8.6, AX-8.18): <see cref="ListEdgeKey.Of"/>.</summary>
public enum ListEdgeStep
{
    /// <summary>Not the edge's: the key is the list's own move, or another's.</summary>
    None,

    /// <summary>Up, Down, Home or End in a list that holds nothing: the edge sound alone, since there is no row to say.</summary>
    Edge,

    /// <summary>Up or Home on the first row, Down or End on the last: the edge sound, then the row the list stays on.</summary>
    EdgeAndRow,

    /// <summary>
    /// Left or Right, which go through no items (the maintainer's word of 2026-12-22): the key is taken, nothing moves,
    /// and the edge sound alone is heard, as the item window's Right on an item and Left at the top.
    /// </summary>
    Across,
}

/// <summary>
/// The keys at the edge of a list (docs/axKit/SPEC.md AX-8.6, AX-8.18): asked by every list class of the bundle for a
/// key the window and the list's own keys left to it (<c>AxKit.Forms/ListEdge</c>). Up and Down go through the items
/// of a list; Left and Right never do. A window that gives Left or Right a meaning in a list (into and out of a level,
/// a field's next and previous value) takes the key before the list sees it; here, where nothing took it, a plain Left
/// or Right moves nothing and is heard as the edge, never silence, where a Windows list box would take it as Up or
/// Down. A key with Shift, Ctrl or Alt is never the edge's.
/// </summary>
public static class ListEdgeKey
{
    /// <summary>The virtual key codes this reads (VK_END, VK_HOME, VK_LEFT, VK_UP, VK_RIGHT, VK_DOWN).</summary>
    public const int End = 0x23;

    public const int Home = 0x24;
    public const int Left = 0x25;
    public const int Up = 0x26;
    public const int Right = 0x27;
    public const int Down = 0x28;

    /// <summary>
    /// The step of <paramref name="key"/> (a virtual key code) pressed with <paramref name="modifiers"/> (any of Shift,
    /// Ctrl or Alt down) in a list of <paramref name="count"/> rows whose current row is <paramref name="selected"/>
    /// (-1 for none).
    /// </summary>
    public static ListEdgeStep Of(int key, bool modifiers, int count, int selected)
    {
        if (modifiers)
        {
            return ListEdgeStep.None;
        }

        if (key is Left or Right)
        {
            return ListEdgeStep.Across;
        }

        if (key is not (Up or Down or Home or End))
        {
            return ListEdgeStep.None;
        }

        if (count == 0)
        {
            // A list that holds nothing is at both its ends (the maintainer's report of 2026-11-22).
            return ListEdgeStep.Edge;
        }

        if (selected < 0)
        {
            return ListEdgeStep.None;
        }

        return (key is Up or Home && selected == 0) || (key is Down or End && selected == count - 1)
            ? ListEdgeStep.EdgeAndRow
            : ListEdgeStep.None;
    }
}
