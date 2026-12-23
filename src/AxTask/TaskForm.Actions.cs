using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;
using AxTask.Core;

namespace AxTask;

/// <summary>
/// The actions of a list (docs/axTask/forms-framework.md sections 2 to 7; SPEC.md TK-7a): what its configuration
/// declares under <c>"actions"</c>, run on the item selected. Five kinds: <c>set</c> writes fields, <c>move</c> moves
/// the item to a list, <c>open</c> opens a field's address or an app on the item's file, <c>run</c> starts a program
/// with its arguments as a list and no window, <c>terminal</c> hands a command line to axTerminal for the user to
/// send. Context, Actions of this list, names them all; eighteen keys run them (Ctrl+1 to Ctrl+9 and with Shift).
/// What an action is and what its values become are <c>AxTask.Core</c>'s (<c>ListActions</c>, <c>ActionValues</c>,
/// <c>ActionProgram</c>); this file asks, runs and says.
///
/// The rules that keep it safe are few. Nothing of an item ever becomes a command: a value is one argument, the
/// program is fixed in the file and found outside the list's folder. A program is asked about before its first run
/// on this computer and after any change to its action, with everything that would run written out. An action not
/// understood is never run. axTask's own code still asks the network nothing; what a program reaches is its own.
/// </summary>
public sealed partial class TaskForm
{
    private readonly ToolStripMenuItem _actionsMenu = new("Actions of this &list");

    /// <summary>The action whose program runs now, by its name; null when none does. One at a time in a window (AF-7.6).</summary>
    private string? _running;

    private CancellationTokenSource? _runStop;

    /// <summary>
    /// The job the actions' programs run in: they end with this window, however it ends. A program Windows will not put
    /// into it is ended, and "could not be started" says why (<see cref="ChildJob.AddOrEnd"/>); where Windows gave no
    /// job, a program runs without one.
    /// </summary>
    private ChildJob? _actionJob;

    /// <summary>What the last program run wrote, both streams, its last 64 KB, kept in memory only and never logged (AF-7.3).</summary>
    private (string Name, string Text)? _lastOutput;

    private const int OutputKept = 64 * 1024;

    /// <summary>The action the window last asked about by saying what it does (a move or an open, TK-7a.3), as its mark; null when none waits for its second press.</summary>
    private string? _askedAction;

    /// <summary>Whether that first run was made through axKit Tools: the run after it then acts once and accepts nothing.</summary>
    private bool _askedActionForToolCaller;

    /// <summary>The status bar's second part (AF-7.6): the top folder, with "Running" and the action's name before it while a program of an action runs.</summary>
    private string PlaceText => _running is { } running ? $"Running {running}. {TopFolder}" : TopFolder;

    // ---- the list in hand ----

    private ListConfig? CurrentListDetails => _smart is null && !AtTop && Directory.Exists(_folder) ? ItemFolder.ReadList(_folder) : null;

    /// <summary>The menu and the keys of this file, placed by the constructor.</summary>
    private void PlaceActionMenu()
    {
        for (var key = 1; key <= ListActions.KeyCount; key++)
        {
            var k = key;
            var name = key <= 9 ? $"Action key {key}" : $"Action key Shift+{key - 9}";
            AddKey(KeyKind.Acts, new Command(name, AxTaskKeys.ActionKey(key), () => RunActionKey(k)) { When = NotRenaming, Mark = CommandMark.Act });
        }

        CommandPalette.RefreshedOnOpening(_actionsMenu, RefreshActionItems);
        RefreshActionItems();
    }

    /// <summary>
    /// The list's actions by their names, each with its key, as the menu opens (AF-6.2), so that the palette and the
    /// listing of axKit Tools hold them too; then Read the last output. An action whose form has a hidden field is never
    /// offered to axKit Tools (AF-7.5).
    /// </summary>
    private void RefreshActionItems()
    {
        _actionsMenu.DropDownItems.Clear();
        var actions = ListActions.Read(CurrentListDetails);
        foreach (var action in actions)
        {
            var named = action.Name;
            // An action may open the browser, start an app or run a program: act, whatever its kind.
            var item = CommandPalette.Marked(new ToolStripMenuItem(action.Label.Replace("&", "&&", StringComparison.Ordinal), null, (_, _) => RunActionNamed(named)), CommandMark.Act);
            if (action.Key is { } key)
            {
                item.ShortcutKeyDisplayString = BundleKeys.Text(AxTaskKeys.ActionKey(key));
            }

            _actionsMenu.DropDownItems.Add(action.HasHiddenField ? CommandPalette.NeverForAxKitTools(item, WithheldReason.Secret) : item);
        }

        if (actions.Count == 0)
        {
            _actionsMenu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("No actions in this list", null,
                (_, _) => Announce($"This list has no actions. They are written in the list's configuration: {BundleKeys.Text(AxTaskKeys.OpenInAxJson)} on the list opens it in axJSON", true)), CommandMark.Read));
        }

        _actionsMenu.DropDownItems.Add(new ToolStripSeparator());
        _actionsMenu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Read the last &output", null, (_, _) => ReadLastOutput()), CommandMark.Read));
    }

    // ---- running an action ----

    private void RunActionKey(int key)
    {
        if (_smart is not null || AtTop)
        {
            EventDoor.Raise(EventKind.NoCommand, EventSound.Edge);
            Announce("Action keys act in a list: open one first", true);
            return;
        }

        if (ListActions.Read(CurrentListDetails).FirstOrDefault(known => known.Key == key) is not { } action)
        {
            EventDoor.Raise(EventKind.NoCommand, EventSound.Edge);
            Refuse($"No action on {ListActions.KeyText(key)} in this list; its actions are written in its configuration, {BundleKeys.Text(AxTaskKeys.OpenInAxJson)} on the list");
            return;
        }

        RunAction(action, ListActions.KeyText(key), pressed: true);
    }

    /// <summary>An action chosen in the menu: read again from the file, by its name, so that what runs is what the file holds now.</summary>
    private void RunActionNamed(string name)
    {
        if (ListActions.Read(CurrentListDetails).FirstOrDefault(known => known.Name == name) is not { } action)
        {
            Refuse($"The list has no action called {name} any more");
            return;
        }

        RunAction(action, action.Name, pressed: false);
    }

    private void RunAction(ConfiguredAction action, string how, bool pressed)
    {
        // A run through axKit Tools of an action that starts a program is asked about whatever was accepted before (AF-7.5).
        var forToolCaller = ClickedForToolCaller;
        if (action.NotUnderstood is not null)
        {
            Refuse(action.Label);
            return;
        }

        // TK-4.7: an action that sets fields or moves the item acts on the selected items when there are any; one
        // that opens something, runs a program or fills axTerminal's field is about one item, the current one.
        var onSelected = Selection.Count > 0 && action.Does is ListActions.SetKind or ListActions.MoveKind;
        List<ItemFile> items = onSelected ? Targets() : SelectedRow() is { Tag: ItemFile one } ? [one] : [];
        if (items.Count == 0)
        {
            Refuse("Move to an item first");
            return;
        }

        if (!items.All(Changeable))
        {
            return;
        }

        // The form, when the action has one, is asked once and shows what the first of the items would fill in.
        var folder = Path.GetDirectoryName(items[0].Path)!;
        if (action.Fields.Count == 0)
        {
            PerformAction(action, items, folder, new Dictionary<string, string>(), how, pressed, forToolCaller);
            return;
        }

        var on = items.Count == 1 ? ItemFolder.NameOf(items[0]) : $"the {ManyItems.Items(items.Count)} selected; the form shows what the first, {ItemFolder.NameOf(items[0])}, would fill in";
        AskActionForm(action, items[0], on, folder, values => PerformAction(action, items, folder, values, how, pressed, forToolCaller));
    }

    /// <summary>
    /// An action's form (AF-5): a control for each of its fields in order, named by the field's title, which the
    /// file writes as an instruction; the form's text says what the action will do; Ctrl+Enter or the button runs
    /// it, Escape leaves and nothing happened. A hidden field is typed unseen and its box emptied as it is read.
    /// </summary>
    private void AskActionForm(ConfiguredAction action, ItemFile item, string on, string folder, Action<IReadOnlyDictionary<string, string>> then)
    {
        var context = new ActionContext(item.Flat, item.Config, item.Path, folder, new Dictionary<string, string>(), Today);
        var form = new FormControls();
        var made = new List<(ActionField Field, Control Control)>();
        foreach (var field in action.Fields)
        {
            var (first, refused) = ActionValues.Fill(field.Value, context, action.Name, argument: false);
            if (refused is not null)
            {
                Refuse(refused);
                return;
            }

            switch (field.Type)
            {
                case FieldTypes.Choice:
                    made.Add((field, form.AddList(field.Title, field.Options, Math.Max(0, field.Options.ToList().FindIndex(option => option.Equals(first, StringComparison.OrdinalIgnoreCase))))));
                    break;
                case FieldTypes.LongText:
                    made.Add((field, form.AddLines(field.Title, rows: 4, first ?? string.Empty)));
                    break;
                default:
                    var box = form.AddText(field.Title, first ?? string.Empty);
                    box.UseSystemPasswordChar = field.Hidden;
                    made.Add((field, box));
                    break;
            }
        }

        // What each control holds, as the action takes it; or the control that still needs something, and what to say.
        (Dictionary<string, string>? Values, Control? Lacking, string? Said) Typed()
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (field, control) in made)
            {
                var text = control is AxKitList list ? list.SelectedItem as string ?? string.Empty : control.Text.ReplaceLineEndings("\n");
                if (field.Required && text.Trim().Length == 0)
                {
                    return (null, control, $"{field.Title}: this is needed");
                }

                if (field.Type == FieldTypes.Date && text.Trim().Length > 0)
                {
                    var parsed = FieldTypes.Parse(FieldTypes.Date, text, [], Today);
                    if (parsed.Refused is not null)
                    {
                        return (null, control, $"{field.Title}: {parsed.Refused}");
                    }

                    text = FieldTypes.TextOf(parsed.Value);
                }

                values[field.Title] = text;
            }

            return (values, null, null);
        }

        ShowForm(action.Name,
            $"{action.Name} {action.Described}. It acts on {on}. {BundleKeys.Text(BundleKeys.MainAction)} or the button runs it; Escape leaves, and nothing happened."
                + (form.EnterMakesNewLine ? " In a box of several lines Enter makes a new line." : string.Empty),
            form, action.Name.Replace("&", "&&", StringComparison.Ordinal),
            () =>
            {
                var values = Typed().Values;
                // What was typed unseen is not kept in the window beyond this.
                foreach (var (field, control) in made)
                {
                    if (field.Hidden)
                    {
                        control.Text = string.Empty;
                    }
                }

                if (values is not null)
                {
                    then(values);
                }
            },
            () => Typed() is { Lacking: { } lacking, Said: { } said } ? (lacking, said) : null,
            // What the action will do is said at opening, after the word "form": it is written in a file, and
            // is not an explanation of how a form is used (bundle rule 11, AX-7.11). Not byUser (AX-6.4): its button
            // goes on to the action, which runs a program, opens, moves or writes once it was accepted before.
            sayText: true);
    }

    /// <summary>The action done: on every one of <paramref name="items"/> when it sets fields or moves (the selected items, or the current one alone, TK-4.7), on the first, the current item, otherwise.</summary>
    private void PerformAction(ConfiguredAction action, IReadOnlyList<ItemFile> items, string folder, IReadOnlyDictionary<string, string> form, string how, bool pressed, bool forToolCaller)
    {
        ActionContext ContextOf(ItemFile of) => new(of.Flat, of.Config, of.Path, folder, form, Today);
        var item = items[0];
        var context = ContextOf(item);
        switch (action.Does)
        {
            case ListActions.SetKind:
                // Each item is filled from its own values; one that refuses stops the action before anything is written.
                var sets = new List<(ItemFile Item, IReadOnlyDictionary<string, JsonNode?> Set)>();
                foreach (var each in items)
                {
                    var (set, refused) = ActionValues.Set(action.Set, ContextOf(each), action.Name);
                    if (refused is not null)
                    {
                        Refuse(refused);
                        return;
                    }

                    sets.Add((each, set!));
                }

                SetFields(sets, action.Name);
                return;
            case ListActions.MoveKind:
                WhenAccepted(action, folder, how, pressed, forToolCaller, () => MoveItems(items, folder, action.To, action.Name));
                return;
            case ListActions.OpenKind:
                WhenAccepted(action, folder, how, pressed, forToolCaller, () => OpenTarget(item, action.Open));
                return;
            case ListActions.RunKind:
                StartRun(action, item, folder, context, forToolCaller);
                return;
            default:
                StartTerminal(action, item, folder, context, forToolCaller);
                return;
        }
    }

    /// <summary>
    /// An action that moves the item or opens something, given whether the consent file holds its acceptance
    /// (<paramref name="accepted"/>, read by <see cref="WhenAccepted"/>), acts now (<paramref name="act"/>; SPEC.md
    /// TK-7a.3) when the user accepted it before. Otherwise the first press says what it does in this list and does
    /// nothing; the same action run again, still the same in the file, accepts it, for good where the settings can
    /// be saved, and acts. A configuration that came from elsewhere or was rewritten so never moves an item or opens
    /// a program or an address at the first press. An acceptance is
    /// the user's own two presses: a run made through axKit Tools (<paramref name="forToolCaller"/>) is said and done the same
    /// way, the first saying and the second acting, but it never accepts the action for good, and neither does the
    /// user's one press after such a run: otherwise an AI assistant that ran a move or an open twice would accept it for
    /// every later press, unlike a run or a terminal action.
    /// </summary>
    private void AcceptedOrAsked(ConfiguredAction action, string mark, string how, bool pressed, bool forToolCaller, bool accepted, Action act)
    {
        if (accepted)
        {
            act();
            return;
        }

        if (_askedAction == mark)
        {
            _askedAction = null;
            if (!forToolCaller && !_askedActionForToolCaller)
            {
                AcceptAction(mark, action.Name, act);
                return;
            }

            act();
            return;
        }

        _askedAction = mark;
        _askedActionForToolCaller = forToolCaller;
        Announce($"{how} in this list now {action.Described}. {(pressed ? "Press it again" : "Choose it again")} to do it.", true);
    }

    /// <summary>
    /// A move or an open (SPEC.md TK-7a.3): <paramref name="act"/> at once for an action that does not ask first; else
    /// once the consent file has said whether the action as it is now was accepted (<see cref="AcceptedOrAsked"/>). The
    /// user's press reads the file off the window's thread (root rule 3), through <see cref="ItemForm.RunWork{T}"/>, with
    /// the list's configuration beside it; when the answer comes back, the configuration must still hold the very
    /// action (its mark), and the window must still show the same list and the same items (<see cref="McpTarget"/>, what
    /// a run's Yes compares), or nothing is done and <see cref="ActionNotDone"/> says so. A press while the read runs
    /// hears "Working…" and counts for nothing: it never becomes the second press that accepts, since it came before the
    /// first press was even answered. A run through axKit Tools reads the file here, in
    /// the run's click: what such a run does belongs to that click, whose doors judge it and say their refusal at once,
    /// and after an await it would act once the run was over.
    /// </summary>
    private void WhenAccepted(ConfiguredAction action, string folder, string how, bool pressed, bool forToolCaller, Action act)
    {
        if (!action.AsksFirst)
        {
            act();
            return;
        }

        var mark = ListActions.MarkText(folder, action);
        if (forToolCaller)
        {
            AcceptedOrAsked(action, mark, how, pressed, forToolCaller, ListActions.Accepted(AppPaths.ConsentFile, mark), act);
            return;
        }

        var list = _folder;
        var shown = McpTarget().Identity;
        Do(async () =>
        {
            var (ran, read) = await RunWork(ReadingState, () => (
                Accepted: ListActions.Accepted(AppPaths.ConsentFile, mark),
                Same: ListActions.Read(ItemFolder.ReadList(list)).Any(known => ListActions.MarkText(folder, known) == mark)));
            if (!ran || IsDisposed)
            {
                return;
            }

            if (!read.Same || _folder != list || McpTarget().Identity != shown)
            {
                // The action or what the window shows changed while the file was read (a key of the user's, an add
                // through axKit Tools, the list rewritten): nothing is done, and that is said, without interrupting.
                Announce(ActionNotDone(action.Name, accepted: false), false);
                return;
            }

            AcceptedOrAsked(action, mark, how, pressed, forToolCaller: false, read.Accepted, act);
        });
    }

    /// <summary>
    /// The action accepted for good (TK-7a.3, AF-7.2): an agreement in the consent file (bundle AX-11.5a), read again
    /// at every run, written off the window's thread (root rule 3) through <see cref="ItemForm.RunWork{T}"/>;
    /// <paramref name="then"/>, the action itself, once the file took it or refused it. One the file did not take is
    /// said (<see cref="Consent.NotKept"/>) before it, counts for this run, and asks again next time. The list and the
    /// items shown as it is asked (<see cref="McpTarget"/>, the same comparison as <see cref="WhenAccepted"/>'s) are
    /// compared again when the write comes back: shown no longer (an add through axKit Tools that selected its new item,
    /// a key of the user's), nothing is done, and <see cref="ActionNotDone"/> says so, with whether the acceptance is
    /// kept, since the file may hold it now. <paramref name="name"/> is the action's name, for those words.
    /// </summary>
    private void AcceptAction(string mark, string name, Action then) => Do(async () =>
    {
        var list = _folder;
        var shown = McpTarget().Identity;
        var (ran, kept) = await RunWork(ReadingState, () => ListActions.Accept(AppPaths.ConsentFile, mark, BundleInfo.Version, DateTime.Now));
        if (!ran || IsDisposed)
        {
            return;
        }

        if (_folder != list || McpTarget().Identity != shown)
        {
            Announce(ActionNotDone(name, kept), false);
            return;
        }

        if (!kept)
        {
            SettingsNotSaved(Consent.NotKept);
        }

        then();
    });

    /// <summary>
    /// What is said when an action asked for was dropped as the consent file came back (SPEC.md TK-7a.3): the window no
    /// longer showed the list and the item it was asked on, or the action changed in the file. Said without
    /// interrupting, since the user may be hearing the item they moved to. <paramref name="accepted"/>: the acceptance
    /// was written for good meanwhile, so the next run does it at once.
    /// </summary>
    private static string ActionNotDone(string name, bool accepted) =>
        $"{name} not done: the list or the item you are on changed meanwhile" + (accepted ? ". It is accepted: run it again to do it" : string.Empty);

    /// <summary>A set action (RP-8.1): the fields written as one step, of one item ("Priority high: Priority: High") or of every selected one ("Priority high: 3 items", TK-4.7).</summary>
    private void SetFields(IReadOnlyList<(ItemFile Item, IReadOnlyDictionary<string, JsonNode?> Set)> sets, string name)
    {
        if (!sets.All(one => CheckFresh(one.Item.Path, one.Item.Text)))
        {
            return;
        }

        // Each value checked against its field's type (ItemChange, forms-framework.md AF-15): one refusal stops them all.
        var parts = new List<FileChange>();
        foreach (var (item, set) in sets)
        {
            var changed = ActionKeys.ApplySet(item.Document, set);
            if (changed.Item is null)
            {
                Refuse($"{name}: nothing was set. {changed.Refused}");
                return;
            }

            parts.Add(FileChange.Write(item.Path, item.Text, item.TextWith(changed.Item)));
        }

        var said = sets.Count == 1 ? $"{name}: {ActionKeys.SpokenSet(sets[0].Set)}" : $"{name}: {ManyItems.Items(sets.Count)}";
        Commit(new Step(parts, said), SelectedKey());
    }

    /// <summary>
    /// A move action (RP-8.1): to the list at the path from the items' own list, the links following (IA-D3); one
    /// item, or every selected one as one step (TK-4.7, <see cref="CommitMoves"/>).
    /// </summary>
    private void MoveItems(IReadOnlyList<ItemFile> items, string folder, string move, string name)
    {
        var target = Path.GetFullPath(Path.Combine(folder, move));
        var top = TopFolder.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!Directory.Exists(target) || !target.StartsWith(top, StringComparison.OrdinalIgnoreCase) || ItemFolder.IsArchive(TopFolder, target) || target.Equals(folder, StringComparison.OrdinalIgnoreCase))
        {
            Refuse($"No list to move to at {move}");
            return;
        }

        MoveItemsTo(items, target, name + ": ", made: null);
    }

    /// <summary>
    /// Items moved into the list at <paramref name="target"/>, the links following (IA-D3), as one step
    /// (<see cref="CommitMoves"/>): "Later: 3 items moved to Later" for an action, "Fix the tap moved to Later" for
    /// Move to a list. <paramref name="made"/> is the part that makes the list first, for a new one; its undo takes
    /// the list away again once the items are back. An item that is in that list already stays.
    /// </summary>
    private void MoveItemsTo(IReadOnlyList<ItemFile> items, string target, string saidStart, FileChange? made)
    {
        var moving = items.Where(item => !Path.GetDirectoryName(item.Path)!.Equals(target, StringComparison.OrdinalIgnoreCase)).ToList();
        if (moving.Count == 0)
        {
            Announce($"Already in {Path.GetFileName(target)}", true);
            return;
        }

        if (!moving.All(item => CheckFresh(item.Path, item.Text)))
        {
            return;
        }

        var what = moving.Count == 1 ? ItemFolder.NameOf(moving[0]) : ManyItems.Items(moving.Count);
        var select = KeyAfter([.. moving.Select(item => item.Path)]);
        var moves = new List<Func<List<FileChange>>>();
        if (made is not null)
        {
            moves.Add(() => [made]);
        }

        moves.AddRange(moving.Select(item => (Func<List<FileChange>>)(() =>
        {
            var to = ItemFiles.FreePath(target, Path.GetFileNameWithoutExtension(item.Path), ".json");
            var parts = new List<FileChange> { FileChange.Move(item.Path, to) };
            parts.AddRange(Links.AfterMove(ItemFolder.AllItems(TopFolder), item.Path, to));
            return parts;
        })));
        CommitMoves(moves, $"{saidStart}{what} moved to {Path.GetFileName(target)}", select);
    }

    /// <summary>An open action (RP-8.1): an app on the item's file, by its present verb or one it had before (<see cref="Dispatch.OfVerb"/>, bundle AX-1.1a: a list's "open": "claude" still starts axChatCloud), or a field's web address in the browser.</summary>
    private void OpenTarget(ItemFile item, string open)
    {
        if (Dispatch.OfVerb(open) is { } app)
        {
            // Security rule SR-66: Only in a folder on a drive of this computer does axTask start a shell.
            // A shell or Claude Code never on a folder off this computer (RP-8.1).
            if (ActionKeys.OpenRefusal(app.Verb, item.Path) is { } refused)
            {
                Announce(refused, true);
                return;
            }

            WindowMenu.Start(app.Verb, item.Path);
            return;
        }

        // The address is the item's own value, whether its list names the field or keeps it.
        var held = item.Flat.Has(open);
        var value = item.Flat.Text(open).Trim();
        if (value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || value.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            OpenUrl(value);
            return;
        }

        Announce(!held && item.Document.IndexOf(open) < 0 ? $"No field called {open}, and no app called that" : value.Length == 0 ? $"{open} is empty" : $"{open} holds no web address", true);
    }

    // ---- a command for axTerminal ----

    /// <summary>
    /// A terminal action (AF-4.5, AF-7.4): its command filled for the item and handed to a new axTerminal window in
    /// the action's folder, each part as an argument of its own; axTerminal makes the line for its shell and puts it
    /// into its command field. Nothing is sent: the user reads it there and presses Enter himself. Asked about
    /// before the first time and after any change of the action, as a program is (AF-7.2), and every time for a run
    /// through axKit Tools; only in a folder on a drive of this computer (security rule SR-66).
    /// </summary>
    private void StartTerminal(ConfiguredAction action, ItemFile item, string folder, ActionContext context, bool forToolCaller)
    {
        // TK-7a.3: an action key while an acceptance is read or written hears "Working…" and counts for nothing, so
        // that the command is never handed over twice, once here and once when the write comes back.
        if (RefusedWhileWorking())
        {
            return;
        }

        var (terminal, refused) = ActionValues.Terminal(action, context);
        if (terminal is null)
        {
            Refuse(refused ?? $"{action.Name} cannot be filled for this item");
            return;
        }

        // Security rule SR-66: Only in a folder on a drive of this computer does axTask start a shell.
        if (!Directory.Exists(terminal.Folder) || !LocalPaths.IsLocal(terminal.Folder))
        {
            Refuse($"{action.Name} would open axTerminal in {terminal.Folder}, which is not a folder on a drive of this computer");
            return;
        }

        void HandOver()
        {
            // A new axTerminal window with the command's parts as its arguments, which puts them into its command
            // field as one line for its shell and sends nothing (axTerminal's SPEC AT-1.5a). The start itself, of
            // axKit's own program file, is WindowMenu's, where its outside-call comment is (AF-7.7).
            WindowMenu.StartWith(Dispatch.AxTerminal, [terminal.Folder, TerminalCommandOption, .. terminal.Command]);
            Announce($"{action.Name} is in axTerminal's command field", true);
        }

        var mark = ListActions.MarkText(folder, action);
        // Security rule SR-62: An action of an axTask list that runs a program is asked about before its first run and again after any change to it.
        // Read on the window's thread, as for a program (StartRun): the question below is the first result of the
        // user's key, which a read on the pool would take from it.
        if (!forToolCaller && ListActions.Accepted(AppPaths.ConsentFile, mark))
        {
            HandOver();
            return;
        }

        // The AI caution first, and in the question's name, heard every time (bundle rule 11, AX-11.12).
        var text = new StringBuilder()
            .AppendLine("# Read this first").AppendLine()
            .AppendLine(AiCaution.Action).AppendLine()
            .AppendLine("# The action").AppendLine()
            .AppendLine($"It is in the file {Path.Combine(folder, ItemDocument.ListFile)}.")
            .AppendLine()
            .AppendLine($"{action.Name} {action.Described}.")
            .AppendLine()
            .AppendLine($"The folder axTerminal opens in: {terminal.Folder}")
            .AppendLine($"The command as it is for {ItemFolder.NameOf(item)}, one part on a line:");
        foreach (var part in terminal.Command)
        {
            text.AppendLine(DisplayText.VisibleCommand(part));
        }

        text.AppendLine().Append("axTerminal puts the command into its command field and does not send it: you read it there and press Enter yourself. axKit does not know what the command does or reaches. Sending it is your own choice.");
        ShowNotice(new Notice($"Put {action.Name} into axTerminal? {AiCaution.ActionShort}", text.ToString(),
        [
            new OverlayChoice("&Cancel", IsDefault: true, IsCancel: true),
            new OverlayChoice("Put it there &once", HandOver),
            new OverlayChoice("Put it there, and do not &ask again for this action", () => AcceptAction(mark, action.Name, HandOver)),
        ]).ByUser());
    }

    /// <summary>The option of axTerminal's command line after which every argument is a part of the command (axTerminal's SPEC AT-1.5a).</summary>
    private const string TerminalCommandOption = "--command";

    // ---- a program ----

    /// <summary>
    /// A run action (AF-3.2, AF-7): filled for the item, its program found, and then run at once when the user
    /// accepted this very action before, or asked about first. Every refusal comes before anything is started.
    /// </summary>
    private void StartRun(ConfiguredAction action, ItemFile item, string folder, ActionContext context, bool forToolCaller)
    {
        // TK-7a.3: an action key while an acceptance is read or written hears "Working…" and counts for nothing, so
        // that the question is never asked again over a yes that is being written.
        if (RefusedWhileWorking())
        {
            return;
        }

        var (run, refused) = ActionValues.Run(action, context);
        if (run is null)
        {
            Refuse(refused ?? $"{action.Name} cannot be filled for this item");
            return;
        }

        var (program, why) = ActionProgram.Find(run.Program, folder);
        if (program is null)
        {
            Refuse($"{action.Name} {why}");
            return;
        }

        // Security rule SR-66: Only in a folder on a drive of this computer does axTask start a shell.
        if (!Directory.Exists(run.Folder) || !LocalPaths.IsLocal(run.Folder))
        {
            Refuse($"{action.Name} would run in {run.Folder}, which is not a folder on a drive of this computer");
            return;
        }

        // Security rule SR-64: A list action takes the item's values as single arguments.
        var line = SystemPrograms.LineFor(program, run.Arguments);
        if (line.Refusal is { } unsafeFor)
        {
            Refuse($"{action.Name}: {unsafeFor}");
            return;
        }

        if (_running is { } other)
        {
            Refuse($"{other} is still running: Actions, Stop the running action ends it");
            return;
        }

        var mark = ListActions.MarkText(folder, action);
        // The consent file is read here, on the window's thread, and not through RunWork: the question below is the
        // first result of the user's key, and shown once a read on the pool came back it would come by itself, with the
        // chime and its keys held by time (AX-6.4). A run through axKit Tools reads nothing and is asked at once.
        // Security rule SR-62: An action of an axTask list that runs a program is asked about before its first run and again after any change to it.
        if (!forToolCaller && ListActions.Accepted(AppPaths.ConsentFile, mark))
        {
            RunNow(action, item, program, line, run);
            return;
        }

        // AF-7.2: asked before the first run on this computer, and again after any change to the action. Cancel is
        // where Enter is; running is never the default answer (bundle rule 11).
        var typedUnseen = action.Input is { } input && action.Fields.Any(field => field.Hidden && (ActionValues.Names(input) ?? []).Any(name => field.Title.Equals(ActionValues.FormFieldOf(name), StringComparison.OrdinalIgnoreCase)));
        // The AI caution first, and in the question's name, heard every time (bundle rule 11, AX-11.12).
        var text = new StringBuilder()
            .AppendLine("# Read this first").AppendLine()
            .AppendLine(AiCaution.Action).AppendLine()
            .AppendLine("# The action").AppendLine()
            .AppendLine($"It is in the file {Path.Combine(folder, ItemDocument.ListFile)}.")
            .AppendLine()
            .AppendLine($"{action.Name} {action.Described}.")
            .AppendLine()
            .AppendLine($"The program: {program}")
            .AppendLine($"The folder it runs in: {run.Folder}")
            .AppendLine(run.Arguments.Count == 0 ? "It gets no arguments." : $"Its arguments as they are for {ItemFolder.NameOf(item)}, one on a line:");
        foreach (var argument in run.Arguments)
        {
            text.AppendLine(DisplayText.VisibleCommand(argument));
        }

        if (run.Input is not null)
        {
            text.AppendLine().AppendLine(typedUnseen ? "Its input holds what you typed unseen, and is not shown." : "Its input:");
            if (!typedUnseen)
            {
                text.AppendLine(DisplayText.Visible(run.Input));
            }
        }

        if (run.Then.Count > 0)
        {
            text.AppendLine().AppendLine($"When the program ends without an error, the item gets: {ActionKeys.SpokenSet(run.Then)}.");
        }

        text.AppendLine().Append("axKit does not know what this program does or reaches. Running it is your own choice.");
        ShowNotice(new Notice($"Run {action.Name}? {AiCaution.ActionShort}", text.ToString(),
        [
            new OverlayChoice("&Cancel", IsDefault: true, IsCancel: true),
            new OverlayChoice("Run it &once", () => RunNow(action, item, program, line, run)),
            new OverlayChoice("Run it, and do not &ask again for this action", () => AcceptAction(mark, action.Name, () => RunNow(action, item, program, line, run))),
        ]).ByUser());
    }

    /// <summary>
    /// The program run to its end off the window's thread (AF-7.3, AF-7.6): "Running Answer" as it starts, then
    /// "Answer: done" with what its <c>then</c> set, or "Answer failed, exit code 1" with the sound of a failure and
    /// its output opened. One at a time; in a job that ends with the window; nothing of its output is logged.
    /// </summary>
    private async void RunNow(ConfiguredAction action, ItemFile item, string program, ProgramLine line, FilledRun run)
    {
        if (_running is { } other)
        {
            Refuse($"{other} is still running: Actions, Stop the running action ends it");
            return;
        }

        var name = action.Name;
        _running = name;
        SetPlace(PlaceText);
        var stop = _runStop = new CancellationTokenSource();
        var job = _actionJob ??= ChildJob.TryCreate();
        Announce($"Running {name}", true);
        Log.Info("An action of a list started a program");

        var utf8 = new UTF8Encoding(false);
        var start = new ProcessStartInfo(line.FileName, line.Arguments)
        {
            WorkingDirectory = run.Folder,
            StandardOutputEncoding = utf8,
            StandardErrorEncoding = utf8,
            StandardInputEncoding = utf8,
        };
        IReadOnlyList<string> input = run.Input is null ? [] : run.Input.ReplaceLineEndings("\n").Split('\n');
        ProcessResult? result = null;
        string? notStarted = null;
        var stopped = false;
        try
        {
            // Outside call, program, List actions: the program an action of the list's configuration names, found on
            // the search path or by its full path and never in the list's folder, with its arguments as a list;
            // asked about before its first run and after every change of the action (forms-framework.md AF-7.2).
            result = await Task.Run(() => ProcessRun.RunAsync(start, input, TimeSpan.FromSeconds(run.Seconds), stop.Token, process => job?.AddOrEnd(process)));
        }
        catch (OperationCanceledException)
        {
            stopped = true;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            notStarted = ex.Message;
        }

        _running = null;
        _runStop = null;
        stop.Dispose();
        if (IsDisposed)
        {
            return;
        }

        SetPlace(PlaceText);

        if (stopped)
        {
            Announce($"{name} stopped", true);
            return;
        }

        if (result is null)
        {
            EventDoor.Raise(EventKind.Failed);
            Announce($"{name} could not be started: {notStarted}", true);
            return;
        }

        var written = result.Printed + (result.Error.Length == 0 ? string.Empty : (result.Printed.Length == 0 ? string.Empty : "\r\n\r\n") + "What it wrote as errors:\r\n" + result.Error);
        _lastOutput = (name, written.Length <= OutputKept ? written : "(The start is cut: the last 64 KB.)\r\n" + written[^OutputKept..]);
        // Stopped at its time limit, the program did not end well whatever it wrote until then (the output kept above
        // is that part); one that ended by itself is judged by its own exit code.
        if (result.Stopped || result.ExitCode != 0)
        {
            EventDoor.Raise(EventKind.Failed);
            Announce(result.Stopped ? $"{name} was stopped after {run.Seconds} seconds, its time limit" : $"{name} failed, exit code {result.ExitCode}", true);
            ReadLastOutput();
            return;
        }

        // A program that ended well sounds as a finished command does everywhere, the done chime (the maintainer's
        // choice of 2026-11-21): it may have taken a while, and the user may be elsewhere in the window by then.
        EventDoor.Raise(EventKind.TurnDone);

        // AF-3.2: what the action sets once its program ended well, as one undo step, on the item as it is now.
        if (run.Then.Count > 0)
        {
            if (ItemFolder.ReadItem(item.Path) is not { ConfigProblem: null } now)
            {
                Announce($"{name}: done. Its item is no longer there to be changed, so nothing was set", true);
                return;
            }

            var changed = ActionKeys.ApplySet(now.Document, run.Then);
            if (changed.Item is null)
            {
                Announce($"{name}: done. Nothing was set: {changed.Refused}", true);
                return;
            }

            Commit(new Step([FileChange.Write(now.Path, now.Text, now.TextWith(changed.Item))], $"{name}: done. {ActionKeys.SpokenSet(run.Then)}"), SelectedKey());
            return;
        }

        Announce($"{name}: done", true);
    }

    /// <summary>Actions, Stop the running action (AF-7.6): the program ended with everything it started.</summary>
    private void StopAction()
    {
        if (_runStop is not { } stop || _running is null)
        {
            Refuse("No action is running");
            return;
        }

        stop.Cancel();
    }

    /// <summary>Context, Actions of this list, Read the last output (AF-7.3): what the last program wrote, read-only.</summary>
    private void ReadLastOutput()
    {
        if (_lastOutput is not { } last)
        {
            Refuse("No action has run a program in this window yet");
            return;
        }

        // Not ByUser (AX-6.4): it is also shown when a program the action started has ended, after an await.
        ShowNotice(Notice.Plain($"Output of {last.Name}", last.Text.Trim().Length == 0 ? "It wrote nothing." : DisplayText.Visible(last.Text)));
    }

    /// <summary>The programs the actions started end with the window.</summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _runStop?.Cancel();
        _actionJob?.Dispose();
        base.OnFormClosed(e);
    }
}
