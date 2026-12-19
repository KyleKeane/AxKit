using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;
using AxPass.Core;

namespace AxPass;

/// <summary>
/// axPass's commands (docs/axPass/SPEC.md PW-4 to PW-7): each one or two runs of the tool, the list read again after,
/// and for Ctrl+Z the runs that take it back. The field commands are the shared window's; they reach the database
/// through <see cref="SaveFields"/>.
/// </summary>
public sealed partial class PassForm
{
    /// <summary>
    /// One run of the tool that takes a change back: the command, its options, the paths after the database.
    /// <see cref="Sole"/>: the first path is an entry in the Recycle Bin, reached by its name, and the run is made
    /// only while a listing read just before shows one entry of that path and no more (PW-6.4: the tool takes the
    /// first of two, the older one). <see cref="Purge"/>: the run removes what the step made, and where that lands
    /// in the Recycle Bin as the one of its name it is deleted there too, so that undoing a new entry leaves none.
    /// </summary>
    private sealed record Call(string Command, string[] Options, string[] Rest)
    {
        public bool Sole { get; init; }

        public bool Purge { get; init; }
    }

    /// <summary>
    /// A change Ctrl+Z can take back: its words, the runs that undo it, and the row to select after; or, with
    /// <paramref name="CannotUndo"/>, a change the tool cannot take back (a value written into an empty field), which
    /// Ctrl+Z says and passes over.
    /// </summary>
    private sealed record Step(string Said, IReadOnlyList<Call> Undo, string? Select, string? CannotUndo = null);

    /// <summary>The group a <c>mv</c> of a step moves its entry into, as the listing names it: empty for the top (<see cref="KeePassCliTexts.Root"/>).</summary>
    private static string MoveDestination(Call call) => call.Rest[1] == KeePassCliTexts.Root ? string.Empty : call.Rest[1];

    /// <summary>
    /// The group of two or more of one name (PW-6.9) that a run of a step would send a path at or into: the entry or
    /// group it acts on (a group for <c>rmdir</c>), and for a <c>mv</c> the group it moves into; null when none.
    /// </summary>
    private static string? TwinGroupOfCall(PassTree tree, Call call) =>
        tree.TwinGroupOf(call.Rest[0], call.Command == KeePassCliTexts.RemoveGroup)
        ?? (call.Command == KeePassCliTexts.Move ? tree.TwinGroupOf(MoveDestination(call), isGroup: true) : null);

    private const int MaxUndo = 20;

    private readonly List<Step> _undo = [];

    /// <summary>A change to an entry's fields (PW-6.1): <c>edit</c> with the options that make it, the way back kept.</summary>
    protected override void SaveFields(ItemDetail detail, ItemDocument changed, string said, int selectField)
    {
        // PW-6.8: never an edit by a path two entries share (the detail of such a row has no fields; held all the same).
        if (detail.Source is string shared && RefusedAsTwins(PassTree.NodeOf(shared, isGroup: false)))
        {
            return;
        }

        if (detail.Source is not string path || detail.Document is not { } before)
        {
            return;
        }

        var options = EntryFields.EditOptions(before, changed);
        if (options.Count == 0)
        {
            Announce("Only KeePass's own fields change here", true);
            return;
        }

        // The tool cannot empty a field (EntryFields.Emptied): said in axPass's words, and the tool is not started.
        if (EntryFields.Emptied(before, changed) is { Count: > 0 } emptied)
        {
            Announce(EntryFields.CannotEmpty(emptied), true);
            return;
        }

        Do(async () =>
        {
            if (await Cli(KeePassCliTexts.Edit, options, [path]) is null)
            {
                return;
            }

            _entries[path] = changed;
            // A field that was empty cannot be emptied again by the tool: the step says so when Ctrl+Z comes to it.
            var back = EntryFields.Emptied(changed, before);
            Remember(back.Count > 0
                ? new Step(said, [], path, EntryFields.CannotEmpty(back))
                : new Step(said, [new Call(KeePassCliTexts.Edit, [.. EntryFields.EditOptions(changed, before)], [path])], path));
            Fill(path);
            SelectField(selectField);
            Announce(said, true);
        });
    }

    /// <summary>An entry's Title, from F2 or the Title field: <c>edit -t</c>, its path changing with it.</summary>
    protected override void RenameItem(ItemRow row, string title)
    {
        if (row.Tag is not PassNode entry || entry.IsGroup || RefusedAsTwins(entry))
        {
            return;
        }

        // The Title field's way here asks no RefusedName of its own: asked here, a slash and a title the group holds.
        if (RefusedName(row, title) is { } why)
        {
            Announce(why, true);
            return;
        }

        var to = PassTree.Join(entry.Group, title);
        Do(async () =>
        {
            if (await Cli(KeePassCliTexts.Edit, [KeePassCliTexts.TitleOption, title], [entry.Path]) is null)
            {
                return;
            }

            if (_entries.Remove(entry.Path, out var fields))
            {
                _entries[to] = ItemChange.Set(fields, ItemDocument.TitleField, JsonValue.Create(title), mayAdd: true).Item ?? fields;
            }

            Remember(new Step("Renamed " + title, [new Call(KeePassCliTexts.Edit, [KeePassCliTexts.TitleOption, entry.Name], [to])], entry.Path));
            await ReloadAsync(to);
            Announce("Renamed " + title, true);
        });
    }

    /// <summary>F2 in the navigator (AX-8.7): an entry's title in place; a group is renamed in KeePassXC's own window.</summary>
    protected override string? RenameRefused(ItemRow row)
    {
        if (row.Tag is PassNode node && _tree?.TwinGroupOf(node.Path, node.IsGroup) is { } twin)
        {
            // PW-6.9: a row of two or more groups of one name, as every other command on it.
            EventDoor.Raise(EventKind.Refused);
            return TwinGroupSaid(twin, PassTwins.GroupRefused);
        }

        if (row.Tag is PassNode { IsGroup: true })
        {
            return "A group is renamed in KeePassXC's own window: its tool has no command for it";
        }

        if (row.Tag is PassNode entry && EntriesNamed(entry) is var count && PassTwins.Are(count))
        {
            // PW-6.8: the item window says the words in place of the box; the refused sound is raised here, so that F2
            // sounds as every other command refused on such a row.
            EventDoor.Raise(EventKind.Refused);
            return PassTwins.Refused(entry.Name, count, BundleKeys.Text(ItemKeys.Refresh));
        }

        return null;
    }

    /// <summary>
    /// Why a typed title is refused, with the rename box kept open: a slash, nothing, or (PW-6.8) a title another entry
    /// of the group has already, which KeePassXC's tool would take without a word and so make two entries of one
    /// name, in New entry's words for it ("There is an entry called Bank one here already").
    /// </summary>
    protected override string? RefusedName(ItemRow row, string name) =>
        PassTree.RefusedName(name)
        ?? (row.Tag is PassNode { IsGroup: false } entry && name != entry.Name && _tree?.HasEntry(PassTree.Join(entry.Group, name)) == true
            ? $"There is an entry called {name} here already"
            : null);

    // ---- the selection (bundle AX-8.16; SPEC.md PW-6.4a, FW-3.1) ----

    /// <summary>Space selects entries: Delete then moves all the selected to the Recycle Bin, and one Ctrl+Z brings them back.</summary>
    protected override bool HasSelection => true;

    /// <summary>
    /// An entry outside the Recycle Bin can be selected, since that is what Delete moves there and Ctrl+Z brings
    /// back. A group cannot (only KeePassXC brings a group back, so it goes one at a time, after its question), and
    /// nothing in the Recycle Bin can (there Delete is for good, one at a time, after its question).
    /// </summary>
    protected override bool CanSelectRow(ItemRow row) => row.Tag is PassNode { IsGroup: false } node && !PassBin.Holds(Bin, node.Path) && !PassTwins.Are(EntriesNamed(node)) && _tree?.TwinGroupOf(node.Path, isGroup: false) is null;

    /// <summary>Space on a row that stands for two entries of one name says why (PW-6.8); on any other row that cannot be selected, the edge sound.</summary>
    protected override void NothingToSelect(ItemRow? row)
    {
        if (row?.Tag is PassNode node && RefusedAsTwins(node))
        {
            return;
        }

        base.NothingToSelect(row);
    }

    protected override string RowNoun => "entry";

    /// <summary>
    /// The level by the database, the group and whether it is locked: the status bar's second part is the database
    /// at every level. So the selection is given up when the group changes and when the window locks.
    /// </summary>
    protected override string LevelIdentity() => $"{_database}\n{_group}\n{(_password is null ? "locked" : "unlocked")}";

    /// <summary>
    /// The removal itself, of one entry or group or of several entries (PW-6.4, PW-6.4a): one run of the tool for
    /// each, in the list's order, a run the tool refuses stopping the rest; then the database is listed again, and
    /// what became of each is read from the two listings (<see cref="PassBin.Outcome"/>), never taken from what was
    /// expected: moved, and to which group, or deleted for good. What is said is that (<see cref="PassBin.Said"/>),
    /// and Ctrl+Z gets the way back of the entries that are the one of their name in the Recycle Bin, and of no
    /// other. The group an entry arrived in is the Recycle Bin from then on.
    /// <paramref name="inBin"/>: what is removed was in the Recycle Bin, so that for good is what was asked for.
    /// </summary>
    private async Task RemoveAsync(IReadOnlyList<PassNode> nodes, bool inBin)
    {
        if (_tree is null)
        {
            return;
        }

        // The listing to compare with is read right before the first removal: the tree last read may be older
        // than a change KeePassXC's own window or a sync made since, which would then read as the removal's.
        if (await Cli(KeePassCliTexts.List, KeePassCliTexts.ListOptions) is not { } fresh)
        {
            return;
        }

        var before = PassTree.Parse(fresh.Output);
        // PW-6.8: an entry that has come to share its name in its group since the list was last read is removed by
        // no path, since the tool would take the first of them: the list shown again as it is, and the refusal. So too
        // (PW-6.9) a group that has come to share its name, and anything in such a group.
        if (nodes.FirstOrDefault(node => (!node.IsGroup && PassTwins.Are(before.Count(node.Path, isGroup: false))) || before.TwinGroupOf(node.Path, node.IsGroup) is not null) is { } shared)
        {
            TakeTree(before);
            Fill(SelectedKey());
            RefusedAsTwins(shared);
            return;
        }

        var select = KeyAfter([.. nodes.Select(node => node.IsGroup ? GroupKey(node.Path) : node.Path)]);
        var removed = new List<PassNode>();
        foreach (var node in nodes)
        {
            if (await Cli(node.IsGroup ? KeePassCliTexts.RemoveGroup : KeePassCliTexts.Remove, null, [node.Path]) is null)
            {
                break;
            }

            _entries.Remove(node.Path);
            removed.Add(node);
        }

        if (removed.Count == 0 || await Cli(KeePassCliTexts.List, KeePassCliTexts.ListOptions) is not { } listed)
        {
            return;
        }

        var after = PassTree.Parse(listed.Output);
        var done = PassBin.Outcome(before, after, removed);
        _binSeen = PassBin.SeenBin(before, after, removed) ?? _binSeen;
        var entries = done.Where(one => one.To is not null && !one.Node.IsGroup).ToList();
        var back = entries.Where(one => one.Sole).ToList();
        if (back.Count > 0)
        {
            Remember(new Step(PassBin.StepSaid(back),
                [.. back.Select(one => new Call(KeePassCliTexts.Move, [], [PassTree.Join(one.To!, one.Node.Name), one.Node.Group.Length == 0 ? KeePassCliTexts.Root : one.Node.Group]) { Sole = true })],
                back[0].Node.Path));
        }
        else if (entries.Count > 0)
        {
            // Moved, and not to be moved back by its name: Ctrl+Z says why, once, and passes over it.
            Remember(new Step(PassBin.StepSaid(entries), [], null, PassBin.NotSole(entries[0].Node.Name)));
        }

        Selection.Clear();
        TakeTree(after);
        Fill(select);
        Announce(PassBin.Said(done, nodes.Count, inBin, BundleKeys.Text(ItemKeys.Undo)), true);
    }

    /// <summary>
    /// Delete (PW-6.4, PW-6.4a). What it acts on is the item window's answer (<see cref="ItemForm.RowsInHand"/>,
    /// bundle AX-8.16): the selected entries whenever any is selected, one alone too and wherever the row you are on
    /// is; the row you are on when none is. What it does is as far as axPass knows (<see cref="PassBin.Fate"/>): an
    /// entry to the Recycle Bin at once, back with Ctrl+Z; a group after a question, since only KeePassXC brings a
    /// group back; in the Recycle Bin, for good after a question; and where the tool's output does not say which of
    /// these it will be, after a question that says so, Cancel its default. Two selected entries of one name are
    /// refused before anything is moved, since in the Recycle Bin their names are all the way back has to tell them
    /// apart.
    /// </summary>
    protected override void DeleteRow(ItemRow row)
    {
        if (_tree is not { } tree)
        {
            return;
        }

        var nodes = RowsInHand().Select(one => one.Tag).OfType<PassNode>().ToList();
        if (nodes.Count == 0)
        {
            return;
        }

        // PW-6.8: nothing is removed while one of them stands for two entries of one name (a selected entry that came
        // to share its name since it was selected among them), before any question; PW-6.9: nor while one is a group
        // that shares its name with another, or lies in one (in the Recycle Bin too, where rmdir would delete the first
        // of the two for good).
        if (nodes.FirstOrDefault(node => PassTwins.Are(EntriesNamed(node)) || tree.TwinGroupOf(node.Path, node.IsGroup) is not null) is { } shared)
        {
            RefusedAsTwins(shared);
            return;
        }

        var bin = Bin;
        if (nodes.Count > 1)
        {
            if (nodes.GroupBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase).FirstOrDefault(same => same.Count() > 1) is { } twice)
            {
                Announce($"Two of the selected entries are called {twice.Key}: move those to the Recycle Bin one at a time, so that {BundleKeys.Text(ItemKeys.Undo)} can tell them apart", true);
                return;
            }

            if (nodes.Any(entry => PassBin.Fate(_binOn, bin, entry) == DeleteFate.NotKnown))
            {
                var (title, text) = PassBin.Question(_binOn, nodes);
                ShowNotice(Notice.Ask(title, text, "&Delete", () => Do(() => RemoveAsync(nodes, inBin: false)), cancelIsDefault: true).ByUser() with { Recorded = "Delete several entries?" });
                return;
            }

            Do(() => RemoveAsync(nodes, inBin: false));
            return;
        }

        var node = nodes[0];
        if (node.Path == bin)
        {
            Announce("The Recycle Bin stays; KeePassXC empties it", true);
            return;
        }

        switch (PassBin.Fate(_binOn, bin, node))
        {
            case DeleteFate.Recycled when !node.IsGroup:
                Do(() => RemoveAsync(nodes, inBin: false));
                return;
            case DeleteFate.Recycled:
                ShowNotice(Notice.Ask(MoveGroupTitle,
                    $"Move the group {node.Name} and its {Count(tree.CountIn(node.Path), "item")} to the Recycle Bin? {BundleKeys.Text(ItemKeys.Undo)} cannot bring a group back: KeePassXC's own window can.",
                    "&Move", () => Do(() => RemoveAsync(nodes, inBin: false)), cancelIsDefault: true).ByUser() with { Recorded = MoveGroupTitle });
                return;
            case DeleteFate.ForGood:
                ShowNotice(Notice.Ask(ForGoodTitle,
                    $"Delete {node.Name} for good? It is in the Recycle Bin, and nothing brings it back.",
                    "&Delete", () => Do(() => RemoveAsync(nodes, inBin: true)), cancelIsDefault: true).ByUser() with { Recorded = ForGoodTitle });
                return;
            default:
                var (unknownTitle, unknownText) = PassBin.Question(_binOn, nodes, node.IsGroup && tree.CountIn(node.Path) > 0 ? Count(tree.CountIn(node.Path), "item") : string.Empty);
                // The title names the entry or the group; the recent actions keep which of the two.
                ShowNotice(Notice.Ask(unknownTitle, unknownText, "&Delete", () => Do(() => RemoveAsync(nodes, inBin: false)), cancelIsDefault: true).ByUser() with { Recorded = node.IsGroup ? "Delete a group?" : "Delete an entry?" });
                return;
        }
    }

    /// <summary>The title of the question before a group goes to the Recycle Bin, and its words in the recent actions.</summary>
    private const string MoveGroupTitle = "Move the group";

    /// <summary>The title of the question before an item in the Recycle Bin is deleted, and its words in the recent actions.</summary>
    private const string ForGoodTitle = "Delete for good";

    /// <summary>
    /// Ctrl+M (PW-6.5): the entry moved to another group chosen from a list of them, the top of the database first;
    /// <c>mv</c>, with the way back kept for Ctrl+Z.
    /// </summary>
    private void MoveEntry()
    {
        if (SelectedEntry() is not { } entry || _tree is null)
        {
            return;
        }

        const string TopName = "The top of the database";
        var groups = MoveChoices(entry);
        List<string> choices = entry.Group.Length == 0 ? groups : [TopName, .. groups];
        if (choices.Count == 0)
        {
            Announce($"There is no other group: {BundleKeys.Text(ItemKeys.NewList)} makes one", true);
            return;
        }

        ChooseFromList("Move " + entry.Name, $"Now in {(entry.Group.Length == 0 ? "the top of the database" : entry.Group)}.", "Group", choices.Select(choice => choice.Replace("/", ", ")).ToList(), 0,
            chosen => MoveTo(entry, choices[chosen] == TopName ? string.Empty : choices[chosen]), recorded: "Move an entry");
    }

    /// <summary>
    /// The groups Ctrl+M offers an entry (PW-6.5), by their paths in the database's order: every group but the one it
    /// is in and the Recycle Bin with what it holds, and (PW-6.9) no group that shares its name with another in its
    /// group, nor any group in one, which the tool cannot tell apart. The top is offered beside them by the caller.
    /// </summary>
    private List<string> MoveChoices(PassNode entry)
    {
        if (_tree is not { } tree)
        {
            return [];
        }

        var bin = Bin;
        return [.. tree.Nodes.Where(node => node.IsGroup && !PassBin.Holds(bin, node.Path) && node.Path != entry.Group && tree.TwinGroupOf(node.Path, isGroup: true) is null).Select(node => node.Path)];
    }

    /// <summary>
    /// The group chosen for Ctrl+M (PW-6.5): <c>mv</c>, with the way back kept for Ctrl+Z. Asked again here, at the
    /// answer, whether the entry's row stands for two entries of one name (PW-6.8): a listing taken in while the list of
    /// groups was open (F5's, run before Ctrl+M) may show that now, and the move would take the tool's first of them.
    /// So too (PW-6.9) whether the entry, or the group chosen, is or lies in a group that shares its name with another:
    /// the tool would move the first of them, or into the first of them.
    /// </summary>
    private void MoveTo(PassNode entry, string group)
    {
        if (_tree is not { } tree || RefusedAsTwins(entry) || RefusedAsTwinPlace(group))
        {
            return;
        }

        if (tree.HasEntry(PassTree.Join(group, entry.Name)))
        {
            Announce($"There is an entry called {entry.Name} there already", true);
            return;
        }

        Do(async () =>
        {
            var select = NeighbourKey();
            if (await Cli(KeePassCliTexts.Move, null, [entry.Path, group.Length == 0 ? KeePassCliTexts.Root : group]) is null)
            {
                return;
            }

            var moved = PassTree.Join(group, entry.Name);
            if (_entries.Remove(entry.Path, out var fields))
            {
                _entries[moved] = fields;
            }

            var where = group.Length == 0 ? "the top of the database" : group.Replace("/", ", ");
            Remember(new Step($"Moved {entry.Name} to {where}", [new Call(KeePassCliTexts.Move, [], [moved, entry.Group.Length == 0 ? KeePassCliTexts.Root : entry.Group])], entry.Path));
            await ReloadAsync(select);
            Announce($"Moved {entry.Name} to {where}", true);
        });
    }

    /// <summary>Ctrl+N in the navigator: a new entry in the group shown, its title asked; no password until one is set.</summary>
    protected override void NewItem()
    {
        if (_password is null)
        {
            Announce("Locked: Enter unlocks", true);
            return;
        }

        // PW-6.9: never in a group that shares its name with another, or lies in one (the level shown is never one, since
        // ReadLevel leaves it; asked again at the answer, since a listing taken in meanwhile may show it one now).
        var group = _group;
        if (RefusedAsTwinPlace(group))
        {
            return;
        }

        AskText(NewEntryTitle, group.Length == 0 ? "At the top of the database." : $"In {group}.", "Title:", "Title", string.Empty, "&Add", title => Do(async () =>
        {
            if (RefusedAsTwinPlace(group))
            {
                return;
            }

            var path = PassTree.Join(group, title.Trim());
            if (await Cli(KeePassCliTexts.Add, [], [path]) is null)
            {
                return;
            }

            // Undone, the entry is removed, and where that leaves it in the Recycle Bin as the one of its name, deleted
            // there too (Call.Purge). A second run that named "Recycle Bin/<title>" would, with an older entry of that
            // title in the bin, delete the older one for good.
            Remember(new Step("Added " + title.Trim(), [new Call(KeePassCliTexts.Remove, [], [path]) { Purge = true }], null));
            await ReloadAsync(path);
            Announce($"Added {title.Trim()}; Tab, then Enter on Password sets its password", true);
        }), typed => PassTree.RefusedName(typed) ?? (_tree?.HasEntry(PassTree.Join(group, typed.Trim())) == true ? $"There is an entry called {typed.Trim()} here already" : null), byUser: true, recorded: NewEntryTitle);
    }

    /// <summary>The title of the new entry's question, and its words in the recent actions.</summary>
    private const string NewEntryTitle = "New entry";

    /// <summary>Ctrl+Shift+N: a new group in the group shown.</summary>
    protected override void NewList()
    {
        if (_password is null)
        {
            Announce("Locked: Enter unlocks", true);
            return;
        }

        // PW-6.9: as New entry, never in a group that shares its name with another, or lies in one.
        var group = _group;
        if (RefusedAsTwinPlace(group))
        {
            return;
        }

        AskText(NewGroupTitle, group.Length == 0 ? "At the top of the database." : $"In {group}.", "Name:", "Name", string.Empty, "&Make", name => Do(async () =>
        {
            if (RefusedAsTwinPlace(group))
            {
                return;
            }

            var path = PassTree.Join(group, name.Trim());
            if (await Cli(KeePassCliTexts.MakeGroup, [], [path]) is null)
            {
                return;
            }

            Remember(new Step("Made " + name.Trim(), [new Call(KeePassCliTexts.RemoveGroup, [], [path]) { Purge = true }], null));
            await ReloadAsync(GroupKey(path));
            Announce("Made " + name.Trim(), true);
        }), typed => PassTree.RefusedName(typed) ?? (_tree?.HasGroup(PassTree.Join(group, typed.Trim())) == true ? $"There is a group called {typed.Trim()} here already" : null), byUser: true, recorded: NewGroupTitle);
    }

    /// <summary>The title of the new group's question, and its words in the recent actions.</summary>
    private const string NewGroupTitle = "New group";

    /// <summary>Ctrl+Z: the last step's runs, in order.</summary>
    protected override void Undo()
    {
        if (_undo.Count == 0)
        {
            Refuse("Nothing to undo");
            return;
        }

        // The step stays until its first run has succeeded: taken off first, a run the tool refused at once ("Still
        // working on the last command") would lose the step, and the change could not be undone. Once a run has gone
        // through, the step is used up, whatever the later runs do.
        var step = _undo[^1];
        if (step.CannotUndo is { } why)
        {
            // Said once and passed over, so that the next Ctrl+Z reaches the change before it.
            _undo.Remove(step);
            Refuse($"Not undone: {step.Said}. {why}");
            return;
        }

        Do(async () =>
        {
            // PW-6.4: a run that reaches into the Recycle Bin by a name is made only for the one entry of that name
            // there, by a listing read now, since another may have joined it since the step was kept.
            if (step.Undo.Any(call => call.Sole))
            {
                if (await Cli(KeePassCliTexts.List, KeePassCliTexts.ListOptions) is not { } listed)
                {
                    return;
                }

                TakeTree(PassTree.Parse(listed.Output));
            }

            // PW-6.9: a run that sends a path that is, or lies in, a group that now shares its name with another (the
            // entry or group it acts on, or the group a move goes back into) would reach whichever of them the tool
            // finds first: the step is said once and passed over, before anything runs.
            if (_tree is { } grouped && step.Undo.Select(call => TwinGroupOfCall(grouped, call)).FirstOrDefault(twin => twin is not null) is { } twinGroup)
            {
                _undo.Remove(step);
                Fill(SelectedKey());
                Refuse(PassTwins.GroupNotUndone(step.Said, PassTree.NodeOf(twinGroup, isGroup: true).Name, grouped.Count(twinGroup, isGroup: true)));
                return;
            }

            // PW-6.8: a run that reaches an entry by a path two entries now share would take the first of them, which
            // need not be the one changed: the step is said once and passed over, as one the tool cannot take back.
            if (step.Undo.FirstOrDefault(call => !call.Sole && call.Command != KeePassCliTexts.RemoveGroup && _tree is not null && PassTwins.Are(_tree.Count(call.Rest[0], isGroup: false))) is { } shared)
            {
                _undo.Remove(step);
                Fill(SelectedKey());
                Refuse(PassTwins.NotUndone(step.Said, PassTree.NodeOf(shared.Rest[0], isGroup: false).Name, _tree!.Count(shared.Rest[0], isGroup: false)));
                return;
            }

            // PW-6.8: a move back into a group that holds an entry of the name now would make two of one name there,
            // which the tool tells apart no more (a Move to a group's step, or a move back from the Recycle Bin that
            // runs, the one of its name there): the step is said once and passed over, before anything runs.
            if (_tree is { } tree && step.Undo.FirstOrDefault(call => call.Command == KeePassCliTexts.Move && (!call.Sole || tree.Count(call.Rest[0], isGroup: false) == 1)
                && tree.HasEntry(PassTree.Join(MoveDestination(call), PassTree.NodeOf(call.Rest[0], isGroup: false).Name))) is { } back)
            {
                _undo.Remove(step);
                Fill(SelectedKey());
                Refuse(PassTwins.NotMovedBack(step.Said, PassTree.NodeOf(back.Rest[0], isGroup: false).Name, MoveDestination(back)));
                return;
            }

            var begun = false;
            var left = new List<string>();
            foreach (var call in step.Undo)
            {
                if (call.Sole && _tree?.Count(call.Rest[0], isGroup: false) != 1)
                {
                    left.Add(PassTree.NodeOf(call.Rest[0], isGroup: false).Name);
                    continue;
                }

                var before = _tree;
                if (await Cli(call.Command, call.Options, call.Rest) is null)
                {
                    await ReloadAsync(SelectedKey());
                    return;
                }

                if (!begun)
                {
                    begun = true;
                    _undo.Remove(step);
                }

                if (call.Purge && before is not null)
                {
                    await PurgeAsync(before, call);
                }
            }

            _undo.Remove(step);
            if (!begun)
            {
                // Nothing could be told apart: said once and passed over, as a change the tool cannot take back.
                Fill(SelectedKey());
                Refuse($"Not undone: {step.Said}. {PassBin.NotSole(left[0])}");
                return;
            }

            _entries.Clear();
            // The database listed again first, and the entry read only where that listing shows its path as one
            // entry's (PW-6.8): a path that came to be two entries' during the runs would give the tool's first.
            if (await Cli(KeePassCliTexts.List, KeePassCliTexts.ListOptions) is { } relisted)
            {
                TakeTree(PassTree.Parse(relisted.Output));
                if (step.Select is { } path && !path.EndsWith(KeePassCliTexts.PathSeparator) && _tree!.Count(path, isGroup: false) == 1 && _tree.TwinGroupOf(path, isGroup: false) is null && await Cli(KeePassCliTexts.Show, null, [path]) is { } shown)
                {
                    // The entry read again before the words, so that its fields are there for the next key.
                    _entries[path] = EntryFields.Parse(shown.Output);
                }

                Fill(step.Select ?? SelectedKey());
            }

            Announce(left.Count == 0 ? "Undone: " + step.Said : $"Undone: {step.Said}, but for {string.Join(", ", left)}. {PassBin.NotSole(left[0])}", true);
        });
    }

    /// <summary>
    /// After a run that removed what a step made (<see cref="Call.Purge"/>): the database listed again, and where
    /// the thing now lies in the Recycle Bin as the one of its name, it is deleted there too. With the Recycle Bin
    /// off the removal was for good already; where another of its name lies in the bin it stays there, since the
    /// tool could not be told which of the two to delete.
    /// </summary>
    private async Task PurgeAsync(PassTree before, Call call)
    {
        if (await Cli(KeePassCliTexts.List, KeePassCliTexts.ListOptions) is not { } listed)
        {
            return;
        }

        var after = PassTree.Parse(listed.Output);
        TakeTree(after);
        var node = PassTree.NodeOf(call.Rest[0], call.Command == KeePassCliTexts.RemoveGroup);
        // PW-6.9: Sole is false too where it lies in a group that shares its name with another there (two Recycle Bins,
        // or a bin holding two groups of the name; PassBin.Outcome): it stays where it went, as one of two of its name would.
        if (PassBin.Outcome(before, after, [node]) is [{ To: { } to, Sole: true }])
        {
            _binSeen = to;
            await Cli(call.Command, null, [PassTree.Join(to, node.Name)]);
        }
    }

    private void Remember(Step step)
    {
        _undo.Add(step);
        if (_undo.Count > MaxUndo)
        {
            _undo.RemoveAt(0);
        }
    }

    // ---- the password field (PW-6.2) ----

    /// <summary>Enter on the Password field: a new one typed or generated, asked twice when typed, set with <c>edit -p</c>; the field for anything else not KeePass's own is read only.</summary>
    protected override bool ChangeSpecial(ItemRow row, int index, ItemField field)
    {
        if (row.Tag is not PassNode entry)
        {
            return false;
        }

        // PW-6.8: no field of such a row is shown; held all the same, before a password is asked for.
        if (RefusedAsTwins(entry))
        {
            return true;
        }

        if (field.Type != FieldTypes.Password)
        {
            if (EntryFields.IsStandard(field.Title))
            {
                return false;
            }

            Announce($"{field.Title} is changed in KeePassXC's own window", true);
            return true;
        }

        var generated = false;
        Notice? asked = null;
        asked = new Notice("New password for " + entry.Name, $"Type it, or Generate makes one of 20 characters. {BundleKeys.Text(ItemKeys.Undo)} does not bring the old one back.",
        [
            new OverlayChoice("&Set", () =>
            {
                var typed = Overlay.InputText;
                Overlay.SetInputText(string.Empty);
                if (generated)
                {
                    SetPassword(entry, typed);
                    return;
                }

                ShowNotice(new Notice(AgainTitle, "The same password once more.",
                [
                    new OverlayChoice("&Set", () =>
                    {
                        var again = Overlay.InputText;
                        Overlay.SetInputText(string.Empty);
                        if (again == typed)
                        {
                            SetPassword(entry, typed);
                        }
                        else
                        {
                            Announce("The two passwords differ: nothing changed", true);
                        }
                    }, IsDefault: true),
                    new OverlayChoice("&Cancel", IsCancel: true),
                ])
                {
                    Input = new OverlayInput("Password again:", $"Re-enter the password for {entry.Name}", string.Empty, "Type the password again", Hidden: true),
                    Recorded = AgainTitle,
                });
            }, IsDefault: true),
            new OverlayChoice("&Generate", () => Do(async () =>
            {
                if (ToolPath() is not { } cli)
                {
                    return;
                }

                // The password goes into the field it was asked for and no other (PW-4.3): after a lock the field
                // shown is the master password's (Tool drops the answer), and after Escape and another command it
                // may be one that shows what it holds.
                if (await Tool(() => KeePassCli.Run(cli, KeePassCliTexts.GenerateArguments, [])) is not { } result || !NoticeOpen || !ReferenceEquals(Overlay.Shown, asked))
                {
                    return;
                }

                if (result.Succeeded)
                {
                    Overlay.SetInputText(result.Output.Trim());
                    generated = true;
                    Announce("Generated a password of 20 characters; Enter sets it", true);
                }
                else
                {
                    Announce(result.Why, true);
                }
            }), StaysOpen: true),
            new OverlayChoice("&Cancel", IsCancel: true),
        ])
        {
            Input = new OverlayInput("New password:", $"Type a new password for {entry.Name}", string.Empty, "Type a password, or Generate", Hidden: true),
            Recorded = "New password for an entry",
        };
        ShowNotice(asked);
        return true;
    }

    /// <summary>
    /// The new password set (<c>edit -p</c>), once it was typed twice or generated. Asked again here, at the answer,
    /// whether the entry's row stands for two entries of one name (PW-6.8): a listing taken in while the notices were
    /// open may show that now, and the tool would set the password of its first.
    /// </summary>
    private void SetPassword(PassNode entry, string password)
    {
        if (RefusedAsTwins(entry))
        {
            return;
        }

        Do(async () =>
        {
            if (await Cli(KeePassCliTexts.Edit, [KeePassCliTexts.PasswordPromptOption], [entry.Path], [password, password]) is not null)
            {
                Announce("Password set for " + entry.Name, true);
            }
        });
    }

    // ---- the copies and the URL (PW-5.4, PW-7) ----

    /// <summary>Ctrl+B: the selected entry's user name on the clipboard (no secret, so axPass puts it there itself).</summary>
    private void CopyUserName()
    {
        if (SelectedEntry() is not { } entry)
        {
            return;
        }

        if (!_entries.TryGetValue(entry.Path, out var fields))
        {
            Announce("Reading the entry: press it again in a moment", true);
            return;
        }

        var user = EntryFields.ValueOf(fields, EntryFields.UserName);
        if (user.Length == 0)
        {
            Announce(entry.Name + " has no user name", true);
            return;
        }

        try
        {
            // Security rule SR-83: A password or user name copied by axPass goes to the clipboard marked private.
            // Marked private as the password is: no copy in Windows clipboard history or axClip.
            PrivateClipboard.Copy(user);
            Announce("Copied the user name of " + entry.Name, true);
        }
        catch (System.Runtime.InteropServices.ExternalException ex)
        {
            Fail("The clipboard could not be written: " + ex.Message);
        }
    }

    /// <summary>
    /// Ctrl+C (PW-5.4, PW-D4; security rule SR-83): the one password read from the tool at this moment (<c>show -s -a
    /// Password</c>), put on the clipboard marked private, so that Windows clipboard history, the cloud clipboard and
    /// axClip keep no copy, and cleared after 30 seconds, on lock and on close, if nothing else was copied meanwhile.
    /// The tool's own <c>clip</c> set no such marks on Windows.
    /// </summary>
    private void CopyPassword()
    {
        if (SelectedEntry() is not { } entry || _password is null)
        {
            return;
        }

        Do(async () =>
        {
            if (await Cli(KeePassCliTexts.Show, KeePassCliTexts.ShowValueOptions(EntryFields.Password), [entry.Path]) is not { } result)
            {
                return;
            }

            try
            {
                // Security rule SR-83: A password or user name copied by axPass goes to the clipboard marked private.
                // Only the line end the tool adds: a password may end in spaces.
                _clipboardSequence = PrivateClipboard.Copy(result.Output.TrimEnd('\r', '\n'));
            }
            catch (System.Runtime.InteropServices.ExternalException ex)
            {
                Fail("The clipboard could not be written: " + ex.Message);
                return;
            }

            // Security rule SR-84: A password axPass copies is taken off the clipboard after 30 seconds.
            _clipboardTimer.Stop();
            _clipboardTimer.Start();
            Announce($"Copied the password of {entry.Name}; the clipboard clears in {PassLocks.ClipboardSeconds} seconds", true);
        });
    }

    /// <summary>The password copied by axPass taken off the clipboard, if it is still there.</summary>
    private void ClearCopiedPassword()
    {
        _clipboardTimer.Stop();
        if (_clipboardSequence is { } sequence)
        {
            _clipboardSequence = null;
            // Security rule SR-84: A password axPass copies is taken off the clipboard after 30 seconds.
            PrivateClipboard.ClearIfUnchanged(sequence);
        }
    }

    /// <summary>Ctrl+U: the entry's URL in the browser.</summary>
    private void OpenEntryUrl()
    {
        if (SelectedEntry() is not { } entry)
        {
            return;
        }

        if (_entries.TryGetValue(entry.Path, out var fields) && EntryFields.ValueOf(fields, EntryFields.Url) is { Length: > 0 } url)
        {
            // Security rule SR-72: axPass opens an entry's address only when it is an http or https address.
            // A web address only; a database from elsewhere could hold \\server\x.exe, file: or another scheme.
            if (EntryFields.WebAddress(url) is { } web)
            {
                OpenUrl(web);
            }
            else
            {
                Refuse($"Not opened: {entry.Name}'s URL is not a web address");
            }
        }
        else
        {
            Announce(_entries.ContainsKey(entry.Path) ? entry.Name + " has no URL" : "Reading the entry: press it again in a moment", true);
        }
    }

    /// <summary>
    /// The selected entry; "Select an entry" said otherwise, or "Locked"; and null after the refusal on a row that
    /// stands for two entries of one name (PW-6.8), so that the copies, Open URL and Move to a group act on neither,
    /// and on a row of two groups of one name or an entry in one (PW-6.9).
    /// </summary>
    private PassNode? SelectedEntry()
    {
        if (_password is null)
        {
            Announce("Locked: Enter unlocks", true);
            return null;
        }

        if (SelectedRow() is { Tag: PassNode { IsGroup: false } entry })
        {
            return RefusedAsTwins(entry) ? null : entry;
        }

        // PW-6.9: on a row of two or more groups of one name, its refusal rather than "Select an entry first".
        if (SelectedRow() is { Tag: PassNode { IsGroup: true } group } && RefusedAsTwins(group))
        {
            return null;
        }

        Refuse("Select an entry first");
        return null;
    }

    // ---- the database ----

    /// <summary>Ctrl+O: another database from the Windows file picker; this one locks first.</summary>
    private void ChooseDatabase()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Open a KeePass database",
            Filter = "KeePass databases (*.kdbx)|*.kdbx|All files (*.*)|*.*",
            InitialDirectory = _database is not null ? Path.GetDirectoryName(_database) : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };
        if (ShowSystemDialog(dialog) != DialogResult.OK)
        {
            return;
        }

        OpenDatabase(dialog.FileName);
    }

    private void OpenDatabase(string path)
    {
        _unlock++;
        var doorClosed = ForgetDatabase(OtherDatabase);
        _database = path;
        Fill(select: null);
        ShowUnlock(null);
        if (doorClosed)
        {
            SayToolsClosedAfterNotice();
        }
    }

    /// <summary>Session, New database: a file name from the Windows picker, then the master password twice; <c>db-create -p</c>.</summary>
    private void NewDatabase()
    {
        if (ToolPath() is not { } cli)
        {
            Announce("KeePassXC is not installed", true);
            return;
        }

        // Bundle AX-11.5: a new database is made by KeePassXC's tool too.
        if (!HasConsent(ConsentTarget.KeePassXC, NewDatabase, () => Refuse("Not connected to KeePassXC")))
        {
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Make a KeePass database",
            Filter = "KeePass databases (*.kdbx)|*.kdbx",
            DefaultExt = "kdbx",
            OverwritePrompt = true,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };
        if (ShowSystemDialog(dialog) != DialogResult.OK)
        {
            return;
        }

        // The notices from here on name the new database: a program let in for the one open reads none of them (PW-4.6).
        var doorClosed = CloseSensitiveDoorFor(OtherDatabase);
        var path = dialog.FileName;
        // Not ByUser (AX-6.4): the Windows picker lies between the user's command and this question.
        ShowNotice(new Notice("Master password for " + PassTree.DatabaseName(path), "The password that opens the database. Nothing brings it back if it is forgotten.",
        [
            new OverlayChoice("&Next", () =>
            {
                var first = Overlay.InputText;
                Overlay.SetInputText(string.Empty);
                ShowNotice(new Notice(AgainTitle, "The same master password once more.",
                [
                    new OverlayChoice("&Make", () =>
                    {
                        var again = Overlay.InputText;
                        Overlay.SetInputText(string.Empty);
                        if (again != first)
                        {
                            Announce("The two passwords differ: no database made", true);
                            return;
                        }

                        Do(async () =>
                        {
                            ToolDoor.WriteFile(path);
                            if (File.Exists(path))
                            {
                                File.Delete(path); // Data written, pass-database: a new database's file in place of the one there.
                            }

                            // The database is made either way; it becomes the window's only while nothing else was
                            // asked for meanwhile (another database opened, a lock): Tool gives no answer then.
                            if (await Tool(() => KeePassCli.Run(cli, KeePassCli.On(KeePassCliTexts.CreateDatabase, path, [KeePassCliTexts.PasswordPromptOption]), [first, first])) is not { } result)
                            {
                                return;
                            }

                            if (!result.Succeeded)
                            {
                                // The log has fixed words and the code alone; the tool's own words are shown (PW-4.6).
                                Log.Error($"A new database could not be made: KeePassXC's tool ended with code {result.ExitCode}");
                                ShowError(FailTitle, PassTree.DatabaseName(path) + " could not be made: " + result.Why, recorded: FailTitle);
                                return;
                            }

                            await UnlockAsync(path, first);
                        });
                    }, IsDefault: true),
                    new OverlayChoice("&Cancel", IsCancel: true),
                ])
                {
                    Input = new OverlayInput("Master password again:", $"Re-enter the master password for {PassTree.DatabaseName(path)}", string.Empty, "Type the master password again", Hidden: true),
                    Recorded = AgainTitle,
                });
            }, IsDefault: true),
            new OverlayChoice("&Cancel", IsCancel: true),
        ])
        {
            Input = new OverlayInput("Master password:", $"Type a master password for the new database {PassTree.DatabaseName(path)}", string.Empty, "Type a master password", Hidden: true),
            Recorded = "Master password for a database",
        });
        if (doorClosed)
        {
            SayToolsClosedAfterNotice();
        }
    }

    /// <summary>The title of the question that takes a password a second time, and its words in the recent actions.</summary>
    private const string AgainTitle = "Type it again";

    /// <summary>Options, KeePassXC's tool: where <c>keepassxc-cli.exe</c> is, when KeePassXC is not where it installs.</summary>
    private void ChooseCli()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Where is keepassxc-cli.exe?",
            Filter = "keepassxc-cli.exe|keepassxc-cli.exe",
        };
        if (ShowSystemDialog(dialog) != DialogResult.OK)
        {
            return;
        }

        ChangeSettings<PassSettings>(settings => settings.CliPath = dialog.FileName);
        Announce("axPass uses " + dialog.FileName, true);
    }
}
