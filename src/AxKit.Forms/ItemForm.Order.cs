using AxKit.Core;
using AxKit.Core.Events;

namespace AxKit.Forms;

/// <summary>
/// The moves of every list of the item window (docs/axKit/SPEC.md AX-8.18, "The unit and its parent"; the maintainer's
/// rules of 2026-11-30, K3): Alt+Up and Alt+Down move the item you are on one place, Alt+Page Up and Alt+Page Down to
/// the top or the bottom of its section, Alt+Shift with them its section; Ctrl+Page Up and Ctrl+Page Down go to the
/// first and the last item of the section. The keys are the window's in its navigator and its second pane, and one
/// capability says where they move anything: an app whose order is the user's own says so (<see cref="OrderRefused"/>
/// gives null) and writes the new order (<see cref="WriteOrder"/>: axTask's items, axFile's Favorites); everywhere else
/// the key says why, "This list is sorted by name; its order cannot be changed", and nothing moves. The rules are
/// <see cref="ListMove"/>; the app gets the shown rows' new order and selects the moved row, says the words once, and
/// keeps the step for Ctrl+Z where it has an undo.
/// </summary>
public abstract partial class ItemForm
{
    /// <summary>
    /// Why the rows of <paramref name="list"/> cannot be moved here; null where their order is the user's own and
    /// <see cref="WriteOrder"/> writes it. By default no list's order is the user's: the navigator says the order it is
    /// in, the second pane that it keeps the order it is given. An app that keeps an order calls
    /// <see cref="SortedRefusal"/> first for its navigator: a list the item window sorts by name has no order of the
    /// user's to change.
    /// </summary>
    protected virtual string? OrderRefused(AxKitList list) => list == Navigator ? SortedRefusal() ?? GivenOrder : GivenOrder;

    /// <summary>
    /// The new order of <paramref name="list"/>'s rows written by the app, which fills the list again with the moved row
    /// selected and says <see cref="ListMoved.Said"/>: <see cref="ListMoved.Keys"/> are the keys of the rows shown (the
    /// navigator's rows' keys; in the second pane, each line's index as text), in their new order. A row the list
    /// does not show (a filter, axTask's hidden done tasks) keeps its place among the others (<see cref="ListMove.Among"/>).
    /// </summary>
    protected virtual void WriteOrder(AxKitList list, ListMoved moved) => Refuse(GivenOrder);

    /// <summary>The words where a list keeps the order it is given.</summary>
    private const string GivenOrder = "This list keeps the order it is given; its order cannot be changed";

    /// <summary>"This list is sorted by name; its order cannot be changed" while the navigator shows an order the app does not keep as the user's: the item window's by name, or one of the app's own; null in the list's own order.</summary>
    protected string? SortedRefusal() =>
        SortChoice > 0 || OrdersRowsItself ? $"This list is sorted by {SortNames[SortChoice]}; its order cannot be changed" : null;

    /// <summary>The list the keys act in: the second pane while it has the focus, the navigator otherwise.</summary>
    private AxKitList ListInHand => Pane is SecondPane.Fields or SecondPane.Log && DetailPane.Focused ? DetailPane : Navigator;

    /// <summary>Where the moves' keys act: in the navigator, or in a second pane that is a list.</summary>
    private bool InAList() => Navigator.Focused || (Pane is SecondPane.Fields or SecondPane.Log && DetailPane.Focused);

    /// <summary>The keys of the moves and the section's edges on the window's command list, from <see cref="AddSharedKeys"/>.</summary>
    private void AddMoveKeys(Action<Command> shared)
    {
        shared(new Command("First item of the section", ItemKeys.SectionFirstItem, () => GoToSectionEdge(end: false)) { When = InAList, Mark = CommandMark.Open });
        shared(new Command("Last item of the section", ItemKeys.SectionLastItem, () => GoToSectionEdge(end: true)) { When = InAList, Mark = CommandMark.Open });
        foreach (var kind in Enum.GetValues<ListMoveKind>())
        {
            var key = ItemKeys.KeyOf(kind);
            shared(new Command(ItemKeys.Moves.First(move => move.Key == key).Name, key, () => MoveRow(kind)) { When = InAList, Mark = CommandMark.Change });
        }
    }

    /// <summary>
    /// Whether a row of the navigator takes part in the moves; every row by default. A row that cannot (axTask's file
    /// that does not read as an item, after the items in the list's own order) ends the rows that move: nothing moves
    /// past it or onto it (the third look at K3, M1); Ctrl+Page Up and Ctrl+Page Down stop at the first and the last
    /// row that can, in any order the list is shown in (<see cref="ListMove.SectionEdge"/>; the second look at
    /// 327a7a3c, M1).
    /// </summary>
    protected virtual bool CanMove(ItemRow row) => true;

    /// <summary>The words where the row you are on cannot move and the app said nothing of its own in <see cref="OrderRefused"/>.</summary>
    private const string CannotMove = "This row cannot be moved";

    /// <summary>The rows of a list as the moves see them: the navigator's rows, each with whether it can move (<see cref="CanMove"/>), or the second pane's lines by their index.</summary>
    private IReadOnlyList<MoveRow> MoveRowsOf(AxKitList list) => list == Navigator
        ? [.. _rows.Select(row => new MoveRow(row.Key, row.Name, row.IsSection, CanMove(row)))]
        : [.. list.Items.Cast<object>().Select((line, index) => new MoveRow(index.ToString(System.Globalization.CultureInfo.InvariantCulture), line.ToString() ?? string.Empty))];

    /// <summary>
    /// For an app's <see cref="WriteOrder"/>: whether the whole order it worked out is the order it had, in which case
    /// the edge sound is heard and the app writes nothing, no step for Ctrl+Z and no words of a move (the third look at
    /// K3, M1: "Moved down" was said once while nothing moved). Names are matched without case.
    /// </summary>
    protected static bool OrderUnchanged(IReadOnlyList<string> before, IReadOnlyList<string> after)
    {
        if (!before.SequenceEqual(after, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        EventDoor.Raise(EventKind.Edge);
        return true;
    }

    /// <summary>
    /// One of the eight moves in the list in hand (the menus' Move items call it too): refused with the app's words
    /// where its order is not the user's, or with the rule's (on a heading, no sections); the edge sound where nothing
    /// is passed; otherwise the app writes the new order.
    /// </summary>
    protected void MoveRow(ListMoveKind kind)
    {
        var list = ListInHand;
        if (OrderRefused(list) is { } why)
        {
            Refuse(why);
            return;
        }

        // The rows up to the first that cannot move: a move is asked only in the list's own order, where those come last.
        IReadOnlyList<MoveRow> rows = [.. MoveRowsOf(list).TakeWhile(row => row.CanMove)];
        if (list == Navigator && list.SelectedIndex >= rows.Count && list.SelectedIndex < _rows.Count)
        {
            Refuse(CannotMove);
            return;
        }

        if (ListMove.Refused(rows, list.SelectedIndex, kind) is { } refused)
        {
            Refuse(refused);
            return;
        }

        if (ListMove.Of(rows, list.SelectedIndex, kind) is not { } moved)
        {
            EventDoor.Raise(EventKind.Edge);
            return;
        }

        WriteOrder(list, moved);
    }

    /// <summary>Ctrl+Page Up and Ctrl+Page Down: the first or the last item of the section, as the user's own move (NVDA reads the row); the edge sound when there already or the section has none.</summary>
    private void GoToSectionEdge(bool end)
    {
        var list = ListInHand;
        var to = ListMove.SectionEdge(MoveRowsOf(list), list.SelectedIndex, end);
        if (to < 0 || to == list.SelectedIndex)
        {
            EventDoor.Raise(EventKind.Edge);
            return;
        }

        list.SelectForCommand(to);
    }
}
