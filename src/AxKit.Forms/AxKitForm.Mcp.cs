using System.Runtime.InteropServices;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Core.Mcp;
using static AxKit.Forms.User32;

namespace AxKit.Forms;

/// <summary>
/// The window's part of the access of axKit Tools (docs/axKit/mcp.md MC-6): its pipe started as it first shows, the axKit
/// menu's submenu axKit Tools, what the pipe reads of the window, and a command run through axKit Tools, with the question an
/// act command asks first. What the submenu's items do is <see cref="AxKitToolsSetup"/>'s, which the window holds. The pipe itself is <see cref="McpChannel"/>; the broker, which the AI client starts, is
/// <see cref="McpBroker"/>.
/// </summary>
public abstract partial class AxKitForm
{
    /// <summary>The app's verb (<see cref="Dispatch.Apps"/>): the command line's word for this window, and the app whose door of axKit Tools the window answers by. Every window's app is listed there (InventoryTests).</summary>
    protected internal string AppVerb => Dispatch.ByName(AppName)?.Verb ?? throw new InvalidOperationException($"{AppName} is not an app of Dispatch.Apps");

    /// <summary>Whether the window's app is sensitive (<see cref="App.Sensitive"/>): its door is in this window's memory alone, and nothing of its content enters the recent actions, a report or AI help.</summary>
    protected internal bool Sensitive => Dispatch.Of(AppVerb).Sensitive;

    /// <summary>
    /// A sensitive window's door of axKit Tools (<see cref="ToolsAccess"/> as a number, so that the pipe's thread reads
    /// it whole): closed at every start, opened by the user alone with the Session menu's command and its notice
    /// (<see cref="OpenSensitiveDoor"/>), closed by the same menu, by the window's hiding (<c>HotkeyForm.HideWindow</c>),
    /// by a session switch (<see cref="DoorOnSessionSwitch"/>) or the computer's sleep (<see cref="DoorOnPowerModeChanged"/>), by the app itself where it forgets what it holds
    /// (axPass's database: its locks, another database, an unlock; <see cref="CloseSensitiveDoorFor"/>) or by its end.
    /// Nothing else sets it: no file, no option, no tool. A standard window keeps none (its door is in the file).
    /// </summary>
    private volatile int _sensitiveDoor;

    /// <summary>The window's pipe, kept so that a sensitive window can stop it as its door closes; null while it serves none.</summary>
    private McpChannel? _channel;

    /// <summary>
    /// The window's door now, on any thread: a sensitive window's own, else its app's switches read from the file at
    /// this moment (MC-6.4). Read by the pipe at every request, off the window's thread; read on the window's thread
    /// for the title alone (<see cref="TitleFollowsDoor"/>, which says why and what it can cost).
    /// </summary>
    internal ToolsAccess ToolsDoor => Sensitive ? (ToolsAccess)_sensitiveDoor : McpAccess.Of(AppVerb);

    /// <summary>
    /// Opens a sensitive window's door (MC-4.6): called from one place alone, the answer of the notice "Open this window
    /// to axKit Tools?" that the user opened with the Session menu's command (<see cref="AxKitToolsSetup"/>;
    /// <c>SensitiveDoorTests</c> holds it so). The title says the door at once, and the pipe starts now; it lasts until
    /// the door closes or the window does.
    /// </summary>
    internal void OpenSensitiveDoor(ToolsAccess access)
    {
        // Security rule SR-3: A sensitive app (axPass, axClipboard, axChatLocal) is opened to axKit Tools only by the user's answer in its own window.
        if (!Sensitive || access == ToolsAccess.None)
        {
            throw new InvalidOperationException("Only a sensitive window's door is opened here, to read or to read and control.");
        }

        _sensitiveDoor = (int)access;
        TitleFollowsDoor();
        _channel ??= McpChannel.Start(this);
        PlaceForDoor();
        // The door closes when Windows locks, the user switches away or the computer sleeps (docs/axKit/mcp.md MC-4.6):
        // Windows' event comes on a thread of its own, and the close runs on the window's.
        Microsoft.Win32.SystemEvents.SessionSwitch -= DoorOnSessionSwitch;
        Microsoft.Win32.SystemEvents.SessionSwitch += DoorOnSessionSwitch;
        Microsoft.Win32.SystemEvents.PowerModeChanged -= DoorOnPowerModeChanged;
        Microsoft.Win32.SystemEvents.PowerModeChanged += DoorOnPowerModeChanged;
    }

    /// <summary>Closes a sensitive window's door: the title says "none" again, the pipe stops, and no program finds the window any more.</summary>
    internal void CloseSensitiveDoor()
    {
        Microsoft.Win32.SystemEvents.SessionSwitch -= DoorOnSessionSwitch;
        Microsoft.Win32.SystemEvents.PowerModeChanged -= DoorOnPowerModeChanged;
        _sensitiveDoor = (int)ToolsAccess.None;
        TitleFollowsDoor();
        _channel?.Stop();
        _channel = null;
        PlaceForDoor();
        DoorClosed();
    }

    /// <summary>
    /// Called as a sensitive window's door to axKit Tools has closed, however it closed: a conversation window drops an
    /// AI assistant's request that waits behind the message being typed (docs/axKit/mcp.md MC-7.3b). Nothing by default.
    /// </summary>
    private protected virtual void DoorClosed()
    {
    }

    /// <summary>
    /// A sensitive window's door closed by something other than the user's own Close (the window hid, Windows locked, an
    /// app forgot what it held: axPass's database locked, another opened, an unlock made): the same words in the log
    /// for each, the cause last, nothing said here. True when a door was open and closed, for an app that says so
    /// with what the moment says already (axPass at an unlock and at another database, PW-4.6). The window's thread only.
    /// </summary>
    protected internal bool CloseSensitiveDoorFor(string cause)
    {
        if (!SensitiveDoorOpen)
        {
            return false;
        }

        CloseSensitiveDoor();
        Log.Info("The door to axKit Tools closed: " + cause);
        return true;
    }

    /// <summary>Windows locked, the user switched to another account, or a remote session ended: the open door closes, as a sensitive window's door does when the user leaves the session (docs/axKit/mcp.md MC-4.6).</summary>
    private void DoorOnSessionSwitch(object? sender, Microsoft.Win32.SessionSwitchEventArgs e)
    {
        // Security rule SR-4: A sensitive window's open door closes when Windows locks.
        if (McpRun.SessionSwitchCloses(e.Reason.ToString()) is not { } cause || IsDisposed || !IsHandleCreated)
        {
            return;
        }

        try
        {
            BeginInvoke(() => CloseSensitiveDoorFor(cause));
        }
        catch (InvalidOperationException)
        {
            // The window closed as Windows locked: its door went with it.
        }
    }

    /// <summary>The computer went to sleep: the open door closes as at a session switch (<see cref="DoorOnSessionSwitch"/>), the cause from <see cref="McpRun.PowerModeCloses"/> (docs/axKit/mcp.md MC-4.6).</summary>
    private void DoorOnPowerModeChanged(object? sender, Microsoft.Win32.PowerModeChangedEventArgs e)
    {
        // Security rule SR-4: A sensitive window's open door closes when Windows locks.
        if (McpRun.PowerModeCloses(e.Mode.ToString()) is not { } cause || IsDisposed || !IsHandleCreated)
        {
            return;
        }

        try
        {
            BeginInvoke(() => CloseSensitiveDoorFor(cause));
        }
        catch (InvalidOperationException)
        {
            // The window closed as the computer went to sleep: its door went with it.
        }
    }

    /// <summary>
    /// A hotkey window on top of every program or not, as its door stands (<see cref="HotkeyWindow.OnTop"/>): kept up
    /// while its door is open, it is an ordinary window that another program lies over, so that no picture of that
    /// program (AI help's) holds it. Called by the door's own open and close alone; any other window is never on top.
    /// </summary>
    private void PlaceForDoor()
    {
        if (this is HotkeyForm)
        {
            // Security rule SR-37: A hotkey window is on top of other programs only while its door to axKit Tools is closed.
            TopMost = HotkeyWindow.OnTop(SensitiveDoorOpen);
        }
    }

    /// <summary>
    /// What this sensitive window holds that a program could read once its door opens, counted, with the window's own
    /// clearing of it (<see cref="DoorHolding"/>): the door's notice (<see cref="AxKitToolsSetup"/>) then says the
    /// count and offers to clear it first. Null, the default, for none; the one hook an app has into the notice,
    /// which no app builds itself.
    /// </summary>
    protected internal virtual DoorHolding? HoldingAtDoor => null;

    /// <summary>Whether a sensitive window's door is open (on the window's thread, for the menu).</summary>
    internal bool SensitiveDoorOpen => Sensitive && _sensitiveDoor != (int)ToolsAccess.None;

    /// <summary>
    /// The refusal of a window that serves no tool now, or null: a sensitive window whose door is closed, asked again
    /// where a request is answered in case one came as the door closed; and any window that holds a file or folder in
    /// axKit's own folders (<see cref="PlacesHeld"/>, MC-7.0a: the saved reports in axList, a settings file in an
    /// editor), whatever its app's switches say, by the pipe's judgement handed in (<see cref="PlaceRefusal"/>), so that
    /// nothing is judged here. On the window's thread, by every verb of the pipe; the pipe refuses such a window first on
    /// its own thread, the broker's hello too, so that it is left out of the list of windows and nothing of it is read or run.
    /// </summary>
    internal string? ClosedRefusal() =>
        Sensitive && _sensitiveDoor == (int)ToolsAccess.None ? McpRun.Closed(AppVerb)
        : PlaceRefusal();

    /// <summary>What the window said, kept for a program's <c>said</c>, dropped (<see cref="PlacesChanged"/>).</summary>
    private void DropSaidForTools() => _channel?.DropSaid();

    /// <summary>
    /// What axKit Tools see and run in this window (docs/axKit/app-kit.md AK-2.5): the command palette's entries, the
    /// settings and the recent lists among them, but those withheld from axKit Tools (AK-2.6, exception 3). One list
    /// for <c>axkit_window_commands</c> and <c>axkit_window_run</c>, so that the two and the palette never disagree.
    /// </summary>
    internal List<CommandPalette.MenuEntry> ToolEntries() =>
        CommandPalette.Entries(MainMenuStrip).Where(entry => CommandPalette.ForAxKitTools(entry.Item)).ToList();

    /// <summary>
    /// <c>axkit_window_run</c>, on the window's thread (docs/axKit/mcp.md MC-7): the refusals first (a sensitive window whose
    /// door closed, the app's control off, a notice or a Windows dialog the user has in hand, the user working in the window in front, a name
    /// that names no command or two, a key with no menu item, an item the menus do not offer now); then a command marked
    /// act asks the user (MC-7.3), and any other is posted to run as its menu item would, after the words that say who
    /// ran it (MC-7.5). Posted, so that the pipe's answer never waits on a command that shows a Windows dialog; the
    /// ticket finds what came of it (<see cref="McpAfterRun"/>). <paramref name="allowed"/> is the switch as the pipe's
    /// thread read it from the setting's file just before (MC-7.6), so that the window's thread never waits on the file.
    /// The palette's entries are searched (<see cref="ToolEntries"/>, AK-2.5): every menu item, a setting or a recent
    /// file among them, with its mark (an item with none is act, and asks); the switches of axKit Tools themselves are not there.
    /// </summary>
    internal (string? Error, string Label, bool Asked, int Ticket) McpRunCommand(string? name, string? menu, string client, bool allowed, string? text = null)
    {
        // MC-7.9: a text the field of one line could not take is refused before anything else is asked.
        if (McpRun.TextRefusal(text) is { } badText)
        {
            return (badText, string.Empty, false, 0);
        }

        // The gate's part that needs no command (docs/axKit/command-language.md section 3), asked before the menus
        // are read, since reading them fills the lists that fill as they open: the app, the switch, the key test, a
        // notice, a Windows dialog, the user's hands, in that order.
        var state = McpGateState(allowed);
        if (CommandGate.Window(CommandOrigin.ToolCaller, state) is { } held)
        {
            return (McpRefusal(held), string.Empty, false, 0);
        }

        var entries = ToolEntries();
        var (index, refusal) = McpRun.Find([.. entries.Select(entry => new McpCommandName(entry.Name, entry.Menu))], name, menu);
        if (refusal is not null)
        {
            return (refusal, string.Empty, false, 0);
        }

        // The entry is kept by its name and menus, never by its item: a recent or window
        // list makes its items again at every reading, and what runs later is found again then (ToolItem).
        var found = entries[index];
        var label = found.Name;
        var menus = found.Menu;
        // The cell of the table for this command's mark, with the same facts as above and the one fact of the command:
        // after the user's Deny, the same window asks no more for a minute, so that a client that asks again at once
        // does not wear the user down; per window, whichever client asks, since the
        // broker does not learn of the user's Deny (MC-7.3). The entry found is one axKit Tools may see and the menus
        // offer now, so the gate's other facts of a command are not set.
        var mark = CommandPalette.MarkOf(found.Item);
        var verdict = CommandGate.Decide(CommandOrigin.ToolCaller, mark, state with { DeniedLately = Environment.TickCount64 < _mcpRunDeniedUntil });
        if (verdict.Answer == CommandAnswer.Never)
        {
            return (McpRefusal(verdict.Why), label, false, 0);
        }

        // MC-7.0: the text of a command that takes a path (Command.TakesPath) is the path the window resolves it to
        // (ToolPaths.Resolve against McpTextFolder), judged before anything is asked or run (ToolPaths.Judge) and
        // refused, in the words of the rule it breaks, when it is a place axKit Tools never reach; else asked every
        // time, whatever the command's mark, and run as the full path the question shows:
        // what the user allows is what runs, wherever the window is by then. Every other command's text runs exactly as
        // typed ("6/3", "and/or", "%PATH%"); what it opens is judged where it opens (ToolDoor.PathCheck).
        var folder = McpTextFolder;
        var takesPath = text is not null && _commandItems.TryGetValue(found.Item, out var command) && command.TakesPath;
        if (takesPath && ToolPaths.RefusalOfText(text!, folder) is { } refusedPath)
        {
            return (refusedPath, label, false, 0);
        }

        var pathText = takesPath ? ToolPaths.Resolve(text!, folder) : null;
        if (verdict.Answer == CommandAnswer.AsksFirst || pathText is not null)
        {
            // What the command sends, as its definition declares it (MC-7.3a), read now and named in the question.
            AskToRunMcp(client, label, menus, CommandPalette.ActsOnSelection(found.Item), pathText ?? text, mark == CommandMark.Open, takesPath, CommandPalette.PayloadOf(found.Item));
            return (null, label, true, 0);
        }

        // MC-7.5a: a run that changes something is said where the user is. Behind another axKit window, that window
        // says it; behind anything else, it is not done, since NVDA does not speak a window behind and a chime names
        // nothing. A read is answered wherever the user is.
        // Security rule SR-15: A change run through axKit Tools in a window that is not in front is said in the axKit window in front.
        var heardIn = mark == CommandMark.Read ? 0 : HeardIn();
        if (heardIn == -1)
        {
            return (McpRun.NotHeard, label, false, 0);
        }

        var ticket = ++_mcpRunTickets;
        _mcpRun = (ticket, false, null, null);
        BeginInvoke(() =>
        {
            // The outcome is kept before the click, which may hold this thread in a Windows dialog. The user may have
            // started typing in the window between the check and now (MC-7.8).
            var notRun = WhyNotRunForMcp(allowed: true)
                ?? (McpRun.IsUserBusy(GetForegroundWindow() == Handle, UserIdleMs()) ? McpRun.UserWasBusy : null);
            var item = notRun is null ? ToolItem(label, menus) : null;
            notRun ??= item is null ? NotAvailableNow : null;
            // Where it is heard, asked again now: the user may have gone to another program since the request; and
            // said in the axKit window in front first, through a window message as a hand-over goes (MC-7.5a), or not
            // run when that window did not take the words.
            if (notRun is null && mark != CommandMark.Read && !SaidWhereHeard(HeardIn(), label, menus, client))
            {
                notRun = McpRun.NoLongerHeard;
                item = null;
            }

            _mcpRun = (ticket, true, notRun, null);
            if (item is not null)
            {
                RunForMcp(client, ToolRunState.Unasked, label, item, text, note =>
                {
                    if (_mcpRun.Ticket == ticket)
                    {
                        _mcpRun = (_mcpRun.Ticket, _mcpRun.Done, _mcpRun.NotRun, note);
                    }
                });
            }
        });
        return (null, label, false, ticket);
    }

    /// <summary>
    /// Where a change run for axKit Tools is heard (MC-7.5a): 0 when this window is in front, the handle of the axKit
    /// window in front (one of the bundle's visible windows, a test run's alone in a test run), or -1 when no axKit
    /// window is in front and the run is not done. The window in front is <see cref="BundleWindows.InFront"/>'s (a test
    /// run's hidden desktop has a stand-in for it).
    /// </summary>
    private nint HeardIn()
    {
        var front = BundleWindows.InFront();
        if (front == Handle)
        {
            return 0;
        }

        return front != 0 && BundleWindows.Visible().Any(window => window.Handle == front) ? front : -1;
    }

    /// <summary>
    /// A change for axKit Tools said where the user is (MC-7.5a): true when this window is in front (<paramref name="heardIn"/>
    /// 0; it says the run itself), or when the axKit window in front (its handle) took the words, through a window
    /// message as a hand-over goes; false when no axKit window is in front (-1) or the one in front did not take them
    /// (hung, or gone, or of a version before the door's words in its title, <see cref="BundleWindows.ShowsDoor"/>,
    /// which knows no "said" and whose axMedia took every verb as a play), and nothing is done then. A sensitive window
    /// is named there by its app alone and who ran it by fixed words (<see cref="McpRun.HeardInFront"/>): the window in
    /// front records the line. <paramref name="menus"/> is the command's menu path, empty for a typed tool's label.
    /// </summary>
    private bool SaidWhereHeard(nint heardIn, string label, string menus, string client) =>
        heardIn == 0 || heardIn > 0 && BundleWindows.ShowsDoor(heardIn) && AppMessage.SendTo(heardIn, AppName, AppMessage.Said, [McpRun.HeardInFront(AppName, Title, label, menus, client, Sensitive)]);

    /// <summary>
    /// The refusal of a typed tool's change, a field's focus or a drafted report, or null when it may go on: said
    /// where the user is (<see cref="SaidWhereHeard"/>), as a command's run is.
    /// </summary>
    private string? NotHeardRefusal(string label, string client)
    {
        var heardIn = HeardIn();
        return heardIn == -1 ? McpRun.NotHeard : SaidWhereHeard(heardIn, label, string.Empty, client) ? null : McpRun.NotTaken;
    }

    /// <summary>
    /// MC-7.9: the text of a run typed into the field the command asked for, and the field's main button pressed, as the
    /// user would: the notice the click opened with its field, at once or, for a command that opens it a moment later,
    /// after the messages already posted. <paramref name="noted"/> gets null when the text was used, else why not: the
    /// command asked for no text, or its field hides what is typed (a password), which axKit Tools never fill. Only the
    /// notice shown inside the run's click, recorded there (<see cref="_runNotice"/>, <see cref="Notice.ShownForRun"/>):
    /// a notice merely shown since the click would otherwise be taken for the click's, and on the pass after the
    /// posted messages that could be one that came by itself in between. A field of a control area
    /// may come a moment later and is filled on that pass. The fill is a part of <paramref name="client"/>'s run
    /// (<see cref="InToolRun"/>): what its answer sets off is the tool's. A field is filled only for the command that
    /// opened it, whose own second half its button runs (Find's search, a new folder's name, a filter); the field of
    /// the one notice whose answer chose another command, the command palette, is never the tool's.
    /// </summary>
    private void FillForMcp(string client, ToolRunState state, string text, IReadOnlyList<(ControlArea Area, Control? Shown)> before, Action<string?> noted, bool takesPath, bool again = true)
    {
        if (IsDisposed)
        {
            return;
        }

        // Security rule SR-112: The text of a run through axKit Tools is one line of at most 1000 characters.
        // No run starts while a notice is open (the gate's Notice): the one the click showed, and no other, is filled.
        if (NoticeOpen && Notice.ShownForRun(Overlay.Shown, _runNotice) is { Input: { } input })
        {
            if (input.Hidden)
            {
                noted(McpRun.TextHidden);
                return;
            }

            // As the area's Fill: no key of the user's, so it passes no hold; the notice holds against the user's keys.
            noted(null);
            InToolRun(client, state, () => Overlay.Fill(text));
            return;
        }

        // A field of the window's own the click put the focus in (axFile's address field, for Go to folder): the app
        // types the text there and runs what Enter in it runs. Only for a command that takes a path (MC-7.0), whose
        // text was judged and asked about as the path it is; another command's text is never typed there.
        if (takesPath && FillOwnFieldForRun(text) is { } fill)
        {
            noted(null);
            InToolRun(client, state, fill);
            return;
        }

        // A field in a window's control area (Go to line), only one that came with this click: a field already there
        // asks the user something (axChatCloud's question), which axKit Tools never answer.
        foreach (var area in ControlAreas())
        {
            var was = before.FirstOrDefault(seen => seen.Area == area).Shown;
            if (area.Current is TextBoxBase && area.Current != was)
            {
                noted(null);
                InToolRun(client, state, () => area.Fill(text));
                return;
            }
        }

        if (again && !NoticeOpen)
        {
            BeginInvoke(() => FillForMcp(client, state, text, before, noted, takesPath, again: false));
        }
        else
        {
            noted(McpRun.TextNotAsked);
        }
    }

    /// <summary>
    /// MC-7.9: what types a run's text into a field of the window's own that the run's click put the focus in, and runs
    /// what Enter there runs, as the user would (axFile's Go to folder, which takes a path, puts the focus in the address
    /// field above its list rather than opening a notice); null, the default, where the window has no such field or the
    /// focus is not in it. Asked only in the run of a command that takes a path (<see cref="Command.TakesPath"/>,
    /// MC-7.0), on the run's first pass, while the run's click and fill last.
    /// </summary>
    protected virtual Action? FillOwnFieldForRun(string text) => null;

    /// <summary>
    /// Called as every run through axKit Tools starts and again as its click and fill end, however they end: a window
    /// forgets here the mark it set in its own click for the run (axFile's Go to folder), so that the mark lasts that
    /// one run and no later run's text reaches its field.
    /// </summary>
    protected virtual void ClearRunField() { }

    /// <summary>MC-7.9: every control area of the window with what it shows now, taken before a run's click so that only a field the click opened is filled.</summary>
    private List<(ControlArea Area, Control? Shown)> ShownInAreas() => [.. ControlAreas().Select(area => (area, area.Current))];

    /// <summary>The window's control areas, wherever they sit among its controls.</summary>
    private IEnumerable<ControlArea> ControlAreas()
    {
        var pending = new Stack<Control>([this]);
        while (pending.Count > 0)
        {
            foreach (Control child in pending.Pop().Controls)
            {
                if (child is ControlArea area)
                {
                    yield return area;
                }
                else
                {
                    pending.Push(child);
                }
            }
        }
    }

    /// <summary>Why a run does not happen when its entry is no longer among the window's entries: disabled, renamed, or its list made anew without it.</summary>
    private const string NotAvailableNow = "its menu item is not available now";

    /// <summary>
    /// The item of the entry of that name and menus as the menus stand now, or null: found again at the moment a
    /// run happens, posted or after the user's Run, so that what is clicked is live, enabled and still what was named.
    /// </summary>
    private ToolStripMenuItem? ToolItem(string label, string menus) =>
        CommandPalette.Find(MainMenuStrip, label, menus) is { } entry && CommandPalette.ForAxKitTools(entry.Item) ? entry.Item : null;

    /// <summary>
    /// Why axKit Tools may not change anything in this window now, or null: a notice or a Windows dialog the user has in
    /// hand (MC-7.3), or the user working in the window in front (MC-7.8), since a change may move the caret, the focus
    /// or the selection as the user's own key would. A run and a typed data tool that changes (MC-8.3) both ask it.
    /// </summary>
    private string? McpChangeRefusal() =>
        // The gate's conditions of the window for axKit Tools, without the app and the switch, which a typed data tool
        // asks in its own order before this (McpApp): the key test (AX-8.12: nothing is carried out while the user
        // tries keys, a command through axKit Tools no more than a key's), a notice, a Windows dialog, the user's hands.
        CommandGate.Window(CommandOrigin.ToolCaller, McpGateState(allowed: true) with { AppServesNoToolCaller = false }) is { } held ? McpRefusal(held) : null;

    /// <summary>
    /// The facts of this window the gate asks for axKit Tools (<see cref="CommandGate.Window"/>), read once, on the
    /// window's thread: the app, the switch as the pipe's thread read it, the key test, a notice, a Windows dialog,
    /// and whether the user is working in the window in front. The first switch is not asked here: the pipe answers
    /// no request while it is off (<see cref="McpChannel"/>). The list of an AI's request
    /// that waits for the user's answer (<see cref="OfferedRequestShown"/>), or a request the window holds to show later
    /// (<see cref="OfferedRequestHeld"/>), is a notice to the gate (MC-7.3): further runs would otherwise go on in the
    /// window under the question.
    /// </summary>
    private CommandState McpGateState(bool allowed) => new()
    {
        // Condition 6: a sensitive window whose door closed after the pipe took the request, or a window on a place of
        // axKit's own (ClosedRefusal); a standard window's closed door is the pipe's own answer.
        AppServesNoToolCaller = ClosedRefusal() is not null,
        RunCommandsOff = !allowed,
        KeyTestRunning = KeyTestRunning,
        NoticeOpen = NoticeOpen || OfferedRequestShown || OfferedRequestHeld || ProgramAsks,
        DialogShowing = DialogShowing,
        UserBusy = McpRun.IsUserBusy(GetForegroundWindow() == Handle, UserIdleMs()),
    };

    /// <summary>
    /// Whether the program under this window waits on a question of its own (MC-7.3a):
    /// to the gate it is the window asking, as a notice is, so that no tool's run sends anything, an empty line
    /// included, while the program waits on the user's answer. False by default; axChatCloud says when Claude Code asks.
    /// </summary>
    protected virtual bool ProgramAsks => false;

    /// <summary>
    /// Whether the window holds an AI's request that <see cref="ShowOfferedRequest"/> took and has not shown yet, to
    /// show when its place comes back (axTerminal's screen view of a full-screen program, docs/axTerminal/SPEC.md
    /// AT-9.11) or when the user asks for it (a conversation window's request that waits behind the message being
    /// typed, MC-7.3b): to the gate it is the list that waits (MC-7.3), so that nothing runs and nothing more is asked
    /// before the user has answered it. False by default.
    /// </summary>
    protected virtual bool OfferedRequestHeld => false;

    /// <summary>
    /// The name, as axKit Tools may read it (without what the command would send), of the AI's request whose list waits
    /// for the user's answer now (<see cref="OfferedRequestShown"/>); null otherwise. For a window whose own view can come
    /// over that list (axTerminal's screen view, docs/axTerminal/SPEC.md AT-9.11), so that it can say a question waits
    /// behind it; the request itself, with its answer, stays the base's.
    /// </summary>
    protected string? OfferedRequestWaitingName => OfferedRequestShown ? _requestShown?.ToolName : null;

    /// <summary>The words of a refusal the gate gave axKit Tools in this window (<see cref="McpRun.Refusal"/>), a notice named by its title, the list of an AI's request by its own sentence, the program's question by its own.</summary>
    private string McpRefusal(CommandRefusal why) =>
        why == CommandRefusal.AppNeverRun && ClosedRefusal() is { } closed ? closed
        : why != CommandRefusal.Notice || NoticeOpen ? McpRun.Refusal(why, AppVerb, Overlay.Shown?.Title)
        : OfferedRequestShown || OfferedRequestHeld ? McpRun.RequestWaits
        : ProgramAsks ? McpRun.ProgramAsks
        : McpRun.Refusal(why, AppVerb, Overlay.Shown?.Title);

    /// <summary>
    /// MC-8: a typed data tool of this window's app (<see cref="McpTools.AppTools"/>), on the window's thread: the
    /// refusals every app shares first (a sensitive window whose door closed; a tool of another app; for a change, the
    /// app's control off as <paramref name="allowed"/> was read off this thread, then <see cref="McpChangeRefusal"/>),
    /// then the app's own <see cref="McpAppRequest"/>. The answer is an object the pipe writes as JSON, <c>error</c> for a refusal.
    /// </summary>
    internal object McpApp(string tool, System.Text.Json.Nodes.JsonObject arguments, string client, bool allowed)
    {
        if (ClosedRefusal() is { } refused)
        {
            return new { error = refused };
        }

        if (!McpTools.AppTools.TryGetValue(tool, out var appTool) || appTool.App != AppVerb)
        {
            return new { error = $"{AppName}'s window answers no tool {tool}." };
        }

        if (appTool.Changes)
        {
            if (!allowed)
            {
                return new { error = McpRun.ControlOff(AppVerb) };
            }

            if (McpChangeRefusal() is { } busy)
            {
                return new { error = busy };
            }

            // Said where the user is, as a command's run is (MC-7.5a).
            if (NotHeardRefusal(McpRun.ToolHeardLabel(tool), client) is { } unheard)
            {
                return new { error = unheard };
            }
        }

        return McpAppRequest(tool, arguments, client) ?? new { error = $"{AppName}'s window answers no tool {tool}." };
    }

    /// <summary>
    /// MC-8: what a window answers to a typed data tool of its app, on the window's thread, after the shared refusals of
    /// <see cref="McpApp"/>; null for a tool it does not answer. <paramref name="client"/> is the name the client
    /// gave, for the words that say who changed something (<see cref="McpRun.Speaker"/>); a window that changes
    /// something calls <see cref="ChimeForMcp"/> after its own announcement. An answer that takes a long read (many
    /// folders) is a <see cref="Task{Object}"/> started with what it needs taken on this thread; the pipe's thread
    /// waits for it (bundle rule 3).
    /// </summary>
    protected virtual object? McpAppRequest(string tool, System.Text.Json.Nodes.JsonObject arguments, string client) => null;

    /// <summary>
    /// MC-6.5: the text <c>axkit_window_text</c> reads, given the text field of this window that has the focus (null
    /// when the focus is in none): by default that field, which in an editor is the file and in an item window the field
    /// the user is in, else the window's first visible text of several lines. The console window's is its view, whatever
    /// has the focus (<see cref="ConsoleForm"/>).
    /// </summary>
    internal virtual TextBoxBase? McpMainText(TextBoxBase? focused) => focused ?? WindowReading.FirstVisibleText(this);

    /// <summary>MC-7.5: a change through axKit Tools in a window that is not in front chimes and flashes it on the taskbar, since NVDA does not speak a window behind; once for a burst.</summary>
    protected void ChimeForMcp()
    {
        if (GetForegroundWindow() != Handle && McpRun.Chimes(_mcpLastChime, Environment.TickCount64))
        {
            _mcpLastChime = Environment.TickCount64;
            EventDoor.Raise(EventKind.AiRan);
            FlashIfBehind();
        }
    }

    /// <summary>Until when a question a program would raise is refused without asking, after the user's No to one (milliseconds of <see cref="Environment.TickCount64"/>).</summary>
    private long _mcpRunDeniedUntil;

    /// <summary>
    /// The user's No to a question a program raised through axKit Tools: to a command's run (MC-7.3), to
    /// <c>axkit_open</c>'s "Open axList?" (MC-6.5a), or the Cancel of the report form with an AI assistant's draft
    /// (MC-9.11, <see cref="ReportFlow"/>). From now the window raises no such question for a minute, whichever client
    /// asks; the one place that starts the minute.
    /// </summary>
    internal void McpQuestionDenied()
    {
        // Security rule SR-13: After the user says no to a program's command.
        _mcpRunDeniedUntil = Environment.TickCount64 + 60_000;
    }

    /// <summary>
    /// Whether the minute after the user's No to a program's question runs (<see cref="McpQuestionDenied"/>): a window
    /// that keeps a program's requests in a line of its own drops them unasked while it does, as the gate refuses new ones.
    /// </summary>
    protected bool McpDeniedLately => Environment.TickCount64 < _mcpRunDeniedUntil;

    /// <summary>
    /// Why the window does not ask the user to open an app (MC-6.5a) and opens no drafted report (MC-9.11) now, or null:
    /// each is put before the user as a command that asks first is, and the gate decides it (<see cref="CommandGate.Question"/>):
    /// the window's conditions (the key test, a notice, a Windows dialog, the user's hands, MC-7.8), then the minute
    /// after the user's No (<see cref="McpQuestionDenied"/>), each in the gate's own words (<see cref="McpRefusal"/>).
    /// The door and the app's switches are asked by each caller before this.
    /// </summary>
    private string? McpQuestionRefusal() =>
        CommandGate.Question(McpGateState(allowed: true) with { AppServesNoToolCaller = false, DeniedLately = Environment.TickCount64 < _mcpRunDeniedUntil }) is { } held ? McpRefusal(held) : null;

    /// <summary>The last posted run (MC-7.1): its ticket, whether it was taken up, why it did not run (null when it ran), and why its text was not used (MC-7.9, null when it was or there was none).</summary>
    private (int Ticket, bool Done, string? NotRun, string? TextNote) _mcpRun;

    private int _mcpRunTickets;

    /// <summary>
    /// What a command left the window doing, for the run's answer: the notice it shows the user, or a Windows dialog; and
    /// for the run of <paramref name="ticket"/>, whether it ran (null while not known: not taken up yet, or another run
    /// came after it) and why not. First the door asked again (<see cref="ClosedRefusal"/>): a sensitive window whose
    /// door closed while the run's answer was listening answers the refusal with what came of
    /// <paramref name="ticket"/>'s run, which is the tool's own (it ran Hide), and nothing of the window: no notice,
    /// no Windows dialog.
    /// </summary>
    internal (string? Closed, string? Notice, string? NoticeText, bool Dialog, bool? Ran, string? NotRun, string? TextNote) McpAfterRun(int ticket)
    {
        if (ClosedRefusal() is { } closed)
        {
            var (closedRan, closedNotRun, closedNote) = McpRunOutcome(ticket);
            return (closed, null, null, false, closedRan, closedNotRun, closedNote);
        }

        var (ran, notRun, textNote) = McpRunOutcome(ticket);
        return (null, NoticeOpen ? Overlay.Shown?.Title : null, NoticeTextForAxKitTools, DialogShowing, ran, notRun, textNote);
    }

    /// <summary>What came of the posted run of <paramref name="ticket"/>: whether it ran (null while not known: not taken up yet, or another run came after it), why not, and what became of its text.</summary>
    private (bool? Ran, string? NotRun, string? TextNote) McpRunOutcome(int ticket)
    {
        var (current, done, notRun, textNote) = _mcpRun;
        bool? ran = current == ticket && done ? notRun is null : null;
        return (ran, ran == false ? notRun : null, ran == true ? textNote : null);
    }

    /// <summary>The open notice's text for an answer through axKit Tools; null while none is open or the open one is withheld from them (<see cref="Notice.NotForAxKitTools"/>).</summary>
    private string? NoticeTextForAxKitTools => NoticeOpen && Overlay.Shown is { NotForAxKitTools: false } shown ? shown.Text : null;

    /// <summary>
    /// Whether the open notice's text is withheld from axKit Tools (<see cref="Notice.NotForAxKitTools"/>): while it is,
    /// the text answer gives nothing of the window and what the window says is not kept for them (<c>McpChannel</c>).
    /// </summary>
    internal bool WithholdsFromAxKitTools => NoticeOpen && Overlay.Shown is { NotForAxKitTools: true } || WithheldRequestShown;

    // Security rule SR-106: What axKit Tools read of a window goes through one rule.
    /// <summary>
    /// What of <paramref name="control"/> axKit Tools may read: its name and its value as NVDA reads them, or null for
    /// what is withheld (MC-6.5). The one rule <c>axkit_window_text</c>, <c>_state</c>, <c>_list</c> and
    /// <c>_field</c> follow, on the window's thread:
    /// <list type="bullet">
    /// <item>the list of a question that shows what a command would send is read by its name without it, and no value;</item>
    /// <item>while a notice or such a question is withheld (<see cref="WithholdsFromAxKitTools"/>), no value;</item>
    /// <item>a hidden field is "protected";</item>
    /// <item>a text field that is not the window's text for the tools (<see cref="McpMainText"/>: the message field and the
    /// command field of a console window, a field of a notice there) gives its name alone, as the text answer gives it
    /// with its caret's line number and never its text.</item>
    /// </list>
    /// </summary>
    internal (string? Name, string? Value) ReadingForTools(Control control)
    {
        if (WithheldRequestShown && ReferenceEquals(control, _requestList))
        {
            return (_requestShown!.ToolName, null);
        }

        if (WithholdsFromAxKitTools)
        {
            return (control.AccessibleName, null);
        }

        if (control is TextBoxBase box && !WindowReading.IsSecret(box) && !ReferenceEquals(McpMainText(box), box))
        {
            return (control.AccessibleName, null);
        }

        return (control.AccessibleName, WindowReading.ValueOf(control));
    }

    /// <summary>
    /// Why a run that waited (posted, or asked of the user) does not run now, or null when it runs: checked again at the
    /// moment it would run, the door first, as every request asks it, without its full stop, since the reason follows
    /// "not run:".
    /// </summary>
    private string? WhyNotRunForMcp(bool allowed)
    {
        if (ClosedRefusal() is { } closed)
        {
            return closed.TrimEnd('.');
        }

        if (IsDisposed)
        {
            return "the window closed";
        }

        if (!allowed)
        {
            return McpRun.ControlTurnedOff;
        }

        if (NoticeOpen || DialogShowing || ProgramAsks)
        {
            return "the window showed the user a question first";
        }

        return KeyTestRunning ? "the user had started the window's key test" : null;
    }

    /// <summary>
    /// MC-7.5: the words that say who ran it, joined to what the command says next, then the item clicked as the menu
    /// would. A window that is not in front chimes and flashes on the taskbar as well, since NVDA does not speak the
    /// notifications of a window behind (<see cref="Raise"/>).
    /// </summary>
    private void RunForMcp(string client, ToolRunState state, string label, ToolStripMenuItem item, string? text = null, Action<string?>? noted = null)
    {
        IReadOnlyList<(ControlArea Area, Control? Shown)> before = ShownInAreas();
        // The notice the click shows is recorded as it is shown (ShowNotice); none before the click.
        _runNotice = null;
        // MC-7.0: only a command that takes a path has its text typed into a field of the window's own
        // (FillOwnFieldForRun): that text was judged and asked about as a path before the run; any other command's was not.
        var takesPath = _commandItems.TryGetValue(item, out var command) && command.TakesPath;
        // A window's mark of its own click for a run lasts that run alone: forgotten as every run starts and again as
        // its click and fill end, however they end.
        ClearRunField();
        try
        {
            // A notice the click opens holds though the command's code says ByUser for the user's key (ShowNotice asks
            // ClickedForToolCaller), and when the window is behind it waits there held, again from when the focus comes.
            InToolRun(client, state, () => ClickFor(CommandOrigin.ToolCaller, item, label, client, text));
            // A list or a field the click put into a control area was opened for axKit Tools, not by a key of the user's:
            // it holds its answering keys as everything does that arrives by itself (KeyHold, the one rule), from now and
            // again from when the focus comes to it, though the command's own code says hold: false, as it may for the
            // user's key (Go to line, the recent commands).
            foreach (var (area, shown) in before)
            {
                if (area.Current is not null && area.Current != shown)
                {
                    area.HoldAsArrived();
                }
            }

            if (text is not null)
            {
                FillForMcp(client, state, text, before, noted ?? (_ => { }), takesPath);
            }
        }
        finally
        {
            ClearRunField();
        }
    }

    /// <summary>
    /// The program whose run's click, or the fill of what that click opened (<see cref="FillForMcp"/>), runs on the
    /// window's thread now; null at every other moment. A command chosen while it is set (by the notice the run opened
    /// and the fill answered, a list's Enter, any way nobody thought of) is that program's, never the user's or the
    /// palette's: <see cref="ClickFor"/> asks the gate for it as the tool's. It holds for the run's own thread and
    /// time and no longer: a click posted, timed or awaited from inside a run takes the runner at the call and carries
    /// it (<c>InToolRun(runner, ...)</c> around the posted click, as the palette's Run does), or it runs after the
    /// flag was put back, as nobody's.
    /// </summary>
    private string? _toolRun;

    /// <summary>
    /// Runs <paramref name="act"/> as a part of <paramref name="client"/>'s run (<see cref="_toolRun"/>), the one before
    /// put back after it; and as a run of <paramref name="state"/> for the doors (<see cref="ToolScope"/>, docs/axKit/mcp.md
    /// MC-7): <see cref="ToolRunState.Unasked"/> for what a tool's call does by itself,
    /// <see cref="ToolRunState.Allowed"/> for a run the user allowed with Yes. The one place a run through axKit Tools is
    /// set (<c>ToolScopeTests</c>); a run of the same program and state already under way goes on as itself, so that a
    /// refusal is said once a run. A door's refusal is said in this window (<see cref="SayRefusal"/>).
    /// </summary>
    private void InToolRun(string client, ToolRunState state, Action act)
    {
        var outer = _toolRun;
        _toolRun = client;
        try
        {
            var run = ToolScope.Current is { } current && current.State == state && current.Client == client
                ? current
                : new ToolRun(state, client, SayRefusal);
            ToolScope.Run(run, () =>
            {
                act();
                return 0;
            });
        }
        finally
        {
            _toolRun = outer;
        }
    }

    /// <summary>A call through axKit Tools answered on this window's thread, as a run it was not asked about (<see cref="InToolRun"/>): every verb of <c>McpChannel</c> that may do more than read.</summary>
    internal T AsToolCall<T>(string client, Func<T> work)
    {
        T answer = default!;
        InToolRun(client, ToolRunState.Unasked, () => answer = work());
        return answer;
    }

    /// <summary>A door's refusal (<see cref="ToolDoor"/>), said in this window as the run's other words are, from whichever thread refused; nothing once the window is gone.</summary>
    private void SayRefusal(string words)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        try
        {
            BeginInvoke(() =>
            {
                if (!IsDisposed)
                {
                    Announce(words, true);
                }
            });
        }
        catch (InvalidOperationException)
        {
            // The window closed in between: nothing to say it in.
        }
    }

    /// <summary>The notice shown inside the last run's click for axKit Tools (<see cref="ClickedForToolCaller"/>, set by <see cref="ShowNotice"/>), the only one <see cref="FillForMcp"/> fills; null when the click showed none.</summary>
    private Notice? _runNotice;

    /// <summary>When a run in this window behind last chimed (<see cref="Environment.TickCount64"/>), -1 for never.</summary>
    private long _mcpLastChime = -1;

    /// <summary>
    /// MC-7.3: what a command of this window would act on now, for the question an act command asks and the check at the
    /// user's Run: the window's selection in a few words ("report.pdf in files"), empty when there is none. By default
    /// the focused control's name and, for a list, its selected item as NVDA reads it; the windows whose commands act on
    /// a selection say it themselves (axFile's selected entries, axOpen's program, axProcess's process or service,
    /// the item apps' row), with an identity of their own where the few words could name two things
    /// (axFile's full paths, the item apps' list and item file), which is what the user's Run compares.
    /// </summary>
    protected virtual RunTarget McpTarget()
    {
        if (FocusedControl() is not { } control)
        {
            return RunTarget.None;
        }

        var name = control.AccessibleName ?? string.Empty;
        return RunTarget.Of(control is ListBox && WindowReading.ValueOf(control) is { Length: > 0 } selected
            ? name.Length > 0 ? $"{selected}, in {name}" : selected
            : name);
    }

    /// <summary>
    /// The folder this window resolves a command's relative path against (MC-7.0): a tool's text is judged and asked
    /// as the full path it becomes there (<see cref="ToolPaths.Resolve"/>). Null, the default, for the process's
    /// current folder, which is what a plain <c>Path.GetFullPath</c> uses; axFile's is its folder shown, against which
    /// Go to folder and Move to folder resolve.
    /// </summary>
    protected virtual string? McpTextFolder => null;

    /// <summary>Milliseconds since the user's last key or mouse move in this session (<c>GetLastInputInfo</c>), -1 when Windows cannot tell.</summary>
    private static long UserIdleMs() => User32.IdleMilliseconds();

    /// <summary>
    /// MC-7.3: a command that acts outside the window (a delete, a push, a program started) is asked of the user first,
    /// in the window, unprompted, with Deny the default and Escape; only the user's Run runs it, once, and only while the
    /// switch is still on (read again off the window's thread), the entry of that name still among the window's entries
    /// (found again then, <see cref="ToolItem"/>) and the window's selection still the one the question named
    /// (<see cref="McpTarget"/>), for a command that acts on it (<paramref name="onSelection"/>,
    /// <see cref="CommandPalette.ActsOnSelection"/>); one that acts on none names no target and is never refused for
    /// a selection that moved.
    /// </summary>
    private void AskToRunMcp(string client, string label, string menu, bool onSelection, string? text, bool opens, bool takesPath, RunPayload? payload)
    {
        var sends = payload?.Words;
        // The control that has the focus now is the one the target was read from, and the one a Yes reads it from again.
        var asked = FocusedControl();
        RunTarget TargetNow() => onSelection ? McpTarget() : RunTarget.None;
        var target = TargetNow();

        // The user's Yes. The door is read first, off the window's thread; everything the run depends on (the target,
        // the payload, the path, the item) is read after that await, on the window's thread, with no await between the
        // comparison and the run, so that nothing can change in between.
        void Yes() => Do(async () =>
        {
            // Security rule SR-111: The door of axKit Tools is read at every request before anything of the window is read or done.
            // The user may have turned the app's control off while the question waited; the title says the door
            // as it was read, before anything runs.
            var door = await Task.Run(() => ToolsDoor);
            if (IsDisposed)
            {
                return;
            }

            TitleFollows(door);
            if (McpRun.TargetRefusal(target, TargetNow()) is { } changed)
            {
                Announce($"{label} not run: {changed}", true);
                return;
            }

            // What it sends is what the question said, or nothing runs (MC-7.3a): the field typed in meanwhile, the
            // arguments changed. The raw payloads are compared, never their words.
            if (McpRun.PayloadRefusal(payload, ToolItem(label, menu) is { } now ? CommandPalette.PayloadOf(now) : payload) is { } different)
            {
                Announce($"{label} not run: {different}", true);
                return;
            }

            // The path judged again at the user's Yes: a folder made a link to a place no tool reaches while the
            // question waited is refused now, by the same rules.
            if (takesPath && text is not null && ToolPaths.RefusalOfText(text, McpTextFolder) is { } refusedNow)
            {
                Announce(refusedNow, true);
                return;
            }

            var allowed = door == ToolsAccess.ReadAndControl;
            var reason = WhyNotRunForMcp(allowed);
            var item = reason is null ? ToolItem(label, menu) : null;
            if (item is null)
            {
                Announce($"{label} not run: {reason ?? NotAvailableNow}", true);
                return;
            }

            // The user's Yes: the run is allowed, and every door but the settings door passes.
            RunForMcp(client, ToolRunState.Allowed, label, item, text);
        });

        void No()
        {
            McpQuestionDenied();
            Announce($"{label} not run", true);
        }

        // Where the window has a place for it, the question is a list (MC-7.3): the window's content stays there to
        // read, and the list starts on the answer that only explains.
        // The question without what it sends: what axKit Tools read of it, and what the recent actions keep.
        var toolName = McpRun.AskName(client, label, menu, target.Shown, text, opens, AppName);
        var request = new OfferedRequest(McpRun.AskName(client, label, menu, target.Shown, text, opens, AppName, sends, target.Names), McpRun.AskText(client, label, menu, target.Shown, text, opens, AppName, sends, target.Names, target.Folder),
            McpRun.ExplainTitle, McpRun.ExplainText(client, label, menu, target.Shown, text, opens, sends, target.Names, target.Folder), McpRun.Answers, McpRun.Explain, McpRun.No, answer =>
            {
                if (answer != McpRun.Yes)
                {
                    No();
                    return;
                }

                // The list is gone and the bottom of the window has the focus: the control the question was asked from
                // gets it back first, so that McpTarget reads the same pane as when it was asked.
                if (asked is { IsDisposed: false, Visible: true, Enabled: true })
                {
                    asked.Select();
                }

                Yes();
            })
        {
            // Never what it would send: the recent actions go to AI help and the fuller report, and the payload may be
            // the user's own typing (a passphrase meant for Send without recording).
            Recorded = McpRun.QuestionRecorded(Sensitive, client, label, menu, opens, AppName, sends: payload is not null, toolName),
            // Security rule SR-107: Every question about a run through axKit Tools.
            // Every question about a tool's own run is the user's alone (MC-7.3a): the list, its text and its
            // explanation show the user what it would send, and the program that asked, which knows what it asked, reads the list
            // by its name without what it sends and nothing else of it.
            NotForAxKitTools = true,
            ToolName = toolName,
        };
        if (ShowOfferedRequest(request))
        {
            FlashIfBehind();
            return;
        }

        // Elsewhere a notice, with the offer's chime, name and order of answers; its text is the explanation. It is an
        // automation request that arrived by itself: the window base raises its sound by its kind and says the user's
        // word before it, as for every attention request (ShowNotice, RequestSound, RequestWord).
        // Its title is kept in the recent actions: in a sensitive window fixed words, without the run's text, the tool's
        // own name or a name of the user's (McpRun.AskTitleIn).
        var title = McpRun.AskTitleIn(Sensitive, client, label, menu, text);
        ShowNotice(new Notice(title, request.Text,
        [
            new OverlayChoice(McpRun.YesButton, () =>
            {
                // The order matters: CloseNotice gives the focus back to the control that had it before the question
                // (the notice rule, AxKitForm.Notices.cs: _focusBeforeNotice selected before CloseNotice returns, the
                // Yes being StaysOpen and outside any chain), so that McpTarget reads the same pane as when it was asked;
                // read with the notice still open, the focus would be on this button and the default target would differ.
                CloseNotice(null);
                Yes();
            }, StaysOpen: true),
            new OverlayChoice(McpRun.NoButton, No, IsDefault: true, IsCancel: true),
        ])
        {
            Kind = EventKind.AiAsksToRun,
            Recorded = title,
            // Security rule SR-107: Every question about a run through axKit Tools.
            // The question about a tool's own run is the user's alone (MC-7.3a): its text, which shows what it
            // would send, is never for axKit Tools to read.
            NotForAxKitTools = true,
        }.ByItself());
        FlashIfBehind();
    }

    /// <summary>
    /// What an AI asks the user to let happen, as a window shows it (MC-7.3): the list's name, read with every
    /// arrival; the text the read in full key (<see cref="BundleKeys.ReadInFull"/>) reads where a window reads it; the explanation the first answer opens; the answers,
    /// with which one explains and which one is No (Escape); and what a chosen answer other than Explain does, called
    /// once, after the list has gone.
    /// </summary>
    protected sealed record OfferedRequest(string Name, string Text, string ExplainTitle, string ExplainText, IReadOnlyList<string> Answers, int Explain, int No, Action<int> Answer)
    {
        /// <summary>What the window's recent actions keep of it, when not its <see cref="Name"/>: in a sensitive window the name without what the command would act on and without the run's text (<see cref="McpRun.AskRecorded"/>: the selected entry's title is the window's content; the text too is left out).</summary>
        public string? Recorded { get; init; }

        /// <summary>
        /// Whether the question shows what the command would send of the window's own (MC-7.3a): its list, its text read
        /// in full and its explanation are then the user's alone, and axKit Tools read the list by <see cref="ToolName"/>
        /// (<see cref="ReadingForTools"/>).
        /// </summary>
        public bool NotForAxKitTools { get; init; }

        /// <summary>The list's name as axKit Tools read it while <see cref="NotForAxKitTools"/>: the question without what it sends.</summary>
        public string? ToolName { get; init; }

        /// <summary>The explanation the first answer opens, as a notice, withheld from axKit Tools with the list.</summary>
        public Notice ExplainNotice() => (Notice.Plain(ExplainTitle, ExplainText) with { NotForAxKitTools = NotForAxKitTools }).ByUser();
    }

    /// <summary>
    /// Shows an AI's request as a list answered with the arrows. The console windows and the text editors show it at
    /// the bottom, with the conversation or the text above it still there to read; every other window, here, shows it
    /// over the whole window. False when the place is taken, and the request is asked in a notice instead.
    /// </summary>
    protected virtual bool ShowOfferedRequest(OfferedRequest request)
    {
        // A window with no section to leave in view (the user's decision of 2026-11-13): the same list over the whole
        // window, its sections hidden as for a notice, so that the arrows answer and Tab has nowhere else to go.
        var area = OverWindowArea();
        var before = FocusedControl();
        return ShowOfferedRequestIn(area, request, () =>
        {
            HideForNotice();
            area.BringToFront();
            PaintTheme(area);
            PerformLayout();
        }, () =>
        {
            ShowAfterNotice();
            PerformLayout();
            (before is { IsDisposed: false, Enabled: true } ? before : FocusTarget).Select();
        });
    }

    /// <summary>The list of an AI's request, or of a sensitive window's door question, over the whole window, made at the first; null in a window that never had one.</summary>
    private ControlArea? _overWindow;

    /// <summary>The area over the whole window (<see cref="_overWindow"/>), made the first time it is asked for.</summary>
    private ControlArea OverWindowArea()
    {
        if (_overWindow is null)
        {
            _overWindow = new ControlArea { Dock = DockStyle.Fill };
            Controls.Add(_overWindow);
        }

        return _overWindow;
    }

    /// <summary>
    /// A sensitive window's door question (docs/axKit/mcp.md MC-4.6; <see cref="AxKitToolsSetup"/>) as one list over the
    /// whole window, the way an AI's request is asked where a window has no place of its own (a question is a list,
    /// Enter goes forward, Escape back, any typed character reads it again, the list starting on the first answer).
    /// Its name is <paramref name="name"/>, what must be heard to answer; its rows the
    /// answers, then Read the details, which shows <paramref name="details"/> as a text and comes back to the list, and
    /// Cancel (Escape), which opens nothing. Held as everything is that the user did not open with a key a moment
    /// ago. False when the place is taken (a notice, a Windows dialog, a list already there), and nothing is asked.
    /// </summary>
    internal bool ShowDoorQuestion(string name, string details, IReadOnlyList<(string Answer, Action Act)> answers)
    {
        var area = OverWindowArea();
        if (area.Current is not null || NoticeOpen || DialogShowing)
        {
            return false;
        }

        var before = FocusedControl();
        var detailsRow = answers.Count;
        var cancelRow = answers.Count + 1;
        void Choose(int row)
        {
            if (row == detailsRow)
            {
                ShowNotice(Notice.Plain(McpAccess.DoorTitle, details).ByUser() with { Recorded = McpAccess.DoorTitle });
                return;
            }

            area.Clear();
            ShowAfterNotice();
            PerformLayout();
            (before is { IsDisposed: false, Enabled: true } ? before : FocusTarget).Select();
            if (row < answers.Count)
            {
                answers[row].Act();
            }
        }

        Recent.Add(RecentActionKind.Notice, McpAccess.DoorTitle, DateTime.UtcNow);
        area.ShowList(name, [.. answers.Select(answer => answer.Answer), McpAccess.DoorDetails, McpAccess.DoorCancel], 0, null, focus: true, hold: true, byItself: false,
            (chosen, _) => Choose(chosen), () => Choose(cancelRow), typed: () => Announce(EventKind.QuestionReadAgain, name, true));
        HideForNotice();
        area.BringToFront();
        PaintTheme(area);
        PerformLayout();
        return true;
    }

    /// <summary>Whether an AI's request covers the window now: its sections stay hidden when a notice over it closes (the explanation).</summary>
    private bool RequestOverWindow => _overWindow is { Current: not null };

    /// <summary>The area the list of an AI's request was last shown in (<see cref="ShowOfferedRequestIn"/>), and that list; both null once it is answered.</summary>
    private ControlArea? _requestArea;

    private Control? _requestList;

    /// <summary>
    /// Whether the list of an AI's request waits for the user's answer now, over the window or in a window's own
    /// place at the bottom: its area still shows that very list. The gate takes it for a notice
    /// (<see cref="McpGateState"/>), so that no run, change or further question through axKit Tools happens under it.
    /// </summary>
    private bool OfferedRequestShown => _requestList is not null && ReferenceEquals(_requestArea?.Current, _requestList);

    /// <summary>
    /// The control <paramref name="area"/> shows now is the question of something an AI asked for, waiting for the
    /// user's answer: <see cref="ShowOfferedRequestIn"/> says so for its list, and a window that shows such a question
    /// by its own code says so here (axChatCloud's line of offers, which asks an AI's request in its control area;
    /// without it that window's questions would not count for the gate). It counts until the area shows another
    /// control or none.
    /// </summary>
    protected void OfferedRequestShownIn(ControlArea area, OfferedRequest? request = null)
    {
        _requestArea = area;
        _requestList = area.Current;
        _requestShown = request;
    }

    /// <summary>The request whose list <see cref="_requestList"/> is, when the window said which (<see cref="OfferedRequestShownIn"/>): what of it axKit Tools may read.</summary>
    private OfferedRequest? _requestShown;

    /// <summary>Whether the list of a question that shows what a command would send waits now (<see cref="OfferedRequest.NotForAxKitTools"/>).</summary>
    private bool WithheldRequestShown => OfferedRequestShown && _requestShown is { NotForAxKitTools: true };

    /// <summary>The list of such a question while it waits, which axKit Tools read by its name without what it sends (<see cref="ReadingForTools"/>); null otherwise.</summary>
    internal Control? WithheldRequestList => WithheldRequestShown ? _requestList : null;

    /// <summary>
    /// The request as a list in <paramref name="area"/>, starting on Explain, with the offer's chime and a moment in
    /// which the answering keys do nothing. Explain opens the text as a notice with one button and comes back to the
    /// list (the notice rule); any other answer, or Escape for No, empties the area, calls <paramref name="closed"/>
    /// for the window to put its own control back, then the request's answer. False when the area or a notice is in use.
    /// <paramref name="atKey"/>: a request that waited behind the message being typed, shown now at the user's own Enter
    /// or key (docs/axKit/mcp.md MC-7.3b): no sound, since its sound was heard as it began to wait, and not the user's
    /// word, which goes before a list that arrived by itself alone (<see cref="QuestionOpening.Words"/>, arrived); the
    /// list is the same, held and charged as every list an AI made appear.
    /// <paramref name="besideReader"/>: for a list that arrives while the user reads the conversation and leaves the focus
    /// with him (a conversation window's, <see cref="QuestionOpening.StaysWithReader"/>), the key that goes to it, said
    /// with the kind in place of the user's word alone (<see cref="RequestWordBesideReader"/>); the list is shown without the focus then, held and charged the same, and its hold counts again when
    /// the focus reaches it. Null, as in every other window: the list takes the focus.
    /// </summary>
    protected bool ShowOfferedRequestIn(ControlArea area, OfferedRequest request, Action shown, Action closed, bool atKey = false, string? besideReader = null)
    {
        if (area.Current is not null || NoticeOpen || DialogShowing)
        {
            return false;
        }

        if (NoticeChime && !atKey)
        {
            RequestSound(EventKind.AiAsksToRun);
        }

        void Answer(int answer)
        {
            if (answer == request.Explain)
            {
                ShowNotice(request.ExplainNotice());
                return;
            }

            _requestArea = null;
            _requestList = null;
            area.Clear();
            closed();
            request.Answer(answer);
        }

        // As a notice is recorded (ShowNotice): a sensitive window's question by its fixed words, never by its name.
        Recent.Add(RecentActionKind.Notice, RecentActions.NoticeText(Sensitive, request.Name, request.Recorded), DateTime.UtcNow);
        // Every character typed in the list but Space reads the question again and moves nothing, as the door's question
        // does: a typed digit never jumps to "2. Yes, run it" (MC-7.3), whatever the user was typing when it arrived.
        // Said on the list, never through the window's Announce: the name carries what the run would send, and the
        // window's announcements go into the recent actions, which never hold it (Recorded above).
        // The list arrives by itself (byItself below): the user's word, "Attention", is said just before the focus moves
        // to it, and the focus then says its name, which starts with its kind, "Automation request: " (QuestionOpening;
        // the maintainer, 2026-12-20, "Every arriving list"); after what NVDA is reading, as nothing here cut it off
        // before. The word alone, never the name: it carries nothing of the request. Not before a request the user
        // brought up himself (atKey): nothing arrived in front of him then. The one fact (QuestionOpening.Arrived) is
        // the list's own byItself, true, and his key.
        // While the user reads the conversation the list arrives without the focus (besideReader, the maintainer's word of
        // 2026-12-22): its kind and the key that goes to it are said in place of the word, as the same kind, never interrupting.
        if (besideReader is null)
        {
            RequestWord(EventKind.AiAsksToRun, AskType.Automation, named: true, cuts: false, arrived: QuestionOpening.Arrived(byItself: true, atUsersCommand: atKey));
        }
        else
        {
            RequestWordBesideReader(EventKind.AiAsksToRun, AskType.Automation, background: false, besideReader, cuts: false);
        }

        // Security rule SR-39: The question that lets a program's command run is answered only by choosing an answer with Enter or Space.
        // Escape is No, and as every list that arrived by itself it takes two Escapes, the first saying so (leaving).
        area.ShowList(request.Name, request.Answers, request.Explain, null, focus: besideReader is null, hold: true, byItself: true, (chosen, _) => Answer(chosen), () => Answer(request.No),
            typed: () => EventDoor.SayOn(EventKind.QuestionReadAgain, area, request.Name, true), leaving: Leaving.Declines);
        OfferedRequestShownIn(area, request);
        shown();
        return true;
    }

    /// <summary>The window flashed on the taskbar until it comes to the front, when it is not in front: a notice an AI assistant caused waits for the user there.</summary>
    protected internal void FlashIfBehind()
    {
        if (GetForegroundWindow() != Handle)
        {
            User32.FlashUntilForeground(Handle);
        }
    }

    /// <summary>What the items of the submenu axKit Tools do; made in the constructor (AxKitForm.cs).</summary>
    private readonly AxKitToolsSetup _axKitTools;

    /// <summary>A standard window's pipe, started as it first shows; a sensitive window starts its pipe only as the user opens its door (<see cref="OpenSensitiveDoor"/>).</summary>
    private void StartMcp()
    {
        if (!Sensitive)
        {
            _channel = McpChannel.Start(this);
        }
    }

    /// <summary>What the pipe's <c>state</c> reads (MC-6.5): the title, the notice and its text (its title alone for one withheld from axKit Tools, with <c>noticeWithheld</c> true), the status bar, whether a message of the user's waits (<c>messageWaits</c>), the focused control and its value, and the fields of a form the notice is (MC-7.10).</summary>
    internal object McpState()
    {
        var focused = Control.FromChildHandle(GetFocus());
        (string? focusName, string? focusValue) = focused is null || focused.FindForm() != this ? ((string?)null, (string?)null) : ReadingForTools(focused);
        return new
        {
            title = Title,
            notice = NoticeOpen ? Overlay.Shown?.Title : null,
            noticeText = NoticeTextForAxKitTools,
            // A withheld text is told apart from a notice without text.
            noticeWithheld = WithholdsFromAxKitTools ? true : (bool?)null,
            form = WithholdsFromAxKitTools ? null : OpenForm()?.Shown().Select(field => new { number = field.Number, name = field.Name, keys = field.Keys, kind = field.Kind, value = field.Value, focused = field.Focused }).ToArray(),
            status = StatusTexts(),
            // Whether a message of the user's waits, by its kind alone, never its text (MC-6.5; the maintainer, 2026-12-21):
            // the assistant reads it before a rebuild or a clear. A conversation window's alone, and never a sensitive
            // window's, which says nothing new.
            messageWaits = !Sensitive && this is ConversationForm conversation ? conversation.WaitingMessages?.Words : null,
            // What the text answer withholds, this withholds too (ReadingForTools): the caret's line of a notice withheld
            // from axKit Tools, of the message field and of the command field.
            focus = focused is null || focused.FindForm() != this ? null : new { name = focusName, value = focusValue },
        };
    }

    /// <summary>
    /// <c>axkit_draft_report</c> (MC-9.11), on the window's thread: the report form opened with the AI assistant's draft for the
    /// user to read, change and send, or cancel; the AI assistant never sends. Refused while the window's door is closed, while a notice or
    /// a Windows dialog is open or the key test runs, while the user works in the window in front (MC-7.8), and within the
    /// minute after the user's No to a question a program raised, which its own Cancel starts too
    /// (<see cref="McpQuestionRefusal"/>, <see cref="McpQuestionDenied"/>); held to
    /// the app's control: it fills the window's form, which a read never does. Never
    /// in a sensitive window, whose report holds nothing of its content (<c>AxKitForm.Report.cs</c>), whatever the door.
    /// </summary>
    internal object McpDraftReport(string? text, string? kind, string client, bool allowed)
    {
        if (ClosedRefusal() is { } refused)
        {
            return new { error = refused };
        }

        // Filling the window's report form is control of the window, not a read.
        if (!allowed)
        {
            return new { error = McpRun.ControlOff(AppVerb) };
        }

        // The report form of a sensitive window says that nothing of what it holds is in the report, and a draft by a
        // program that read the window could hold it; refused whatever the door.
        if (Sensitive)
        {
            return new { error = McpReport.SensitiveRefusal(AppName) };
        }

        // The draft's limits are asked here, by the window that shows it, so that a program that writes to the pipe
        // itself is held to them too.
        if (text is null || McpReport.Refusal(text) is not null)
        {
            return new { error = McpReport.Refusal(text) };
        }

        // The gate's conditions of the window, and the minute after the user's No to a question a program raised.
        if (McpQuestionRefusal() is { } held)
        {
            return new { error = held };
        }

        // Said where the user is, as a command's run is (MC-7.5a).
        if (NotHeardRefusal(McpRun.ToolHeardLabel(McpTools.DraftReport), client) is { } unheard)
        {
            return new { error = unheard };
        }

        if (!_reports.ShowReport(McpReport.Words(client, text), McpReport.Kind(kind), McpRun.Speaker(client)))
        {
            return new { error = McpRun.NoticeShown(Overlay.Shown?.Title) };
        }

        ChimeForMcp();
        FlashIfBehind();
        return new { opened = McpReport.Opened };
    }

    /// <summary>
    /// <c>axkit_open</c> of an app asked first (docs/axKit/mcp.md MC-6.5a), on the window's thread: the arguments checked
    /// again here, then the question "Open axList?" with the AI caution, what opening does and where, No first and the
    /// default, the user's word before it as before every attention request; Open starts the app as the Window menu does. Refused as a drafted report is (MC-7.8: a notice or a
    /// Windows dialog open, the key test, the user's hands, the minute after the user's No, which this question's No
    /// starts too); not held to the run switch, since nothing happens before
    /// the user's own Open. The door first, on the window's thread, as every request asks it.
    /// </summary>
    internal object McpAskToOpen(IReadOnlyList<string> arguments, string client)
    {
        if (ClosedRefusal() is { } refused)
        {
            return new { error = refused };
        }

        if (CommandGate.Window(CommandOrigin.ToolCaller, McpGateState(allowed: true) with { AppServesNoToolCaller = false }) is { } held)
        {
            return new { error = McpRefusal(held) };
        }

        var (checkedArguments, refusal) = McpTools.OpenArguments(arguments.Count > 0 ? arguments[0] : null, arguments.Count > 1 ? arguments[1] : null, Directory.Exists, File.Exists, McpTools.PassesLink, ToolPaths.Judge);
        if (checkedArguments is null)
        {
            return new { error = refusal };
        }

        // The minute after the user's No to a question a program raised (MC-7.3), asked once the arguments name what
        // would be asked about, as a run asks it after its command's name; the window's conditions with it, once more.
        if (McpQuestionRefusal() is { } denied)
        {
            return new { error = denied };
        }

        var app = Dispatch.Of(checkedArguments[0]);
        var path = checkedArguments.Length > 1 ? checkedArguments[1] : null;
        var who = McpRun.Speaker(client);
        var where = McpTools.OpenWhere(path);
        // A path a tool gave is asked about every time, with the full path and the app first (AiCaution.OpenPathAsked),
        // the caution's other sentences after it, who asks named again in axKit's words before them (OpenCautionFor),
        // never after the path's own; No stays first and the default. Who asks is named with the caution once, and
        // again by AiCaution.Again ("The assistant" for one that gave no name).
        var text = path is null
            ? $"{AiCaution.OpenAsked(who)}\n\n{AiCaution.Again(who)} asks to open {app.Name}{where}. This {McpTools.OpenMeans(app.Verb)}"
            : $"{AiCaution.OpenPathAsked(who, DisplayText.Visible(path), app.Name)} {AiCaution.OpenCautionFor(who)}\n\nThis {McpTools.OpenMeans(app.Verb)}";
        // A request to open an app, an attention request: its name from the one table (QuestionOpening.OpenAppName); the
        // window base raises its sound and says the user's word before it, as a notice that arrived by itself
        // (ShowNotice, RequestSound, RequestWord; the maintainer, 2026-12-21, "Yes, there too").
        ShowNotice(new Notice(QuestionOpening.OpenAppName(app.Name), text,
        [
            new OverlayChoice(McpRun.NotOpenButton, () =>
            {
                McpQuestionDenied();
                Announce($"{app.Name} not opened", true);
            }, IsDefault: true, IsCancel: true),
            new OverlayChoice(McpRun.OpenButton, () =>
            {
                // Judged again at the user's Open: a link made while the question waited, or a place no tool
                // reaches now, is refused by the same check, and nothing opens.
                var (again, refusedNow) = McpTools.OpenArguments(arguments.Count > 0 ? arguments[0] : null, arguments.Count > 1 ? arguments[1] : null, Directory.Exists, File.Exists, McpTools.PassesLink, ToolPaths.Judge);
                if (again is null)
                {
                    Announce(refusedNow ?? $"{app.Name} not opened", true);
                    return;
                }

                WindowMenu.StartWith(app.Verb, [.. again.Skip(1)], forTool: true);
            }),
        ])
        {
            // Security rule SR-107: Every question about a run through axKit Tools.
            // A question about the tool's own request is the user's alone: the tool knows what it asked, and reads
            // its title alone.
            NotForAxKitTools = true,
        }.ByItself());
        ChimeForMcp();
        FlashIfBehind();
        return new { asked = $"The user is asked in this {AppName} window whether to open {app.Name}{where}; it opens only if they choose Open." };
    }

    /// <summary>
    /// <c>axkit_open</c> of an app that needs no question (docs/axKit/mcp.md MC-6.5), on the window's thread: the
    /// arguments checked again here, and the app started as the Window menu starts one, by this window's process and
    /// not by the broker, whose process is a child of the AI assistant and ends with it where that assistant's processes are
    /// ended together (Claude Code over axChatCloud's stream). An app that is asked first is never started here: that is
    /// <see cref="McpAskToOpen"/>'s alone. Nothing of the window changes, so the gate is not asked; the door is,
    /// first, on the window's thread, as every request asks it. The start is refused within three seconds of the user's
    /// last key or mouse move, whichever window is in front (<see cref="McpTools.StartRefusal"/>): the gate's question
    /// of the user's hands is about this window in front, and the new window comes to the front wherever the user is.
    /// </summary>
    internal object McpStartApp(IReadOnlyList<string> arguments)
    {
        if (ClosedRefusal() is { } refused)
        {
            return new { error = refused };
        }

        var (checkedArguments, refusal) = McpTools.OpenArguments(arguments.Count > 0 ? arguments[0] : null, arguments.Count > 1 ? arguments[1] : null, Directory.Exists, File.Exists, McpTools.PassesLink, ToolPaths.Judge);
        if (checkedArguments is null)
        {
            return new { error = refusal };
        }

        if (McpTools.AsksFirst(checkedArguments[0], checkedArguments.Length > 1 ? checkedArguments[1] : null))
        {
            return new { error = "This app opens only after the user's yes: it is asked for, never started so." };
        }

        // Never under the user's hands, whichever window is in front (MC-6.5): the new window comes to the front.
        // Security rule SR-122: An app is started for a program's request to open it only when the user has pressed no key and moved no mouse for three seconds.
        if (McpTools.StartRefusal(UserIdleMs()) is { } busy)
        {
            return new { error = busy };
        }

        using var started = WindowMenu.StartKept(checkedArguments[0], [.. checkedArguments.Skip(1)]);
        if (started is null)
        {
            return new { error = "The app did not start." };
        }

        return new { opened = true };
    }

    /// <summary>The form the notice shown is (AX-8.10), or null.</summary>
    private FormControls? OpenForm() => NoticeOpen ? Overlay.Shown?.Custom as FormControls : null;

    // Security rule SR-112: The text of a run through axKit Tools is one line of at most 1000 characters.
    /// <summary>
    /// <c>axkit_window_field</c> (MC-7.10), on the window's thread: the focus put on one field of the form the window
    /// shows, by its key, number or name, its text selected when asked, after the words that say who moved it; never
    /// a value typed, a box checked or a button pressed, which stay the user's. Refused while the window's door is
    /// closed, while the app's control is off, without a form, and for the gate's other reasons but the notice, which
    /// here is the form itself: the key test, a Windows dialog, the user's hands.
    /// </summary>
    internal object McpFocusField(string? field, bool selectContents, string client, bool allowed)
    {
        if (ClosedRefusal() is { } refused)
        {
            return new { error = refused };
        }

        if (!allowed)
        {
            return new { error = McpRun.ControlOff(AppVerb) };
        }

        // The one rule of what a tool may read (ReadingForTools): a form under a withheld notice or question is not reached.
        if (WithholdsFromAxKitTools)
        {
            return new { error = McpChannel.WithheldWords };
        }

        // A request the window holds to ask later is the question that waits, as a shown one is (MC-7.3): no field of a
        // form over the window is reached meanwhile.
        if (OfferedRequestHeld)
        {
            return new { error = McpRun.RequestWaits };
        }

        if (OpenForm() is not { } form)
        {
            return new { error = McpRun.NoForm };
        }

        if (CommandGate.Window(CommandOrigin.ToolCaller, McpGateState(allowed: true) with { AppServesNoToolCaller = false, NoticeOpen = false }) is { } held)
        {
            return new { error = McpRefusal(held) };
        }

        if (string.IsNullOrWhiteSpace(field))
        {
            return new { error = McpRun.NoFieldNamed };
        }

        if (form.NameOfField(field) is not { } name)
        {
            return new { error = McpRun.NoSuchField(field) };
        }

        // Said where the user is, as a command's run is (MC-7.5a).
        if (NotHeardRefusal(McpRun.FieldHeardLabel(name), client) is { } unheard)
        {
            return new { error = unheard };
        }

        AnnounceBefore(McpRun.MovedTo(client, name));
        ChimeForMcp();
        form.Reach(field, selectContents);
        return new { focused = name };
    }

    /// <summary>
    /// axKit → axKit Tools ▸ (MC-6.1): what is kept in the file, in the bundle's menu, never an app's Options. In a
    /// standard app its two switches, checked from the file as the submenu opens (another window may have changed them);
    /// in a sensitive app, in their place, one item that says where its door is (the window's Session menu,
    /// <see cref="AddSessionDoor"/>). Then, in every app, the actions for all apps, Add axKit to Claude Code and Read the log.
    /// </summary>
    internal ToolStripMenuItem CreateMcpMenu()
    {
        // Never offered to axKit Tools, nor anything in it (docs/axKit/app-kit.md AK-2.6, exception 3): a program never
        // widens its own access.
        var menu = CommandPalette.NeverForAxKitTools(new ToolStripMenuItem("axKit &Tools"), WithheldReason.ToolsDoor);
        if (Sensitive)
        {
            // The maintainer's decision of 2026-12-03: what lasts for this window alone is in its Session menu, what is
            // kept for all sessions here. The item only says where the door is, and does nothing else.
            menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&" + SensitiveDoorWhere, null, (_, _) => Announce(SensitiveDoorWhere, true)), CommandMark.Read));
        }
        else
        {
            var read = CommandPalette.AsChoice(CommandPalette.Marked(new ToolStripMenuItem("axKit Tools can &read this app", null, (_, _) => _axKitTools.ToggleRead()), CommandMark.Act));
            var control = CommandPalette.AsChoice(CommandPalette.Marked(new ToolStripMenuItem("axKit Tools can &control this app", null, (_, _) => _axKitTools.ToggleControl()), CommandMark.Act));
            menu.DropDownItems.Add(read);
            menu.DropDownItems.Add(control);
            CommandPalette.RefreshedOnOpening(menu, () =>
            {
                var access = McpAccess.Of(AppVerb);
                read.Checked = access != ToolsAccess.None;
                control.Checked = access == ToolsAccess.ReadAndControl;
            });
        }

        menu.DropDownItems.Add(new ToolStripSeparator());
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Read on for &all apps", null, (_, _) => _axKitTools.ForAll(ToolsAccess.Read)), CommandMark.Act));
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Co&ntrol on for all apps", null, (_, _) => _axKitTools.ForAll(ToolsAccess.ReadAndControl)), CommandMark.Act));
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("O&ff for all apps", null, (_, _) => _axKitTools.ForAll(ToolsAccess.None)), CommandMark.Act));
        menu.DropDownItems.Add(new ToolStripSeparator());
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("A&dd axKit to Claude Code", null, (_, _) => _axKitTools.AddToClaudeCode()), CommandMark.Act));
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Read the &log", null, (_, _) => _axKitTools.ReadMcpLog()), CommandMark.Act));
        return menu;
    }

    /// <summary>
    /// What a sensitive app's axKit Tools submenu says in place of the two switches: where its door is, whatever its
    /// state (not the Open item, which the Session menu hides while the door is open).
    /// </summary>
    internal const string SensitiveDoorWhere = "This app is sensitive: its door to axKit Tools is in the Session menu";

    /// <summary>
    /// A sensitive window's door in its Session menu (MC-4.6; the maintainer's decision of 2026-12-03: "the session menu
    /// clearly states the scope of actions in it"): Open this window to axKit Tools while it is closed, Close this window
    /// to axKit Tools while it is open, after the window's own items and before its last group (Exit, or Hide and Quit),
    /// or first where Session has no group of its own (axClipboard). Marked act and withheld from the tools; the one place
    /// that makes them, from <see cref="PlaceMenuBar"/>. Their letter is T, or W where an item of that Session already
    /// has T (axChatLocal's Start the server).
    /// </summary>
    private void AddSessionDoor(ToolStripMenuItem session)
    {
        var letter = session.DropDownItems.OfType<ToolStripMenuItem>().Any(item => AccessLetter(item.Text) == 'T') ? "this &window to axKit Tools" : "this window to axKit &Tools";
        var open = CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem("Open " + letter, null, (_, _) => _axKitTools.OpenThisWindow()), CommandMark.Act), WithheldReason.ToolsDoor);
        var close = CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem("Close " + letter, null, (_, _) => _axKitTools.CloseThisWindow()), CommandMark.Act), WithheldReason.ToolsDoor);
        var last = session.DropDownItems.Cast<ToolStripItem>().ToList().FindLastIndex(item => item is ToolStripSeparator);
        if (last < 0)
        {
            session.DropDownItems.Insert(0, open);
            session.DropDownItems.Insert(1, close);
            session.DropDownItems.Insert(2, new ToolStripSeparator());
        }
        else
        {
            session.DropDownItems.Insert(last, new ToolStripSeparator());
            session.DropDownItems.Insert(last + 1, open);
            session.DropDownItems.Insert(last + 2, close);
        }

        CommandPalette.RefreshedOnOpening(session, () =>
        {
            open.Available = !SensitiveDoorOpen;
            close.Available = SensitiveDoorOpen;
        });
        open.Available = true;
        close.Available = false;
    }

    /// <summary>The letter a menu text marks with an ampersand, upper case; none for a text without one ("&amp;&amp;" is an ampersand, not a mark).</summary>
    private static char? AccessLetter(string? text)
    {
        var plain = (text ?? string.Empty).Replace("&&", string.Empty, StringComparison.Ordinal);
        var at = plain.IndexOf('&');
        return at >= 0 && at + 1 < plain.Length ? char.ToUpperInvariant(plain[at + 1]) : null;
    }

    /// <summary>The app's <see cref="Fail"/>, for the services the window holds.</summary>
    internal void ShowFailure(string message) => Fail(message);

}
