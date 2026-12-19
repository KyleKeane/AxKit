using AxKit.Core;
using AxKit.Forms;
using AxTask.Core;

namespace AxTask;

/// <summary>
/// A list's own order (SPEC.md TK-4.9, TK-4.10; the pure rules are <see cref="ListOrder"/>): the item window's moves
/// (bundle AX-8.18, <c>ItemForm.Order.cs</c>: Alt+Up and Alt+Down one place, Alt+Page Up and Alt+Page Down to the
/// top and the bottom) act in a list of the user's own, each one step of Ctrl+Z, the order written into the list's
/// configuration; Options, New items at the top says where a new item lands. Not at the top, not in a smart list, the
/// search or the Archive, and not while the list is sorted by name: there the key says why.
/// </summary>
public sealed partial class TaskForm
{
    /// <summary>Whether the moves act here: in the navigator of a list of the user's, in its own order.</summary>
    private bool InOrderedList() =>
        !AtTop && _smart is null && !Gathered && !IsArchiveFolder(_folder) && NotRenaming();

    /// <summary>The Item menu's four moves: the item window's commands, which hold the keys; the items only show them.</summary>
    private void AddOrderCommands(ToolStripMenuItem item)
    {
        // The item you are on alone: unavailable in Context while items are selected (bundle AX-8.16).
        item.DropDownItems.Add(CommandPalette.ForOneRow(Item("Move &up in the list", () => MoveRow(ListMoveKind.Up), ItemKeys.MoveUp, CommandMark.Change)));
        item.DropDownItems.Add(CommandPalette.ForOneRow(Item("Move do&wn in the list", () => MoveRow(ListMoveKind.Down), ItemKeys.MoveDown, CommandMark.Change)));
        item.DropDownItems.Add(CommandPalette.ForOneRow(Item("Move to the &top of the list", () => MoveRow(ListMoveKind.ToTop), ItemKeys.MoveToTop, CommandMark.Change)));
        item.DropDownItems.Add(CommandPalette.ForOneRow(Item("Move to the &bottom of the list", () => MoveRow(ListMoveKind.ToBottom), ItemKeys.MoveToBottom, CommandMark.Change)));
    }

    /// <summary>The navigator's order is the user's in a list of theirs in its own order; the fields keep their list's order.</summary>
    protected override string? OrderRefused(AxKitList list)
    {
        if (list != Navigator)
        {
            return $"The fields are in their list's order; it is changed in the list's configuration, {BundleKeys.Text(AxTaskKeys.OpenInAxJson)} on the list";
        }

        if (!InOrderedList())
        {
            return "Items are moved in a list of yours: open one first";
        }

        if (SelectedRow() is { Tag: UnreadableTag })
        {
            return UnreadableCannotMove;
        }

        return SortedRefusal();
    }

    /// <summary>The words on a file that does not read as an item (TK-4.6): it has no place in the list's order.</summary>
    private const string UnreadableCannotMove = "This file could not be read; it cannot be moved";

    /// <summary>A file that does not read as an item takes no part in the moves (TK-4.6, after the items): nothing moves past it or onto it, and Ctrl+Page Down stops before it.</summary>
    protected override bool CanMove(ItemRow row) => row.Tag is not UnreadableTag;

    /// <summary>The item you are on moved in its list (TK-4.9): the new order written as one step, hidden done tasks kept in their places.</summary>
    protected override void WriteOrder(AxKitList list, ListMoved moved)
    {
        if (SelectedRow() is not { Tag: ItemFile item })
        {
            Refuse("Items are moved in a list of yours: open one first");
            return;
        }

        var folder = _folder;
        if (ConfigurationForChange(folder) is not { } config)
        {
            return;
        }

        // The rows' keys are the items' paths; the order names the items' files without ".json".
        var shown = moved.Keys.Select(StemOf).ToList();
        var all = ItemFolder.Read(folder).Items.Select(file => StemOf(file.Path)).ToList();
        var order = ListMove.Among(all, shown, [.. moved.Moved.Select(StemOf)]);
        if (OrderUnchanged(all, order))
        {
            return;
        }

        var listFile = Path.Combine(folder, ItemDocument.ListFile);
        var written = ListOrder.WithOrder(config.Config, order).ToText();
        Commit(new Step([FileChange.Write(listFile, config.Text, written)], moved.Said), item.Path);
    }

    /// <summary>Options, New items at the top (TK-4.10): where a new item of the list shown lands, written into its configuration.</summary>
    private void ToggleNewItemsAtTop()
    {
        if (AtTop || _smart is not null || Gathered || IsArchiveFolder(_folder))
        {
            Refuse("Open a list of yours first: the setting is the list's own");
            return;
        }

        var folder = _folder;
        if (ConfigurationForChange(folder) is not { } list)
        {
            return;
        }

        var top = !ListOrder.NewAtTop(list.Config);
        var written = ListOrder.WithNewItems(list.Config, top).ToText();
        Commit(new Step([FileChange.Write(Path.Combine(folder, ItemDocument.ListFile), list.Text, written)], top ? $"New items go to the top of {Path.GetFileName(folder)}" : $"New items go to the bottom of {Path.GetFileName(folder)}"), SelectedKey());
    }

    /// <summary>An item's name in the order: its file's name without ".json".</summary>
    private static string StemOf(string path) => Path.GetFileNameWithoutExtension(path);
}
