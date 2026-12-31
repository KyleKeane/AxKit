using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Core.Mcp;

namespace AxKit.Forms;

/// <summary>
/// The doors of axKit Tools set from a window (docs/axKit/mcp.md MC-6.1, MC-6.4): what the items of the axKit menu's
/// axKit Tools submenu do (this app's two switches; the actions for all apps; Add axKit to Claude Code; Read the log),
/// and of a sensitive window's Session menu (its door, opened and closed). The switches are the permission (the maintainer's decision of 2026-12-02): no
/// program is asked about one by one, and none is remembered. A window holds one of these (<c>AxKitForm.Mcp.cs</c>
/// makes the submenu and calls it). It keeps nothing itself: a standard app's switches are in the file
/// (<see cref="McpAccess"/>), a sensitive window's door in the window (<see cref="AxKitForm.OpenSensitiveDoor"/>); it
/// asks of the window its notices, its announcements and the consent. What a program reads and runs in the window
/// is in the window base.
/// </summary>
internal sealed class AxKitToolsSetup
{
    private readonly AxKitForm _form;

    public AxKitToolsSetup(AxKitForm form)
    {
        _form = form;
    }

    /// <summary>The window's app.</summary>
    private App App => Dispatch.Of(_form.AppVerb);

    /// <summary>axKit Tools can read this app: on, asked first with what it allows (MC-6.1); off, at once and said, control going with it.</summary>
    public void ToggleRead()
    {
        var now = McpAccess.Of(App.Verb);
        if (now == ToolsAccess.None)
        {
            AskRead(forAll: false, ToolsAccess.Read);
            return;
        }

        SetOne(McpAccess.ReadTurned(now));
    }

    /// <summary>
    /// axKit Tools can control this app (MC-7.2): with read on, on or off at once and said; with read off, the read
    /// notice first, since control implies read, and its Turn on opens both.
    /// </summary>
    public void ToggleControl()
    {
        var now = McpAccess.Of(App.Verb);
        if (now == ToolsAccess.None)
        {
            AskRead(forAll: false, ToolsAccess.ReadAndControl);
            return;
        }

        SetOne(McpAccess.ControlTurned(now));
    }

    /// <summary>
    /// Read on, Control on or Off for all apps: every standard app's door set to <paramref name="access"/> in one write,
    /// never a sensitive app's. Turning reading on where it was off anywhere asks first, as for one app; off, and
    /// control where every app reads already, at once and said.
    /// </summary>
    public void ForAll(ToolsAccess access)
    {
        if (access != ToolsAccess.None && !McpAccess.AllAtLeast(McpAccess.Load(), ToolsAccess.Read))
        {
            AskRead(forAll: true, access);
            return;
        }

        SetAll(access);
    }

    /// <summary>
    /// The notice before reading is turned on, for this app or for all (MC-6.1): the explanation, what it allows as it
    /// is, that every call is in the log, for all that the sensitive apps are not touched, and Add to Claude Code.
    /// <paramref name="access"/> is what Turn on sets: read, or read and control when the user asked for control.
    /// </summary>
    private void AskRead(bool forAll, ToolsAccess access)
    {
        var claude = ClaudeCodeProgram.Find(null);
        var control = access == ToolsAccess.ReadAndControl;
        var which = forAll ? "the axKit windows" : $"the {App.Name} windows";
        var lists = forAll || App.Verb == Dispatch.AxList ? " and add items to your axList lists" : string.Empty;
        // MC-7.2: control as it will be after Turn on.
        var runs = control
            ? $"Control is turned on with it, so such a program may also run the windows' commands{lists}, each said as it happens, a command that acts outside its window asked of you first."
            : $"The windows' commands are run{(lists.Length > 0 ? " and items added to your axList lists" : string.Empty)} only after you also turn on control ({(forAll ? "Control on for all apps, or axKit Tools can control this app in an app's window" : "axKit Tools can control this app")}), which is off.";
        var untouched = forAll ? $" {Dispatch.SensitiveNames("and")} are not touched: each is opened only in its own window, by you, with Session, Open this window to axKit Tools, until that window closes or hides." : string.Empty;
        var text = $"{McpAccess.Explanation}\n\n"
            + $"While it is on, any program that runs under your Windows account can read what {which} show (their text, lists and status) and open {(forAll ? "these apps" : App.Name)}: "
            + "an AI assistant such as Claude Code, and any other program of yours. No program is asked about one by one: this switch is the permission. "
            + $"{runs}{untouched} Every call is written in the log by the window that answered it, with the program that asked (axKit Tools, Read the log). "
            + "What an AI assistant does with what it reads is under its maker's terms, and it may send it to its maker's service.\n\n"
            + (claude is null
                ? "Claude Code was not found here, so Turn on only; then add axKit to your AI assistant with this command line:\n\n" + McpClaudeCode.AddCommandLine(PackageIdentity.ProgramPath!)
                : "Turn on and add to Claude Code also adds axKit to Claude Code for every folder; a new Claude session can then use it.");
        void TurnOn(bool addToClaude)
        {
            if (forAll ? SetAll(access) : SetOne(access))
            {
                if (addToClaude)
                {
                    AddToClaudeCode();
                }
            }
        }

        List<OverlayChoice> choices = claude is null
            ? [new OverlayChoice("&Turn on", () => TurnOn(addToClaude: false), IsDefault: true)]
            // The default never does the larger thing (AX-11.15): Turn on only first and Enter's; adding to Claude Code,
            // which runs Claude Code and writes its user-wide entry, is a button of its own.
            : [new OverlayChoice("Turn on &only", () => TurnOn(addToClaude: false), IsDefault: true), new OverlayChoice("&Turn on and add to Claude Code", () => TurnOn(addToClaude: true))];
        choices.Add(new OverlayChoice("&Cancel", IsCancel: true));
        // Nothing lies between the menu item (ToggleRead, ToggleControl, ForAll) and the notice: no wait, picker or post.
        _form.ShowNotice(new Notice(forAll ? "Let axKit Tools read all apps?" : $"Let axKit Tools read {App.Name}?", text, choices).ByUser(defaultLosesNothing: "the default, Turn on or Turn on only, sets only the switch the user's own menu item named, and the same item turns it off; it runs no program"));
    }

    /// <summary>This app's door written and said; false after the notice that says why not.</summary>
    private bool SetOne(ToolsAccess access)
    {
        try
        {
            McpAccess.Set(App.Verb, access);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            _form.ShowFailure("axKit Tools were not changed: " + ex.Message);
            return false;
        }

        // The title says the door before the words do (AX-9.6), and every other window's follows (OthersFollow).
        _form.TitleFollowsDoor();
        OthersFollow();
        _form.Announce(McpAccess.Said(App.Name, access), true);
        return true;
    }

    /// <summary>Every standard app's door written in one write and said; false after the notice that says why not.</summary>
    private bool SetAll(ToolsAccess access)
    {
        try
        {
            McpAccess.SetAll(access);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            _form.ShowFailure("axKit Tools were not changed: " + ex.Message);
            return false;
        }

        // This window's title says its door before the words do (AX-9.6), and every other window's follows
        // (OthersFollow); a sensitive window's door is not touched, and its title stays as it was.
        _form.TitleFollowsDoor();
        OthersFollow();
        _form.Announce(McpAccess.SaidForAll(access), true);
        return true;
    }

    /// <summary>
    /// Every other open window of the bundle told to set its title again from its own door (AX-9.6): one hand-over
    /// each (<see cref="AppMessage.Door"/>), which carries nothing and asks for no answer but its taking. Sent from a
    /// task, never from the window's thread: <see cref="AppMessage.SendTo"/> is a send that waits on the other
    /// window's thread to take it, at most five seconds, and none for a window that hangs. A window that is hidden (a
    /// hotkey window, axChatCloud put away) follows as it is shown again; one that does not take it, as it is activated
    /// or called. Sent only to a window whose title shows the door's words (<see cref="BundleWindows.ShowsDoor"/>): a
    /// window of a version before them knows no "door", and axMedia's took every verb as a play.
    /// </summary>
    private void OthersFollow()
    {
        var own = _form.Handle;
        _ = Task.Run(() =>
        {
            foreach (var window in BundleWindows.Visible().Where(window => window.Handle != own && BundleWindows.ShowsDoor(window.Handle)))
            {
                AppMessage.SendTo(window.Handle, AxKitWindows.AppOf(window.Title), AppMessage.Door, []);
            }
        });
    }

    /// <summary>
    /// Session, Open this window to axKit Tools (a sensitive app, MC-4.6): the question that names what the window
    /// holds, as one list over the window (<see cref="AxKitForm.ShowDoorQuestion"/>; a question is a list): its answers
    /// Read (the first, where the list starts) and Read and control, then Read the details (what opening it means for
    /// read and for read and control, and how it ends) and Cancel (Escape); Read or Read and control opens this
    /// window's door until it closes or hides, or the user closes it. The only way a sensitive window's door opens
    /// (<c>SensitiveDoorTests</c>). Its answering keys are held as for a question that came by itself, however it
    /// was opened.
    /// </summary>
    public void OpenThisWindow() => OpenThisWindow(changed: null);

    /// <summary>
    /// The question, with what the window holds that a program could read when the window says so
    /// (<see cref="AxKitForm.HoldingAtDoor"/>, axClipboard's history): its count, read now and again at the answer, and the
    /// four answers that clear it first or keep it. A history that changed meanwhile (its count, or its changes
    /// counted: a copy at the cap leaves the count as it was) opens nothing and clears nothing: the question comes
    /// again with <paramref name="changed"/> first.
    /// </summary>
    private void OpenThisWindow(string? changed)
    {
        var app = App;
        var holding = _form.HoldingAtDoor;
        var count = holding?.Count() ?? 0;
        var changes = holding?.Changes() ?? 0;
        // A hotkey window stays up while its door is open, though another program comes to the front (HotkeyForm),
        // and any hide closes the door: said here, where the door is opened.
        var staysUp = _form is HotkeyForm ? $" {app.Name} stays up while it is open to axKit Tools; hiding it closes it to them." : string.Empty;
        // What joins the holding while the door is open, in the window's own words, last of the paragraph (axClipboard's copies).
        var whileOpen = holding is null ? string.Empty : " " + holding.WhileOpen;
        var held = holding is null ? null : McpAccess.HeldAtDoor(holding.Noun, count);
        var text = (changed is null ? string.Empty : changed + "\n\n")
            + (held is null ? string.Empty : held + " ")
            + $"{app.Holds} While it is open, programs running as you can read what this window shows through axKit. "
            + "With Read and control they can also run this window's commands, each said as it runs. "
            + $"An AI assistant may send what it reads to its maker. It lasts until this window closes, hides, or you choose {McpRun.SessionClose}.{staysUp}{whileOpen}\n\n"
            + McpAccess.Explanation;
        void Open(ToolsAccess access, bool clear)
        {
            // The count and the changes asked again at the answer: an item copied meanwhile is not opened unheard.
            var now = holding?.Count() ?? 0;
            if (holding is not null && (now != count || holding.Changes() != changes))
            {
                OpenThisWindow(McpAccess.HeldChanged(holding.Noun, count, now));
                return;
            }

            // The window's own clearing, before the door opens: nothing of it is there when the first request comes.
            if (clear)
            {
                holding!.Clear();
            }

            _form.OpenSensitiveDoor(access);
            // After a clearing the door's words queue behind its "cleared" instead of cutting it off.
            _form.Announce(McpAccess.Said(app.Name, access), !clear);
        }

        // A plain list of answers, never a check box (the maintainer, 2026-12-03): the user hears and chooses whether
        // the history stays, every time; the list starts on the first, Escape opens nothing and clears nothing.
        var answers = McpAccess.DoorAnswers(holding?.Noun ?? string.Empty, count);
        List<(string Answer, Action Act)> rows = holding is null || count == 0
            ?
            [
                (answers[0], () => Open(ToolsAccess.Read, clear: false)),
                (answers[1], () => Open(ToolsAccess.ReadAndControl, clear: false)),
            ]
            :
            [
                (answers[0], () => Open(ToolsAccess.Read, clear: true)),
                (answers[1], () => Open(ToolsAccess.Read, clear: false)),
                (answers[2], () => Open(ToolsAccess.ReadAndControl, clear: true)),
                (answers[3], () => Open(ToolsAccess.ReadAndControl, clear: false)),
            ];
        if (!_form.ShowDoorQuestion(McpAccess.DoorName(changed, held, app.Holds ?? string.Empty), text, rows))
        {
            _form.Announce("Not asked: answer what the window shows first", true);
        }
    }

    /// <summary>Session, Close this window to axKit Tools: at once, and said; the window's pipe stops.</summary>
    public void CloseThisWindow()
    {
        _form.CloseSensitiveDoor();
        _form.Announce(McpAccess.Said(App.Name, ToolsAccess.None), true);
    }

    /// <summary>The title of Add axKit to Claude Code's reminder (AX-11.15): the bundle's, the same in every window.</summary>
    internal const string AddToClaudeCodeTitle = "Before axKit connects to Claude Code";

    /// <summary>
    /// MC-6.8: Claude Code's own <c>claude mcp add</c> for every folder, with this very AxKit.exe, an earlier entry removed
    /// first; off the window's thread, the result said. Never in a test run, whose windows must not touch the user's
    /// Claude Code settings.
    /// </summary>
    public void AddToClaudeCode()
    {
        if (AutomationEnvironment.Requested)
        {
            _form.Announce("Not in a test run: Claude Code's settings are the user's", true);
            return;
        }

        // AX-11.5, AX-11.15: this runs Claude Code's program too (claude mcp add), so an agreement for Claude Code comes
        // first, asked once for the bundle, since it is the same in every window; one an earlier version kept under this
        // window's own app counts here alone.
        if (!Consent.AddToClaudeCodeAgreed(AppPaths.ConsentFile, _form.ConsentApp)
            && !_form.HasConsent(ConsentTarget.AddToClaudeCode, AddToClaudeCodeTitle, "&Connect", AddToClaudeCode, () => _form.Announce("axKit not added to Claude Code", true), Consent.BundleApp))
        {
            return;
        }

        if (ClaudeCodeProgram.Find(null) is not { } claude)
        {
            _form.ShowNotice(Notice.Plain("Claude Code was not found",
                "Claude Code is not installed here, or not where axKit looks (the PATH, your .local\\bin folder and npm's folder, where axChatCloud looks too). Add axKit to your AI assistant with this command line:\n\n"
                + McpClaudeCode.AddCommandLine(PackageIdentity.ProgramPath!)));
            return;
        }

        var exe = PackageIdentity.ProgramPath!;
        _form.Announce("Adding axKit to Claude Code", true);
        _form.Do(async () =>
        {
            // The entries of before go first, the one under the bundle's old name too; either may be missing.
            await Task.Run(() => RunClaude(claude, McpClaudeCode.RemoveArguments(McpClaudeCode.OldServerName)));
            await Task.Run(() => RunClaude(claude, McpClaudeCode.RemoveArguments(McpClaudeCode.ServerName)));
            var (code, output) = await Task.Run(() => RunClaude(claude, McpClaudeCode.AddArguments(exe)));
            if (_form.IsDisposed)
            {
                return;
            }

            Log.Info($"claude mcp add: exit {code}");
            if (code == 0)
            {
                _form.Announce("axKit is added to Claude Code: a new Claude session can use it", true);
                return;
            }

            _form.ShowNotice(Notice.Plain("axKit was not added to Claude Code",
                $"Claude Code said: {output}\n\nThe command line, to run by hand:\n\n{McpClaudeCode.AddCommandLine(exe)}"));
        });
    }

    /// <summary>Claude Code run without a window, its arguments as a list (cmd for npm's claude.cmd), at most 30 seconds; its exit code and what it printed.</summary>
    private static (int Code, string Output) RunClaude(string claude, IReadOnlyList<string> arguments)
    {
        // Security rule SR-46: A batch file started through SystemPrograms.LineFor (Claude Code's, AI help's, the registration of axKit Tools', an axList action's) gets every argument quoted.
        // On the bundle's one rule: claude.cmd runs through cmd.exe with every argument quoted; a path cmd
        // would act on inside quotes too (an AxKit.exe under C:\100%) is refused rather than run, with the sentence
        // that names the character.
        // Adding axKit to Claude Code or taking it out is a setting of the user's: never through axKit Tools, allowed or not (ToolDoor).
        if (ToolDoor.SettingsCheck() is { } settings)
        {
            return (-1, settings);
        }

        var line = ClaudeCodeProgram.LineFor(claude, arguments);
        if (line.Refusal is { } refusal)
        {
            return (-1, refusal + " Or add axKit by hand with the command line shown.");
        }

        var start = new System.Diagnostics.ProcessStartInfo(line.FileName, line.Arguments)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        // The environment of every Claude Code axKit starts (MC-6.8): none of an outer session's CLAUDE variables.
        ClaudeCodeProgram.SetEnvironment(start);

        try
        {
            // Outside call, program, Claude Code: runs the user's Claude Code without a window for "claude mcp add" and
            // "claude mcp remove", so that Add axKit to Claude Code registers axKit Tools there (docs/axKit/mcp.md
            // MC-6.8).
            using var process = System.Diagnostics.Process.Start(start);
            if (process is null)
            {
                return (-1, "it did not start");
            }

            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(30_000))
            {
                process.Kill(entireProcessTree: true);
                return (-1, "it did not finish within 30 seconds");
            }

            var reads = Task.WhenAll(output, error);
            var text = reads.Wait(5000) ? (output.Result + "\n" + error.Result).Trim() : string.Empty;
            return (process.ExitCode, text.ReplaceLineEndings(" ").Trim());
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            return (-1, ex.Message);
        }
    }

    /// <summary>The audit log (MC-6.6) in axRead; said when there is none yet.</summary>
    public void ReadMcpLog()
    {
        if (!File.Exists(AppPaths.McpAuditFile))
        {
            _form.Announce("No program has called axKit Tools yet: the log is empty", true);
            return;
        }

        WindowMenu.Start(Dispatch.AxRead, AppPaths.McpAuditFile);
    }
}

/// <summary>
/// What a sensitive window holds that a program could read once its door opens, for the door's question: its name in
/// the question's words ("history"), its count as it stands, how many times it changed (compared with the count at the
/// answer), the window's own clearing of it, done before the door opens, and the sentence its details say of what
/// joins it while the door is open (<paramref name="WhileOpen"/>, the window's own words). <see cref="AxKitForm.HoldingAtDoor"/>;
/// axClipboard's alone today.
/// </summary>
public sealed record DoorHolding(string Noun, Func<int> Count, Func<long> Changes, Action Clear, string WhileOpen);
