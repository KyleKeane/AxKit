using AxKit.Core;
using AxKit.Core.Events;

namespace AxKit.Forms;

/// <summary>
/// The edge of a list (docs/axKit/SPEC.md AX-8.6, AX-8.18), one piece for every list class of the bundle: the bundle's
/// <see cref="AxKitList"/> and the control area's two lists, which cannot derive from it, each hold one (<c>ListTests</c>
/// holds every list class to it). The rule is <see cref="ListEdgeKey"/>; this carries it out for a key the window and
/// the list's own keys left to the list:
/// <list type="bullet">
/// <item>Up or Home on the first row, Down or End on the last: the edge sound, then the row the list stays on said in
/// axKit's own words at rest (<see cref="RestingRow.EdgeMet"/>); the repeats of a held key play the sound alone, and the
/// row is said once when the key is let go (<see cref="KeyUp"/>).</item>
/// <item>Up, Down, Home or End in a list that holds nothing: the sound alone.</item>
/// <item>A plain Left or Right: taken, so that the list box never moves with it as Up or Down, and heard as the edge,
/// the sound alone (the maintainer's word of 2026-12-22: Up and Down go through the items, Left and Right go out of and
/// into a level). A window that gives them a meaning in a list takes them before the list sees them.</item>
/// </list>
/// Nothing here answers anything: no key it takes is an answering key of a question's list (<c>ControlArea</c>), and the
/// keys it lets pass are left to the list box as before.
/// </summary>
public sealed class ListEdge(ListBox list, RestingRow resting)
{
    /// <summary>Whether the key message the list handles is the repeat of a key held down (<see cref="AnswerKeys.IsRepeat"/>).</summary>
    private bool _repeat;

    /// <summary>Whether a repeat of a held key met an end of the list: the row is said once, when the key is let go.</summary>
    private bool _heldAtEdge;

    /// <summary>A key message reaches the list's window procedure: whether it is a repeat, read from the message itself.</summary>
    public void KeyMessage(in Message message) => _repeat = AnswerKeys.IsRepeat(message);

    /// <summary>
    /// A key down that the window and the list's own handlers left (<paramref name="e"/> not handled): the edge's step,
    /// by <see cref="ListEdgeKey.Of"/>. Left and Right are marked handled, so that the list box's own move never runs.
    /// </summary>
    public void KeyDown(KeyEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        switch (ListEdgeKey.Of((int)e.KeyCode, e.Modifiers != Keys.None, list.Items.Count, list.SelectedIndex))
        {
            case ListEdgeStep.Across:
                e.Handled = e.SuppressKeyPress = true;
                EventDoor.Raise(EventKind.Edge);
                break;
            case ListEdgeStep.Edge:
                EventDoor.Raise(EventKind.Edge);
                break;
            case ListEdgeStep.EdgeAndRow:
                MeetEdge();
                break;
        }
    }

    /// <summary>
    /// A key met an end of the list and moved nothing: the edge sound, and the row the list stays on said in axKit's
    /// own words at rest (AX-8.6; <see cref="RestingRow.EdgeMet"/>), so that the user hears where they are and not
    /// the sound alone. A press says the row; the repeats of a held key play the sound and say nothing, each would
    /// cut the one before, and the row is said once when the key is let go (<see cref="KeyUp"/>).
    /// </summary>
    private void MeetEdge()
    {
        EventDoor.Raise(EventKind.Edge);
        if (_repeat)
        {
            _heldAtEdge = true;
        }
        else
        {
            resting.EdgeMet();
        }
    }

    /// <summary>A key let go in the list: after a held key that met an end, the row said once.</summary>
    public void KeyUp()
    {
        if (_heldAtEdge)
        {
            _heldAtEdge = false;
            resting.EdgeMet();
        }
    }
}
