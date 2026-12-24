using AxKit.Core;
using AxKit.Core.Events;

namespace AxKit.Forms;

public abstract partial class AxKitForm
{
    // ---- notices: the window's own dialogs, drawn inside the window (AX-7.2, AX-6.4) ----
    //
    // The one focus rule (docs/axKit/SPEC.md AX-6.5): when the first notice of a chain opens, the control that has the
    // focus is remembered; a notice opened from a notice's button, or shown while one is open, continues the chain;
    // when the last one closes, that control gets the focus back if it is still there and visible, and the window's
    // FocusTarget otherwise. Nothing else decides where the focus goes, and no window writes its own version.

    /// <summary>The control that had the focus when the first notice of a chain opened, and gets it back when the last one closes; null between chains.</summary>
    private Control? _focusBeforeNotice;

    /// <summary>Inside a notice button's action: a notice the action opens continues the chain, so nothing is remembered again and the hooks fire once.</summary>
    private bool _chaining;

    /// <summary>
    /// Whether a command of the user's is being handled now, in the same breath (docs/axKit/SPEC.md AX-6.4;
    /// <see cref="UserKeyMoment.IsUsers"/>): a key (<see cref="_userKey"/>'s Current, for its handling in the window's
    /// key dispatch, and its InInput for the rest of the key's message, a control's own key event included), a menu
    /// item picked by the user or clicked by the palette or a script (<see cref="WritePick"/>, for the rest of that
    /// message), or a posted command of the user's (<see cref="AsUsersCommand"/>). Never while a run through axKit
    /// Tools is on: <see cref="ClickedForToolCaller"/> (set by <see cref="ClickFor"/> around a click for a tool
    /// caller) or <see cref="_toolRun"/> (set by <see cref="InToolRun"/> around a run's click and the fill of what it
    /// opened); never inside a message another thread sent; never inside or after a modal loop; and false after an
    /// await, a post, a timer, the end of a program or an install: a notice made <see cref="Notice.ByUser"/> shown then
    /// holds as one that came by itself (<see cref="Notice.AsShown"/>).
    /// </summary>
    private bool UserMoment => _userKey.IsUsers(forTool: ClickedForToolCaller || _toolRun is not null);

    /// <summary>A command run for the user's own choice, posted (the palette's Enter, AX-10.4; a window key pressed in a menu, AX-6.6a): <see cref="UserMoment"/> for the length of <paramref name="run"/>.</summary>
    private void AsUsersCommand(Action run) => _userKey.AsCommand(run);

    /// <summary>A loop of Windows' own begins: the system menu (Alt+Space), and a move or a size from the keyboard.</summary>
    private const int WM_ENTERMENULOOP = 0x0211;

    private const int WM_ENTERSIZEMOVE = 0x0231;

    /// <summary>
    /// An error notice (the crash handler's report, <see cref="Fail"/>'s, an app's own error): shown inside the window
    /// like every other notice, and of the failure kind, so that an error sounds the same in every window.
    /// <paramref name="recorded"/>: its fixed words in the recent actions (<see cref="Notice.Recorded"/>).
    /// </summary>
    public void ShowError(string title, string message, string? recorded = null) => ShowNotice(Notice.Plain(title, message).ByItself() with { Kind = EventKind.Failed, Recorded = recorded });

    // ---- the attention requests: everything that asks the user by itself (docs/axKit/sounds.md; events.md EV-5.7) ----
    //
    // The one place every request that arrives by itself is raised at the door (rule 13): a question, a permission
    // request or an approval of a program, an AI assistant's automation request, its request to open an app, a notice
    // that arrived by itself, a failure told in a notice. Its sound by the request's own kind (RequestSound), then the
    // user's word as the same kind (RequestWord), then the focus reads the request's name. No notice and no window
    // composes its own sound or its own word: they ask here, at the moments they had before.

    /// <summary>
    /// The sound of an attention request, raised at the door by the request's own kind (<paramref name="kind"/>: the
    /// kind <see cref="QuestionOpening.EventOf"/> gives a program's question or an automation request, a notice's
    /// <see cref="Notice.Kind"/>). Each request keeps the sound it had, chosen by the maintainer's ear, with no part
    /// shared by the requests (his decision of 2026-12-21, docs/axKit/sounds.md). Whether it is raised at all (the
    /// chimes' switch, the louder alert in its place) is the caller's to say, as for every sound.
    /// </summary>
    protected void RequestSound(EventKind kind)
    {
        switch (kind)
        {
            case EventKind.ProgramAsks:
                // The kind has two sounds still (EV-3.3): a question shown in the window has the notice's.
                EventDoor.Raise(EventKind.ProgramAsks, EventSound.Notice);
                break;
            case EventKind.AiAsksToRun:
                EventDoor.Raise(EventKind.AiAsksToRun);
                break;
            case EventKind.Failed:
                EventDoor.Raise(EventKind.Failed);
                break;
            default:
                EventDoor.Raise(EventKind.NoticeByItself);
                break;
        }
    }

    /// <summary>
    /// The words just before the focus reaches an attention request (<see cref="QuestionOpening.Words"/>), raised at
    /// the door as the request's own kind (<paramref name="kind"/>), never as words of no kind: the user's word,
    /// "Attention" unless changed, read from the bundle's file at each request (<see cref="BundleSettings.ReadQuestionWord()"/>),
    /// alone before a name that says what the request is (<paramref name="named"/>), else with the kind of
    /// <paramref name="type"/>; the word only where <paramref name="arrived"/> (<see cref="QuestionOpening.Arrived"/>);
    /// interrupting when <paramref name="cuts"/>, after what NVDA is reading otherwise; nothing where
    /// <see cref="QuestionOpening.Said"/> says so. <paramref name="background"/>: a turn the program began by itself
    /// ("Attention about background work"). True when the words were said, for a caller's log.
    /// </summary>
    protected bool RequestWord(EventKind kind, AskType type, bool named, bool cuts, bool arrived, bool background = false)
    {
        var word = BundleSettings.ReadQuestionWord();
        if (!QuestionOpening.Said(word, named, cuts, arrived))
        {
            return false;
        }

        Announce(kind, QuestionOpening.Words(type, background, word, named, arrived), cuts);
        return true;
    }

    /// <summary>
    /// The words of a request that arrived by itself and left the focus where the user reads (a conversation window's;
    /// <see cref="QuestionOpening.BesideReader"/>, the maintainer, 2026-12-22): the user's word, the kind and the key
    /// that goes to it, <paramref name="key"/>, "Attention. Permission request. Tab goes to it", said always, since no
    /// focus reads the request then, unless the window hears it by its sound alone (<see cref="BesideReaderSoundAlone"/>),
    /// when nothing is said; raised as the request's own kind, like <see cref="RequestWord"/>.
    /// </summary>
    protected void RequestWordBesideReader(EventKind kind, AskType type, bool background, string key, bool cuts)
    {
        if (BesideReaderSoundAlone)
        {
            // Its sound, raised by its caller, is all that is heard (BesideReaderSoundAlone); the focus reads it once.
            Log.Info("Attention request: arrived beside the reader, its sound alone, no words");
            return;
        }

        Log.Info("Attention request: beside the reader, its kind and the key said");
        Announce(kind, QuestionOpening.BesideReader(type, background, BundleSettings.ReadQuestionWord(), key), cuts);
    }

    /// <summary>
    /// Whether a request that arrives while the user reads the conversation and leaves the focus with him is heard by its
    /// sound alone (axChatCloud SPEC.md D33, Arrival; the maintainer's decision of 2026-12-23: "the attention alert should
    /// not announce any speech and should just make the noise when it arrives. it should only read the question once
    /// when it gets focus"): no words as it arrives (<see cref="RequestWordBesideReader"/> says nothing), its sound
    /// again each time the window becomes the active one while it waits unvisited (the conversation window's
    /// <c>OnActivated</c>), and its name read once, when the focus reaches it. False in every other window, where the
    /// words are said.
    /// </summary>
    protected virtual bool BesideReaderSoundAlone => false;

    /// <summary>
    /// True in a window that a key of the user's pressed anywhere opened for one task (Add a task from anywhere, New
    /// template from the text, a hotkey window): the whole window is the answer to his own key, so the user's word,
    /// "Attention", is never said before a notice or a form it shows (the maintainer, 2026-12-21: "we should only
    /// use that word for dialogs within an app not for the global wizards"). The sound of a notice and its hold are
    /// as in every window; a request of an AI assistant keeps its word (<see cref="RequestWord"/> at its own place).
    /// </summary>
    protected virtual bool OpenedByGlobalKey => false;

    /// <summary>
    /// The one place a notice is shown; callers pass only its content. It adds the chime of a notice the user did
    /// not open, the focus in the notice, the hidden main controls, the blocked menu and window shortcuts, and
    /// Enter and Escape on the default and cancel buttons; the panel's Populate adds the key line made from the
    /// buttons and the hold of an unprompted notice. A notice shown while another is open replaces it. The axKit
    /// menu, in this project, calls it for the About sections.
    /// </summary>
    protected internal void ShowNotice(Notice notice)
    {
        // A notice that comes by itself in place of a question the user has not answered runs that question's cancel
        // first, as Escape would, and says which one it replaced: no queue of notices waiting behind one another.
        // Every held question with a cancel and a second choice, the requests through axKit Tools included.
        if (NoticeOpen && Overlay.Shown is { } shown && Notice.ReplacesUnanswered(shown, byItself: !_answeringNotice && !_chaining && _userKey.Current is null))
        {
            Log.Info("A notice came by itself in place of a question not answered: the question's cancel runs");
            var outer = _answeringNotice;
            _answeringNotice = true;
            try
            {
                notice = Notice.InPlaceOf(shown, notice, byItself: true);
            }
            finally
            {
                _answeringNotice = outer;
            }
        }

        // A notice holds its answering keys for a moment unless it is the first result of the user's own command
        // (Notice.ByUser), whose keys wait only until the keys that opened it are let go (the panel). It holds after all
        // when it cannot be the user's: shown while no key, menu pick or palette run of the user's is being handled
        // (UserMoment: after an await, a post, a timer, the end of a program), then with the chime, as one that came
        // by itself; opened from a notice's button or in the action after one closed (what follows an answer arrives
        // by itself, KeyHold rule 1); inside a command clicked through axKit Tools (MC-7.9), whose own code says ByUser
        // for the user's key; or after a Windows dialog the command ran (_userKey's LoopEnded).
        notice = Notice.AsShown(notice, followsAnswer: _answeringNotice || _chaining, forToolCaller: ClickedForToolCaller, afterModalLoop: _userKey.LoopEnded, userMoment: UserMoment);
        _matchesSpeak.Stop();
        // AX-8.12: a notice that arrives while a key is tested ends the test, so that its keys answer the notice.
        EndKeyTest();
        if (PutAway)
        {
            // Unheard and unseen now: shown again when the window is brought up (ShowNoticeRaisedWhilePutAway).
            _noticeWhilePutAway = true;
        }

        // A sensitive window records a notice by its fixed words or as "A notice", never by its title (MC-4.6).
        Recent.Add(RecentActionKind.Notice, RecentActions.NoticeText(Sensitive, notice.Title, notice.Recorded), DateTime.UtcNow);
        // A notice that arrived by itself is an attention request: it chimes, and the user's word comes before it. The
        // fact is one (QuestionOpening.Arrived): it came by itself, and it does not follow the user's own command
        // (Silent: shown again after a find, an update offer after his own check). The word, not the sound, also waits
        // for a notice shown at the user's own moment (Notice.WordBefore): an error that answers his key, and every
        // notice of a window his key pressed anywhere opened for one task (OpenedByGlobalKey).
        var arrived = QuestionOpening.Arrived(byItself: notice.Unprompted, atUsersCommand: notice.Silent);
        var wordBefore = Notice.WordBefore(notice, UserMoment || OpenedByGlobalKey);
        if (arrived && NoticeChime)
        {
            // The notice says which kind of event it is (Notice.Kind), and the request's sound is raised by it.
            RequestSound(notice.Kind);
        }

        if (!NoticeOpen && !_chaining)
        {
            _focusBeforeNotice = FocusedControl();
            // A list left for a notice while its own hold still ran gets its hold again when the focus comes back
            // (FocusBackAfterNotice).
            _chainHeld = _focusBeforeNotice?.Parent is ControlArea { Holding: true };
            OnNoticeOpened(_focusBeforeNotice);
        }

        _chainHeld |= !notice.OpenedByUser;
        NoticeOpen = true;
        Overlay.Populate(notice);
        // Shown inside a run's click through axKit Tools: the one notice the run's text may fill (FillForMcp).
        if (ClickedForToolCaller)
        {
            _runNotice = Overlay.Shown;
        }

        PaintTheme(Overlay);
        Overlay.Visible = true;
        Overlay.BringToFront();
        AcceptButton = Overlay.DefaultButton;
        CancelButton = Overlay.CancelButton;
        if (wordBefore)
        {
            // The user's word just before the focus reaches the notice, alone, since its title says what it is; after
            // what NVDA is reading. The focus then reads the notice.
            RequestWord(notice.Kind, AskType.Question, named: true, cuts: false, arrived: true);
        }

        Overlay.FocusStart();
        HideForNotice();
        if (MainMenuStrip is { } menu)
        {
            menu.Enabled = false;
        }

        PerformLayout();
    }

    private void OnNoticeChoice(OverlayChoice choice)
    {
        // Whatever the button's action shows follows an answer, and holds (ShowNotice).
        var outer = _answeringNotice;
        _answeringNotice = true;
        try
        {
            if (choice.StaysOpen)
            {
                choice.Action?.Invoke();
                return;
            }

            CloseNotice(choice.Action);
        }
        finally
        {
            _answeringNotice = outer;
        }
    }

    /// <summary>Inside a notice button's action, a StaysOpen one included: a notice it shows follows the user's answer and holds, whatever its maker said (<see cref="ShowNotice"/>).</summary>
    private bool _answeringNotice;

    /// <summary>
    /// Whether a notice of the chain that shows or showed last held its answering keys (any notice not
    /// <see cref="Notice.OpenedByUser"/>), or the list of a question area the chain was opened from still held its own
    /// when the first notice opened (the user had not heard it out): when the chain ends, the control that gets the
    /// focus back is told (<see cref="FocusBackAfterNotice"/>). False between chains.
    /// </summary>
    private bool _chainHeld;

    /// <summary>Closes the notice, runs <paramref name="then"/>, and gives the focus back unless the action opened the next notice of the chain or closed the window.</summary>
    protected internal void CloseNotice(Action? then)
    {
        if (!NoticeOpen)
        {
            return;
        }

        _matchesSpeak.Stop();
        NoticeOpen = false;
        ShowAfterNotice();
        if (RequestOverWindow)
        {
            // An AI's request still covers the window (its explanation just closed): the sections stay hidden under it.
            HideForNotice();
        }

        if (MainMenuStrip is { } menu)
        {
            menu.Enabled = true;
        }

        AcceptButton = null;
        CancelButton = null;
        PerformLayout();
        var outer = _chaining;
        _chaining = true;
        try
        {
            then?.Invoke();
        }
        finally
        {
            _chaining = outer;
        }

        // The action opened the next notice (the update's progress, an error, the changed-on-disk question after
        // Save): that one is showing now and the place from before carries over to it. A close inside an outer
        // close's action leaves the end of the chain to the outer one.
        if (IsDisposed || NoticeOpen || outer)
        {
            return;
        }

        // A progress notice another notice took the place of comes back with its Cancel, its bar where the work stands,
        // and says it; unless the work ended meanwhile (Notice.StillWanted), whose end its flow said as it came.
        if (Overlay.TakeCovered() is { } covered && covered.StillWanted?.Invoke() != false)
        {
            ShowCoveredAgain(covered);
            return;
        }

        OnNoticeClosed();
        var back = _focusBeforeNotice;
        _focusBeforeNotice = null;
        var held = _chainHeld;
        _chainHeld = false;
        if (ActiveControl is null || Overlay.Contains(ActiveControl))
        {
            var target = back is { IsDisposed: false, Visible: true, Enabled: true } ? back : FocusTarget;
            FocusBackAfterNotice(target, held, ReferenceEquals(target, back));
        }

        Overlay.Visible = false;
    }

    /// <summary>
    /// A progress notice (a download with its Cancel, <see cref="Notice.Progress"/>) shown again as the notice that
    /// covered it closes (<see cref="OverlayPanel.Covered"/>): the same record, so that its flow goes on moving its bar
    /// and finds it for its end; in the chain, so that the focus goes back where it was when the chain began; it holds
    /// its keys for a moment, as every notice that comes back by itself, so that the Enter that answered the notice
    /// over it, pressed twice, does not cancel. Once NVDA reads it, the window says where the work stands when that is
    /// known ("45 percent", <see cref="OverlayPanel.StandsWords"/>).
    /// </summary>
    private void ShowCoveredAgain(Notice covered, bool inChain = true)
    {
        if (inChain)
        {
            _chaining = true;
            try
            {
                ShowNotice(covered);
            }
            finally
            {
                _chaining = false;
            }
        }
        else
        {
            ShowNotice(covered);
        }

        BeginInvoke(() =>
        {
            if (NoticeOpen && ReferenceEquals(Overlay.Shown, covered) && Overlay.Percent >= 0)
            {
                Announce(OverlayPanel.StandsWords(Overlay.Percent), false);
            }
        });
    }

    /// <summary>
    /// A progress notice the command palette covered (<paramref name="covered"/>, taken as its Enter closed it), after
    /// the palette's command has run where the user was (AX-10.4): shown again as a notice of its own when the command
    /// opened none, kept under the one it opened otherwise, so that it comes back when that one closes; nothing when
    /// its work ended meanwhile (<see cref="Notice.StillWanted"/>).
    /// </summary>
    private void BringBackCovered(Notice? covered)
    {
        if (covered is null || IsDisposed || covered.StillWanted?.Invoke() == false)
        {
            return;
        }

        if (NoticeOpen)
        {
            Overlay.KeepCovered(covered);
            return;
        }

        ShowCoveredAgain(covered, inChain: false);
    }

    /// <summary>
    /// The focus handed back as the last notice of a chain closes (the one focus rule, AX-6.5), to
    /// <paramref name="target"/>: the control that had it when the chain opened (<paramref name="same"/>), or the
    /// window's FocusTarget when that is gone. <paramref name="held"/> when a notice of the chain held its keys. A
    /// list of a question area the user went from into notices of their own (Explain, a help text) and comes back to
    /// is the same list, heard before the user left it, and its hold is not started again
    /// (<see cref="ControlArea.FocusReturned"/>); every other arrival starts it, as the focus rule of KeyHold says,
    /// and so does this one when the list still held its keys as the user left it (<paramref name="held"/> then: a
    /// palette opened inside the hold and closed at once would otherwise give the list back with its hold run out).
    /// A conversation window adds the message field's hold after a notice that held.
    /// </summary>
    protected virtual void FocusBackAfterNotice(Control target, bool held, bool same)
    {
        if (!held && same && target.Parent is ControlArea area)
        {
            area.FocusReturned(() => target.Select());
            return;
        }

        target.Select();
    }

    /// <summary>
    /// Every key message of a control of the window passes here: a key down marks the user's moment, for the key a
    /// control takes as its own input before the window's <see cref="ProcessCmdKey"/> ever sees it (Enter and Escape
    /// in a question's list, ControlArea's input keys; <see cref="UserMoment"/>); a key up tells the notice, whose hold
    /// of a notice the user opened ends once no key is down (<see cref="OverlayPanel.KeyWentUp"/>, which is told the
    /// key, since a key-up NVDA may have sent counts only after Windows' repeat delay). The panel sees the
    /// key ups of its own controls; this one sees those that reach a control under it (a key whose down was sent before
    /// the notice opened, as the window scripts send their keys).
    /// </summary>
    protected override bool ProcessKeyPreview(ref Message m)
    {
        if (m.Msg is User32.WM_KEYDOWN or WM_SYSKEYDOWN)
        {
            _userKey.MarkInput();
        }

        if (NoticeOpen && m.Msg is User32.WM_KEYUP or WM_SYSKEYUP)
        {
            Overlay.KeyWentUp((Keys)(int)(m.WParam.ToInt64() & 0xFFFF));
        }

        return base.ProcessKeyPreview(ref m);
    }

    private const int WM_SYSKEYDOWN = 0x0104;

    private const int WM_SYSKEYUP = 0x0105;

    /// <summary>The innermost control with the focus, outside the notice and the menu bar; null when none has it.</summary>
    private Control? FocusedControl()
    {
        var control = ActiveControl;
        while (control is ContainerControl { ActiveControl: { } inner })
        {
            control = inner;
        }

        return control is null || control is ToolStrip || Overlay.Contains(control) ? null : control;
    }

    /// <summary>
    /// After a paste into an editable text (AX-7.3): the paste is the control's own, and this says it
    /// once the control has done it, "Pasted" or "Pasted, 3 lines" (<see cref="PasteWords"/>); the text itself is never
    /// read out, since it may be a password. A menu item that pastes calls it the same way.
    /// </summary>
    protected internal void SayPasteAfter(TextBoxBase box)
    {
        string? text = null;
        try
        {
            if (AxClipboard.ContainsText())
            {
                text = AxClipboard.GetText();
            }
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            // The clipboard is held by another program for a moment: the paste is the control's, so say it plainly.
            text = string.Empty;
        }

        var said = PasteWords(text, box.Multiline);
        BeginInvoke(() => Announce(EventKind.Done, said, true));
    }

    /// <summary>What a paste says: "Pasted"; "Pasted, 3 lines" for several into a text of several lines; "Nothing to paste as text" when the clipboard holds none (a picture, files).</summary>
    public static string PasteWords(string? text, bool multiline)
    {
        if (text is null)
        {
            return "Nothing to paste as text";
        }

        var lines = text.Replace("\r\n", "\n").TrimEnd('\n').Split('\n').Length;
        return multiline && lines > 1 ? $"Pasted, {lines} lines" : "Pasted";
    }

    /// <summary>
    /// A command that cannot act now (nothing selected, nothing to undo, not in this list): the refused sound and its
    /// words, said once, interrupting. The one way every window refuses (the maintainer's choice of 2026-11-25, "same
    /// everywhere").
    /// </summary>
    protected internal void Refuse(string said)
    {
        EventDoor.Raise(EventKind.Refused);
        Announce(EventKind.Refused, said, true);
    }

    /// <summary>A failed command's reason: one announcement, "Failed: ...", when it is one line; a notice with all of it when it is more (axFile AF-4.5).</summary>
    protected internal void Failed(string title, string text)
    {
        if (text.Contains('\n'))
        {
            ShowNotice(Notice.Plain(title, text).ByItself() with { Kind = EventKind.Failed });
        }
        else
        {
            Announce(EventKind.Failed, "Failed: " + text, true);
        }
    }

    /// <summary>
    /// A notice with one field (item-apps IA-5.1; axFile's Filter, New folder and Add a
    /// program, and axMedia's Go to time): <paramref name="refused"/>, when given, is asked before the button
    /// acts, its reason said and the notice kept; then <paramref name="act"/> with the text, the notice closed. A field
    /// that may be left empty passes <paramref name="required"/> false; <paramref name="emptyMessage"/> is what an empty
    /// required field says; <paramref name="hidden"/> makes a password field; <paramref name="cancel"/> is the cancel's
    /// label where &C is the button's. Like every notice it holds its Enter and Escape for a moment (what is typed
    /// goes in meanwhile), unless <paramref name="byUser"/>: a field the user's own command opens at once, as
    /// <see cref="Notice.ByUser"/>; <c>NoticeHoldTests</c> lists the callers. <paramref name="recorded"/>: its fixed
    /// words in the recent actions (<see cref="Notice.Recorded"/>). <paramref name="withheld"/>: the notice and its field
    /// are never given to axKit Tools (<see cref="Notice.NotForAxKitTools"/>), for a field that holds the user's own text.
    /// </summary>
    protected internal void AskText(string title, string text, string label, string name, string initial, string button, Action<string> act, Func<string, string?>? refused = null, bool required = true, string emptyMessage = "Type something first", bool hidden = false, string cancel = "&Cancel", bool byUser = false, string? recorded = null, bool withheld = false)
    {
        var notice = new Notice(title, text,
        [
            new OverlayChoice(button, () => act(Overlay.InputText), IsDefault: true),
            new OverlayChoice(cancel, IsCancel: true),
        ])
        {
            Input = new OverlayInput(label, name, initial, emptyMessage, Required: required, Hidden: hidden),
            Recorded = recorded,
            NotForAxKitTools = withheld,
            Accepts = refused is null ? null : () =>
            {
                if (refused(Overlay.InputText) is { } why)
                {
                    // The one way every window refuses (AX-7.3c): the sound with the words, inside a notice too.
                    Refuse(why);
                    return false;
                }

                return true;
            },
        };
        ShowNotice(byUser ? notice.ByUser() : notice);
    }

    /// <summary>
    /// A form (AX-8.10): a notice whose text is the form's explanation, with the window's <paramref name="controls"/>
    /// under it in Tab order, then <paramref name="button"/>, the default button, and Cancel. Whatever asks more than
    /// one thing for one action is asked this way, once, never as one question after another. The focus starts in
    /// the first control, ready to type, with the form's sound (AX-7.11), and after NVDA has read that control the
    /// window says the title and the one word "form": "Move 2 items, form". The explanation is not said at opening
    /// (the maintainer's wish of 2026-11-22, "just the essential info when the cursor moves"): the read in full key (<see cref="BundleKeys.ReadInFull"/>) reads it, and
    /// Shift+Tab from the first control goes to it. <paramref name="sayText"/> is for the two forms whose text is
    /// not how a form is used but what will happen, which must be heard: what a report sends and to whom, and what
    /// an action written in a file will do (bundle rule 11); there the text is said after the word. Enter
    /// presses the default button from a one-line box, a list or a check box, and makes a new line in a box of several
    /// lines (the text then says the keys itself, and no line made from the buttons follows it); Ctrl+Enter presses
    /// the default button from any control (<see cref="BundleKeys.MainAction"/>); Escape cancels and nothing is kept.
    /// <paramref name="missing"/>, asked before the button acts, names the control that still needs something and
    /// what to say: the focus goes there with the edge sound, and the form stays open. Like every notice it holds its
    /// Enter, Escape and Ctrl+Enter for a moment (what is typed goes in), unless <paramref name="byUser"/>: a form the
    /// user's own command opened at once (<see cref="Notice.ByUser"/>; <c>NoticeHoldTests</c> lists the callers).
    /// <paramref name="recorded"/>: the form's fixed words in the recent actions (<see cref="Notice.Recorded"/>), which
    /// a sensitive window gives every form. <paramref name="also"/>: a second button that acts as well, after the
    /// default one and before Cancel, pressed by its mnemonic with Alt or by Space, asked <paramref name="missing"/>
    /// first as the default is (axTemplate's form of a new template from the text, Add and stay in Templates beside Add
    /// and go back, docs/axTemplate/SPEC.md TP-4.11).
    /// </summary>
    protected internal void ShowForm(string title, string text, FormControls controls, string button, Action act, Func<(Control Field, string Said)?>? missing = null, Action? cancelled = null, bool sayText = false, bool byUser = false, string? recorded = null, (string Button, Action Act)? also = null)
    {
        // TP-5.5: the templates on Shift+F10 in its text fields, in an app whose templates have a check; off until
        // NVDA is heard reading the menu (three passes of 2026-11-24 heard nothing open), so that a form's field keeps
        // Windows' own menu meanwhile.
        if (FormTemplatesOn)
        {
            OfferTemplatesInForm(controls);
        }

        // The form's check, asked by both buttons: true when nothing is missing; otherwise the refusal said, the focus on
        // the control that needs something, and the form open.
        bool Passes()
        {
            if (missing?.Invoke() is not { } lacking)
            {
                return true;
            }

            Refuse(lacking.Said);
            lacking.Field.Select();
            return false;
        }

        // AX-8.10 rules 15 and 18: the keys every form has, at the end of its explanation, from the key table.
        List<OverlayChoice> choices = [new OverlayChoice(button, act, IsDefault: true)];
        if (also is { } second)
        {
            // Stays open until the form's check has passed, as the default button's Accepts does; then the form closes
            // and the button acts, as any button does.
            choices.Add(new OverlayChoice(second.Button, () =>
            {
                if (Passes())
                {
                    CloseNotice(second.Act);
                }
            }, StaysOpen: true));
        }

        choices.Add(new OverlayChoice("&Cancel", cancelled, IsCancel: true));
        var form = new Notice(title, text + " " + FormControls.KeysLine, choices)
        {
            Custom = controls,
            Recorded = recorded,
            KeyLine = !controls.EnterMakesNewLine,
            Accepts = missing is null ? null : Passes,
        };
        // A form holds its keys as every notice does (AX-6.4), unless the user's own command opened it at once
        // (byUser: true, which NoticeHoldTests lists): one an AI assistant drafted (the report) or a run through axKit Tools opened holds.
        ShowNotice(byUser ? form.ByUser(defaultLosesNothing: "a form's button keeps what was typed in it, and Undo takes it back") : form);
        // The notice's own FocusStart put the focus in the form's first control; here, once that has happened and
        // NVDA reads the control, the title and the word, queued after it and never over it.
        BeginInvoke(() =>
        {
            if (NoticeOpen && ReferenceEquals(Overlay.Shown?.Custom, controls))
            {
                if (!controls.ContainsFocus)
                {
                    controls.FocusFirst();
                }

                // Said: the entry itself is the form's component's to raise (ComponentsTests), these are its words.
                Announce(EventKind.Said, sayText ? $"{title}, form. {text}" : $"{title}, form", false);
            }
        });
    }

    /// <summary>An error the user must see: logged and shown as a notice; a console window adds a system line.</summary>
    protected virtual void Fail(string message)
    {
        Log.Error(message);
        ShowError(FailTitle, message, recorded: FailTitle);
    }

    /// <summary>The title of <see cref="Fail"/>'s notice, fixed words, which a sensitive window's recent actions keep too.</summary>
    protected const string FailTitle = "Error";

    /// <summary>
    /// The window is put away: hidden by its own close and running on, to be shown again as it was (axChatCloud's window
    /// that hides on closing, docs/axChatCloud/SPEC.md FR-9.6; false for every other window, a hotkey window
    /// included, which is hidden without being put away). While it is, the window
    /// announces nothing (<see cref="Announce"/>, <see cref="AnnounceBefore"/>: dropped, not kept for later) and the
    /// axKit Tools do not see it (<see cref="McpChannel"/> answers that it is hidden, so <c>axkit_windows</c> leaves it out).
    /// </summary>
    protected internal virtual bool PutAway => false;

    /// <summary>An announcement dropped because the window is put away: the window keeps what the user must still hear when it is brought up (axChatCloud: that Claude stopped); nothing by default.</summary>
    protected virtual void SaidWhilePutAway(string text)
    {
    }

    /// <summary>A notice was raised while the window was put away, unheard and unseen.</summary>
    private bool _noticeWhilePutAway;

    /// <summary>
    /// For a window brought up again: a notice raised while it was put away, and still showing, is shown again as on
    /// its arrival, with its chime and the focus where a notice puts it, so that NVDA reads it; true when there was one.
    /// </summary>
    protected bool ShowNoticeRaisedWhilePutAway()
    {
        var raised = _noticeWhilePutAway;
        _noticeWhilePutAway = false;
        if (!raised || !NoticeOpen || Overlay.Shown is not { } notice)
        {
            return false;
        }

        // Chained, so that the notice is not taken for one replacing itself (its cancel must not run).
        _chaining = true;
        try
        {
            ShowNotice(notice);
        }
        finally
        {
            _chaining = false;
        }

        return true;
    }

    /// <summary>
    /// What was announced before the window was first activated, said on the activation, in order (AX-7.1): NVDA
    /// ignores the announcements of a window that is not in front, and a window started by a program in the background
    /// (a hand-over, the test runner) comes up behind until it is activated; what it said as it opened would otherwise
    /// be lost. Null once the window has been activated.
    /// </summary>
    private List<(string Text, bool Interrupt)>? _beforeActivation = [];

    /// <summary>
    /// What waited is said once the window has been in front for <see cref="ActivationMs"/> and its focus has held
    /// still for <see cref="FocusStillMs"/> (<see cref="ActivationMostMs"/> at most): NVDA's foreground change and the
    /// notifications reach it by different roads, and a notification raised at the activation itself would still find
    /// the window in the background; and one raised while NVDA had yet to read where the focus landed would be cut off
    /// by that reading (axMedia's "Cannot play" as its window opened, heard in the NVDA passes of 2026-11-24, which a
    /// fixed half second does not cover). The timer looks every tenth of a second.
    /// </summary>
    private readonly System.Windows.Forms.Timer _activationSay = new() { Interval = 100 };

    // Heard in the NVDA pass of 2026-11-25 with 500, 400 and 2000 here: NVDA read the newly active window later than
    // that and cut off what the window said as it opened (axMedia 03b, axChatCloud 50).
    private const int ActivationMs = 1000;
    private const int FocusStillMs = 700;
    private const int ActivationMostMs = 3000;
    private long _activatedTick;
    private long _focusChangedTick;
    private nint _lastFocus;

    /// <summary>
    /// Announcements that do not interrupt, raised within <see cref="JoinMs"/> of the one before, go as one (AX-7.3):
    /// NVDA drops a notification that reaches it while the one before still waits its turn (the NVDA pass of 2026-11-01:
    /// a shell's "Ready" after its banner, a player's "Playing" after "Cannot play"). An interrupting one goes at once,
    /// with what waited in front of it, so that nothing is lost.
    /// </summary>
    private readonly List<string> _joining = [];

    private readonly System.Windows.Forms.Timer _joinSay = new() { Interval = JoinMs };

    private const int JoinMs = 300;

    private long _lastRaiseTick = long.MinValue / 2;

    /// <summary>
    /// Words of the window that name no kind of event, raised at the door as <see cref="EventKind.Said"/> and said by
    /// <see cref="Speak"/> (events.md section 10): every place of the apps that announces goes through the
    /// door this way; a place that knows its kind says it with <see cref="Announce(EventKind, string, bool)"/>.
    /// </summary>
    protected internal bool Announce(string text, bool interrupt) => EventDoor.Say(EventKind.Said, this, text, interrupt);

    /// <summary>Words of an event of the kind named, raised at the door and said by <see cref="Speak"/>; the kind's sound, if it has one, is raised by its own call.</summary>
    protected internal bool Announce(EventKind kind, string text, bool interrupt) => EventDoor.Say(kind, this, text, interrupt);

    /// <summary>
    /// Words of an event said as <see cref="Announce(EventKind, string, bool)"/> says them, written into the recent
    /// actions as <paramref name="recorded"/> in their place (RP-4.2): a copy's line holds the first words of the
    /// user's text, "Copied: The quick brown fox, and 40 more words.", and the recent actions get "Copied" alone
    /// (docs/axKit/SPEC.md AX-7.3d, <see cref="AxKit.Core.CopySaid"/>).
    /// </summary>
    protected internal bool Announce(EventKind kind, string text, string recorded, bool interrupt)
    {
        _recordedAs = recorded;
        try
        {
            return EventDoor.Say(kind, this, text, interrupt);
        }
        finally
        {
            _recordedAs = null;
        }
    }

    /// <summary>What <see cref="Speak"/> writes into the recent actions in place of the words it says, while <see cref="Announce(EventKind, string, string, bool)"/> runs; null otherwise.</summary>
    private string? _recordedAs;

    /// <summary>Speaks without moving the focus (AX-7.3): on the notice while one shows, since the window's controls are hidden then, and on <see cref="AnnounceSource"/> otherwise; before the first activation, kept for it; close on the heels of the one before, joined to it. The door alone calls it, with words raised there (<see cref="EventDoor.Say(EventKind, AxKitForm, string, bool)"/>).</summary>
    internal bool Speak(string text, bool interrupt)
    {
        // A window put away says nothing; what it would have said goes to SaidWhilePutAway, which keeps what matters.
        if (PutAway)
        {
            SaidWhilePutAway(text);
            return false;
        }

        // For a report (docs/axKit/reports.md RP-4.2): a window whose announcements may carry the user's content records
        // its commands and notices alone (RecordsAnnouncements).
        if (RecordsAnnouncements)
        {
            Recent.Add(RecentActionKind.Said, _recordedAs ?? text, DateTime.UtcNow);
        }

        if (KeepForActivation(text, interrupt))
        {
            return true;
        }

        if (interrupt)
        {
            _joinSay.Stop();
            var whole = _joining.Count == 0 ? text : Sentence(_joining.Append(text));
            _joining.Clear();
            return Raise(whole, true);
        }

        if (_joining.Count > 0 || Environment.TickCount64 - _lastRaiseTick < JoinMs)
        {
            JoinLater(text);
            return true;
        }

        return Raise(text, false);
    }

    /// <summary>
    /// Before the window's first activation, <paramref name="text"/> kept for it and true; false once the window has
    /// been activated. The last few only: a window left behind for an hour says what is recent, not its whole backlog.
    /// </summary>
    private bool KeepForActivation(string text, bool interrupt)
    {
        if (_beforeActivation is not { } held)
        {
            return false;
        }

        held.Add((text, interrupt));
        if (held.Count > 4)
        {
            held.RemoveAt(0);
        }

        return true;
    }

    /// <summary>
    /// <paramref name="text"/> added to the words that wait to be joined, the timer started when it is not running.
    /// The timer runs from the first piece that waits, never restarted: a steady trickle is said every third of a
    /// second, not held until it stops (which would say "Ready. Sent. before. Done" as one).
    /// </summary>
    private void JoinLater(string text)
    {
        _joining.Add(text);
        if (!_joinSay.Enabled)
        {
            _joinSay.Start();
        }
    }

    /// <summary>
    /// Takes back words that still wait to be said (raised and joined, not yet given to the screen reader): every
    /// waiting piece <paramref name="which"/> names. For speech that the user's own key ends (axChatLocal's reply,
    /// its SPEC CH-4.4): the screen reader drops what it is saying at a key, and what waited here would be read a
    /// moment after it. Words already given to the screen reader are its own to drop.
    /// </summary>
    protected void TakeBackWaiting(Predicate<string> which) => _joining.RemoveAll(which);

    /// <summary>
    /// Words said ahead of what comes next (docs/axKit/mcp.md MC-7.5, "Claude ran Word wrap"): held to be joined to the
    /// next announcement within <see cref="JoinMs"/>, an interrupting one included, so that the command's own words never
    /// cut them off; said alone when nothing follows.
    /// </summary>
    protected void AnnounceBefore(string text) => EventDoor.SayAhead(EventKind.AiRan, this, text);

    /// <summary>The words of <see cref="AnnounceBefore"/>, raised at the door, held to be joined to what follows.</summary>
    internal void SpeakAhead(string text)
    {
        if (PutAway)
        {
            return;
        }

        if (RecordsAnnouncements)
        {
            Recent.Add(RecentActionKind.Said, text, DateTime.UtcNow);
        }

        if (KeepForActivation(text, false))
        {
            return;
        }

        JoinLater(text);
    }

    /// <summary>Wires the two timers; called once from the constructor.</summary>
    private void WireAnnouncing()
    {
        _heldEnterWait.Tick += (_, _) => HeldEnterLetGo();
        _joinSay.Tick += (_, _) =>
        {
            _joinSay.Stop();
            if (_joining.Count > 0)
            {
                var whole = Sentence(_joining);
                _joining.Clear();
                Raise(whole, false);
            }
        };
        _activationSay.Tick += (_, _) =>
        {
            var now = Environment.TickCount64;
            var focus = User32.GetFocus();
            if (focus != _lastFocus)
            {
                _lastFocus = focus;
                _focusChangedTick = now;
            }

            var since = now - _activatedTick;
            if (since < ActivationMostMs && (since < ActivationMs || now - _focusChangedTick < FocusStillMs))
            {
                return;
            }

            _activationSay.Stop();
            if (_beforeActivation is { } held)
            {
                _beforeActivation = null;
                if (held.Count > 0)
                {
                    // As one notification: raised one after another, an interrupting one would cancel the one before it;
                    // it interrupts when any of them would have.
                    Raise(Sentence(held.Select(h => h.Text)), held.Any(h => h.Interrupt));
                }
            }
        };
    }

    private bool Raise(string text, bool interrupt)
    {
        _lastRaiseTick = Environment.TickCount64;
        return NoticeOpen ? Overlay.Speak(text, interrupt) : EventDoor.Speak(AnnounceSource, text, interrupt);
    }

    // ---- an Enter held in a text (docs/axKit/SPEC.md AX-6.4, "A repeat never answers") ----

    /// <summary>The words the window gave the screen reader last, on any of its controls (<see cref="NoteSaid"/>); null before the first.</summary>
    private string? _saidLast;

    /// <summary>When <see cref="_saidLast"/> went, by <c>Environment.TickCount</c>, the clock of the key messages' times.</summary>
    private int _saidAt;

    /// <summary>The wait from the last repeat of an Enter held in one of the window's texts to the moment it speaks for the run (<see cref="HeldKeyRun.AfterMs"/>); one-shot, put off by each repeat, disposed with the window.</summary>
    private readonly System.Windows.Forms.Timer _heldEnterWait = new() { Interval = HeldKeyRun.AfterMs };

    /// <summary>Words of the window have just reached the screen reader (<see cref="EventDoor"/>'s one place that gives them): kept with their moment.</summary>
    internal void NoteSaid(string words)
    {
        _saidLast = words;
        _saidAt = Environment.TickCount;
    }

    /// <summary>A repeat of an Enter held in one of the window's texts was taken in silence (<see cref="AnswerKeys.RepeatTaken"/>): the wait starts again from now.</summary>
    internal void WaitForHeldEnter()
    {
        _heldEnterWait.Stop();
        _heldEnterWait.Start();
    }

    /// <summary>The user moved on (another key, a fresh Enter): the window says nothing for the run.</summary>
    internal void StopWaitingForHeldEnter()
    {
        if (!IsDisposed)
        {
            _heldEnterWait.Stop();
        }
    }

    /// <summary>
    /// The key is let go (<see cref="HeldKeyRun.Ended"/>): the words the repeats cut off are said again, words only (the
    /// sound that came with them is not played twice); with nothing said since the run began, a notice says its text
    /// as its own read-in-full command does, and anywhere else the refused sound plays once. Nothing moves the caret or
    /// the focus.
    /// </summary>
    private void HeldEnterLetGo()
    {
        _heldEnterWait.Stop();
        switch (AnswerKeys.HeldEnterEnded(this, _saidLast is null ? null : _saidAt, NoticeOpen))
        {
            case AfterHeldEnter.SayAgain:
                Announce(_saidLast!, true);
                break;
            case AfterHeldEnter.ReadNotice:
                Overlay.SayText();
                break;
            case AfterHeldEnter.Refused:
                AnswerKeys.HeldBack();
                break;
        }
    }

    /// <summary>Several announcements as one, the last with its own ending (<see cref="SaidTogether.Sentence"/>).</summary>
    private static string Sentence(IEnumerable<string> pieces) => SaidTogether.Sentence(pieces);

    /// <summary>The first activation: what waited for it is said once NVDA has the window in front and has read where its focus is (<see cref="_activationSay"/>).</summary>
    private void SayWhatWaitedForActivation()
    {
        if (_beforeActivation is not null && !_activationSay.Enabled)
        {
            _activatedTick = _focusChangedTick = Environment.TickCount64;
            _lastFocus = User32.GetFocus();
            _activationSay.Start();
        }
    }
}
