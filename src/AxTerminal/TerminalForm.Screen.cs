using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Core.Mcp;
using AxKit.Core.Vt;
using AxKit.Forms;
using AxTerminal.Core;

namespace AxTerminal;

internal sealed partial class TerminalForm
{
    // ---- the screen view of a full-screen program (SPEC.md AT-9) ----
    //
    // While a program holds the alternate screen (Windows' edit, a pager, an editor), its page stands in place of the
    // terminal and the field, in one read-only text (ScreenBox). Keys to the program, the edit mode, sends every key
    // there but Ctrl+Space, F1 and Alt+F4, and the caret stands where the program's cursor stands; Ctrl+Space, the
    // bundle's mode key, turns to reading the screen, the navigation mode, and back. At each frame's end the rows that
    // changed are replaced and a marked run that moved is said (ScreenMarks). When the program leaves the alternate
    // screen, or the shell ends, the terminal and the field come back as they were, with the focus where it was.

    private readonly ScreenBox _screen = new() { TabIndex = 2 };

    /// <summary>The rows the view shows; null while no program holds the screen.</summary>
    private IReadOnlyList<string>? _screenRows;

    /// <summary>The program's cursor on the page shown, for the caret in keys to the program.</summary>
    private (int Row, int Column) _screenCursor;

    private readonly ScreenMarks _screenMarks = new();

    /// <summary>The program's name, from the command that started it: "edit".</summary>
    private string _screenProgram = string.Empty;

    /// <summary>Whether the terminal had the focus when the view opened, so that it gets it back; the field otherwise.</summary>
    private bool _terminalBeforeScreen;

    /// <summary>A program holds the screen and its page is shown.</summary>
    private bool ScreenShown => _screenRows is not null;

    /// <summary>Called once from the constructor: the view joins the window, hidden, its keys to the shell.</summary>
    private void SetUpScreen()
    {
        _screen.Typed += sequence =>
        {
            if (ProcessRunning)
            {
                Write(sequence);
            }
        };
        _screen.ModeKey += ToggleScreenMode;
        // AT-9.10: a full-screen program's colour questions, answered by the model, go to the shell's input as they are.
        _model.Answer += answer => Write(answer);
        _heldRequestTimer.Tick += (_, _) => ShowHeldRequest();
        // The window's four timers go with it: the held request's, the question's look, the output's hold and the end's word.
        Disposed += (_, _) =>
        {
            _heldRequestTimer.Dispose();
            _asks.Dispose();
            _outputHold.Dispose();
            _finishedLate.Dispose();
            // A request still held is dropped with the window: it was never asked, and nothing of it ran.
            if (_heldRequest is not null)
            {
                Log.Info("The window closed with an AI assistant's request held: it was never asked, and nothing of it ran");
            }
        };
        Controls.Add(_screen);
    }

    /// <summary>
    /// At each frame's end and each change of the transcript (<see cref="OnTranscriptChanged"/>): the view opens when a
    /// program has switched to the alternate screen, follows its page, and closes when it has switched back or the
    /// shell has ended (AT-9.1, AT-9.5).
    /// </summary>
    private void FollowScreen()
    {
        var page = ProcessRunning ? _model.Page : null;
        if (page is null)
        {
            CloseScreen();
            return;
        }

        if (!ScreenShown)
        {
            OpenScreen(page);
        }
        else
        {
            ShowPage(page);
        }

        // AT-9.4: a marked run said once when it moved, after the rows and the caret, so that NVDA's reading of the caret's line comes first.
        if (_screenMarks.Said(page) is { } said)
        {
            Announce(EventKind.ProgramSaid, said, false);
        }
    }

    private void OpenScreen(ScreenPage page)
    {
        _screenProgram = ScreenView.ProgramName(_model.RunningCommand);
        _terminalBeforeScreen = Transcript.Focused;
        _screenMarks.Reset();
        _screen.KeysToProgram = true;
        _screen.AccessibleName = ScreenView.Name(_screenProgram);
        _screenRows = page.Rows;
        _screenCursor = (page.CursorRow, page.CursorColumn);
        _screen.Text = ScreenView.Whole(page.Rows);
        PlaceScreenCaret();
        Log.Info("A program took the whole screen: the screen view opened");
        if (!NoticeOpen)
        {
            var active = ContainsFocus;
            Transcript.Visible = false;
            Input.Visible = false;
            Area.Visible = false;
            _screen.Visible = true;
            _screen.BringToFront();
            FocusOrKeep(_screen, active);
        }

        // AT-9.11: a question of an AI's request already waited in the field's place when a running command took the
        // screen by itself: the view hides it, so it is said as a held one is, and comes back with the field, its keys
        // held again as the focus arrives.
        if (OfferedRequestWaitingName is { } waiting)
        {
            SayRequestWaits(waiting);
        }

        UpdateStatus();
    }

    /// <summary>AT-9.5: only the rows that changed are replaced, with the drawing held; the caret follows the program's cursor in keys to the program and stays on its row and column in reading the screen.</summary>
    private void ShowPage(ScreenPage page)
    {
        var shown = _screenRows!;
        var edits = ScreenView.Edits(shown, page.Rows);
        var cursorMoved = _screenCursor != (page.CursorRow, page.CursorColumn);
        _screenCursor = (page.CursorRow, page.CursorColumn);
        // In reading the screen the caret is the user's: a frame that changed no row changes nothing shown.
        if (edits.Count == 0 && (!cursorMoved || !_screen.KeysToProgram))
        {
            return;
        }

        // The user's selection in reading the screen, both ends, taken before the rows change under it: a frame that
        // put the caret back with nothing selected would lose a selection made with Shift at the next tick of a clock
        // or a spinner on the page.
        var selection = _screen.KeysToProgram ? default : EditKeys.SelectionEnds(_screen);
        _screen.SuspendDrawing(() =>
        {
            foreach (var edit in edits)
            {
                _screen.Select(edit.Start, edit.OldLength);
                _screen.SelectedText = edit.Text;
            }

            _screenRows = page.Rows;
            if (_screen.KeysToProgram)
            {
                PlaceScreenCaret();
            }
            else
            {
                var (anchor, caret) = ScreenView.Kept(shown, page.Rows, selection.Anchor, selection.Caret);
                EditKeys.Select(_screen, anchor, caret);
            }
        });
    }

    /// <summary>The control gets the focus when the window has it; otherwise it is the one that gets it when the window is activated again.</summary>
    private void FocusOrKeep(Control control, bool active)
    {
        if (active)
        {
            control.Focus();
        }
        else
        {
            ActiveControl = control;
        }
    }

    /// <summary>The caret where the program's cursor stands (AT-9.3).</summary>
    private void PlaceScreenCaret()
    {
        if (_screenRows is { } rows)
        {
            _screen.Select(ScreenView.Index(rows, _screenCursor.Row, _screenCursor.Column), 0);
            _screen.ScrollToCaret();
        }
    }

    /// <summary>The program left the screen, or the shell ended: the terminal and the field as they were, the focus where it was.</summary>
    private void CloseScreen()
    {
        if (!ScreenShown)
        {
            return;
        }

        var active = ContainsFocus;
        _screenRows = null;
        _unheardRequestLine = null;
        Log.Info("The program left the whole screen: the screen view closed");
        if (!NoticeOpen)
        {
            ShowAfterNotice();
            FocusOrKeep(_terminalBeforeScreen ? Transcript : BottomControl, active);
        }

        _screen.Visible = false;
        _screen.Text = string.Empty;

        UpdateStatus();
    }

    /// <summary>
    /// Ctrl+Space in the view (AT-9.3): keys to the program, the edit mode, or reading the screen, the navigation mode;
    /// said in two words and shown in the status bar. Back in keys to the program the caret goes to the cursor.
    /// </summary>
    private void ToggleScreenMode()
    {
        _screen.KeysToProgram = !_screen.KeysToProgram;
        if (_screen.KeysToProgram)
        {
            PlaceScreenCaret();
        }

        Announce(EventKind.Changed, ScreenModeWords, true);
        UpdateStatus();
    }

    /// <summary>"Keys to edit" or "Reading the screen", for the status bar and the switch.</summary>
    private string ScreenModeWords => _screen.KeysToProgram ? ScreenView.KeysWords(_screenProgram) : ScreenView.ReadingWords;

    // ---- the places and find while the view shows (AT-9.10) ----

    /// <summary>Alt+1, Alt+2 and Alt+3 while the view shows: the field and the terminal are hidden behind it, so the focus stays and the words say why.</summary>
    protected override string? PlacesRefused => ScreenShown ? ScreenView.PlacesWords(_screenProgram) : null;

    /// <summary>
    /// A command that needs the command field, asked for while the view shows (from the menu or the palette, or by
    /// its key in reading the screen): the field is hidden behind the screen, so the words of the places say so
    /// and the command does nothing (AT-9.10). Otherwise Recent commands would open its list behind the screen and
    /// then move the focus to the hidden field, from where no key leads back, and Send without recording would send
    /// the field's text, last typed for the shell, to the program as keys.
    /// </summary>
    private bool FieldBehindScreen()
    {
        if (!ScreenShown)
        {
            return false;
        }

        Announce(ScreenView.PlacesWords(_screenProgram), true);
        return true;
    }

    /// <summary>Ctrl+F while the view shows: the bundle's find of a text, on the page's rows, in reading the screen.</summary>
    protected override void FindDialog()
    {
        if (!ScreenShown)
        {
            base.FindDialog();
        }
        else if (FindOnScreenAllowed())
        {
            ShowFind(_screen);
        }
    }

    /// <summary>F3 and Shift+F3 while the view shows: the next or the previous match on the page, selected.</summary>
    protected override void FindNext(bool backward)
    {
        if (!ScreenShown)
        {
            base.FindNext(backward);
        }
        else if (FindOnScreenAllowed())
        {
            FindNext(_screen, backward ? -1 : 1);
        }
    }

    /// <summary>Find moves the caret, which in keys to the program stands on the program's cursor: it waits for reading the screen, and says so (from the menu; the keys themselves go to the program).</summary>
    private bool FindOnScreenAllowed()
    {
        if (!_screen.KeysToProgram)
        {
            return true;
        }

        Announce(ScreenView.FindWaitsWords(BundleKeys.Text(BundleKeys.ToggleMode)), true);
        return false;
    }

    // ---- the window base's hooks while the view shows ----

    protected override void HideForNotice()
    {
        base.HideForNotice();
        _screen.Visible = false;
    }

    /// <summary>The view comes back after a notice while the program holds the screen; the terminal and the field otherwise.</summary>
    protected override void ShowAfterNotice()
    {
        if (ScreenShown)
        {
            _screen.Visible = true;
            _screen.BringToFront();
            return;
        }

        base.ShowAfterNotice();
    }

    /// <summary>The view takes the focus after a notice while it shows.</summary>
    protected override Control FocusTarget => ScreenShown ? _screen : base.FocusTarget;

    /// <summary>Announcements are raised on the view while it shows, the control NVDA reads the window by then.</summary>
    protected override Control AnnounceSource => ScreenShown ? _screen : base.AnnounceSource;

    // ---- an AI's request while the view shows (AT-9.11) ----

    /// <summary>An AI assistant's request to run a command, taken while the view showed and not shown yet; null otherwise.</summary>
    private OfferedRequest? _heldRequest;

    /// <summary>The program that held the screen when <see cref="_heldRequest"/> was asked, for the question's words when it shows.</summary>
    private string _heldProgram = string.Empty;

    /// <summary>Looks every half second, while a request is held, whether its question can be shown now.</summary>
    private readonly System.Windows.Forms.Timer _heldRequestTimer = new() { Interval = 500 };

    /// <summary>
    /// The words that a request waits behind the view, said while the window was behind, where NVDA speaks none of
    /// it: said again when the window comes to the front while the view still shows (<see cref="OnActivated"/>); null
    /// once heard, and when the view closes.
    /// </summary>
    private string? _unheardRequestLine;

    /// <summary>
    /// An AI assistant's request (docs/axKit/mcp.md MC-7.3) while the view shows: the control area, the question's
    /// place, is hidden behind the screen, so the request is held, never shown under the view, and said
    /// (<see cref="SayRequestWaits"/>). The question shows as any other once the program has left the screen
    /// (<see cref="ShowHeldRequest"/>).
    /// </summary>
    protected override bool ShowOfferedRequest(OfferedRequest request)
    {
        if (!ScreenShown)
        {
            return base.ShowOfferedRequest(request);
        }

        _heldRequest = request;
        _heldProgram = _screenProgram;
        _heldRequestTimer.Start();
        SayRequestWaits(request.ToolName ?? request.Name);
        Log.Info("An AI assistant's request came while the screen view showed: it is held until the program leaves the screen");
        return true;
    }

    /// <summary>
    /// A request whose question waits behind the view, said once as the user hears it, without interrupting and with
    /// no sound, so that the program is not disturbed: the question's name as axKit Tools may read it, who asks and that
    /// it is an AI included, and when it is asked (<see cref="ScreenView.RequestWaitsWords"/>). In a window behind,
    /// where NVDA speaks nothing, it is said again when the window comes to the front (<see cref="OnActivated"/>).
    /// </summary>
    private void SayRequestWaits(string question)
    {
        var line = ScreenView.RequestWaitsWords(question, _screenProgram);
        Announce(EventKind.AiAsksToRun, line, false);
        _unheardRequestLine = BundleWindows.InFront() == Handle ? null : line;
    }

    /// <summary>The window comes to the front while a request waits behind the view and its words were said only while the window was behind: they are said now, once.</summary>
    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        if (_unheardRequestLine is { } line && ScreenShown)
        {
            _unheardRequestLine = null;
            Announce(EventKind.AiAsksToRun, line, false);
        }
    }

    /// <summary>To the gate a held request is the question that waits (MC-7.3), as one that waits behind the command being typed is (the base's, MC-7.3b): nothing runs and nothing more is asked until the user has answered it.</summary>
    protected override bool OfferedRequestHeld => base.OfferedRequestHeld || _heldRequest is not null;

    /// <summary>
    /// What a command an AI assistant asks for would act on, while the view shows (MC-7.3): the command field, where
    /// the held question is shown and answered once the program has left the screen and the view is gone, and the
    /// control the user's Yes reads it from again.
    /// </summary>
    protected override RunTarget McpTarget() => ScreenShown ? RunTarget.Of(Input.AccessibleName ?? string.Empty) : base.McpTarget();

    /// <summary>
    /// The held request's question, shown as any other, with its sound and its hold, once the view has closed, the
    /// field's place is free (no notice, Windows dialog or list of the window's own there) and the key test is not
    /// running, and never under the user's hands (MC-7.8: not while the window is in front and the user pressed a key
    /// or moved the mouse within the last 3 seconds, as at the program's own end). Until then it waits. The question
    /// says, after its caution, when it was asked (<see cref="ScreenView.AskedWhileWords"/>): what ran then may not be
    /// what runs now. Shown through the base, it waits behind a command being typed in the field as any request does
    /// (bundle mcp.md MC-7.3b), for the user's Enter there.
    /// </summary>
    private void ShowHeldRequest()
    {
        if (_heldRequest is not { } request || IsDisposed)
        {
            _heldRequestTimer.Stop();
            return;
        }

        if (ScreenShown || KeyTestRunning || McpRun.IsUserBusy(User32.GetForegroundWindow() == Handle, User32.IdleMilliseconds()))
        {
            return;
        }

        // Taken out before it is shown, so that nothing the showing sets off can show it a second time.
        _heldRequest = null;
        if (!base.ShowOfferedRequest(AskedWhile(request, _heldProgram)))
        {
            _heldRequest = request;
            return;
        }

        _heldRequestTimer.Stop();
        FlashIfBehind();
        Log.Info(RequestWaits
            ? "The program left the screen: the held request of an AI assistant waits behind the command being typed"
            : "The program left the screen: the held request of an AI assistant is asked");
    }

    /// <summary>The request with when it was asked after its name's caution, at the end of its text and as the last section of its explanation (AT-9.11, the words put together by <see cref="ScreenView"/>); its answers as they were.</summary>
    private static OfferedRequest AskedWhile(OfferedRequest request, string program) => request with
    {
        Name = ScreenView.AskedWhileName(request.Name, program),
        Text = ScreenView.AskedWhileText(request.Text, program),
        ExplainText = ScreenView.AskedWhileExplanation(request.ExplainText, program),
        ToolName = request.ToolName is { } tool ? ScreenView.AskedWhileName(tool, program) : null,
        Recorded = request.Recorded is { } recorded ? ScreenView.AskedWhileName(recorded, program) : null,
    };
}
