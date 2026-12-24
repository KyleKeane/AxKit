using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Core.Mcp;
using AxKit.Core.Transcript;

namespace AxKit.Forms;

/// <summary>
/// The conversation window (docs/axKit/framework.md, section 4.1): a text that grows, shown as a transcript with
/// single-key navigation (<see cref="TranscriptView"/>), a multi-line field at the bottom (or the control area in
/// its place), and a status bar with two labels; with the focus keys between the two places, find, the bookmarks,
/// the Context menu on a line, the notice hooks and the font. It holds the shape alone and knows no program: what
/// the text is and what the field's Enter does are the app's, so that a window without a program in a pseudo console
/// can have the shape (FW-4.1): <see cref="ConsoleForm"/> derives from it and adds the program (axChatCloud,
/// axTerminal), and axCalc derives from it directly, its text the answers given. The app's model is the bundle's <see cref="LineStore"/>, which a
/// window without a console fills with lines of its own. The sounds and the signals of a window whose settings have
/// them (<see cref="SignalSettings"/>: the console window's and axChatLocal's) are <c>ConversationForm.Signals.cs</c>.
/// </summary>
public abstract partial class ConversationForm : AxKitForm
{
    private readonly TranscriptKeys _keys;
    private readonly string _transcriptName;

    /// <summary>
    /// The field's name over it, for the eyes (a sighted helper would otherwise take the white field under the white
    /// view for more of the conversation), as the control area shows the question over its control. NVDA names the field by
    /// its AccessibleName and never reads this line for it; the line comes and goes with the field.
    /// </summary>
    private readonly Label _inputName = new();

    /// <param name="model">The app's model on the bundle's <see cref="LineStore"/>, which the window shows; the app keeps its own typed reference.</param>
    /// <param name="keys">The window's keys for the view, from its table.</param>
    /// <param name="transcriptName">What NVDA calls the view: "Conversation", "Terminal", "Answers".</param>
    /// <param name="inputName">What NVDA calls the field: "Message to Claude", "Command", "Expression".</param>
    /// <param name="showMarkers">Whether the view shows the # markers of its Input and Output lines, from the app's settings.</param>
    protected ConversationForm(string appName, WindowSettings settings, string settingsPath, string? settingsError, LineStore model, TranscriptKeys keys, string transcriptName, string inputName, bool showMarkers)
        : base(appName, settings, settingsPath, settingsError)
    {
        Model = model;
        _keys = keys;
        _transcriptName = transcriptName;
        Title = appName;
        Size = new Size(1000, 700);
        MinimumSize = new Size(600, 400);

        Model.Changed += OnModelChanged;
        // A request still waiting behind the message is dropped with the window: it was never asked, and nothing of it ran.
        Disposed += (_, _) => EndRequestWait(RequestWaitEnd.WindowClosed);

        Transcript = new TranscriptView(keys, transcriptName) { ShowMarkers = showMarkers, Dock = DockStyle.Fill, TabIndex = 1 };
        Transcript.EscapePressed += () => BottomControl.Focus();
        Transcript.BookmarkToggled += ToggleBookmark;
        // Where the focus goes, for the one rule of the view's caret while it has not the focus (Core's CaretKeep).
        Transcript.Enter += (_, _) => KeepCaret(keep => keep.ViewEntered());
        Input.Enter += (_, _) => KeepCaret(keep => keep.FieldEntered());
        Area.Enter += (_, _) =>
        {
            _unvisited.Visited();
            KeepCaret(keep => keep.ListEntered(RequestShows));
        };
        Area.Cleared += (_, _) => KeepCaret(keep => keep.QuestionGone());

        Input.AccessibleName = inputName;
        Input.PlaceholderText = inputName;
        Input.Multiline = true;
        Input.AcceptsReturn = true;
        Input.AcceptsTab = false;
        Input.WordWrap = true;
        Input.ScrollBars = ScrollBars.Vertical;
        Input.Dock = DockStyle.Bottom;
        Input.TabIndex = 0;
        // A frame, a colour of its own and the name line over it, so that the active field is told from the read-only
        // view on screen (both are the white Window colour otherwise); none of this is anything to NVDA.
        Input.BorderStyle = BorderStyle.FixedSingle;
        // AX-8.13: a message field has no navigation mode; it always types. A window whose field is a command line keeps
        // the modes (axTerminal), and the field's mode is then in the status bar, after the program's state.
        Input.IsMessageField = true;
        Input.ModeChanged += (_, _) => UpdateStatus();
        _inputName.Text = inputName;
        _inputName.AutoEllipsis = true;
        _inputName.UseMnemonic = false;
        _inputName.TextAlign = ContentAlignment.MiddleLeft;
        _inputName.Padding = new Padding(4, 0, 0, 0);
        _inputName.Dock = DockStyle.Bottom;
        Input.VisibleChanged += (_, _) => _inputName.Visible = Input.Visible;
        // Their colours are the theme's classes field and band (docs/axKit/theme.md TH-2), painted by the window base
        // with every other control; the defaults are ThemePainter's tints.
        ThemePainter.Mark(Input, ThemePainter.Field);
        ThemePainter.Mark(_inputName, ThemePainter.Band);
        Area.ControlAdded += (_, e) =>
        {
            if (e.Control is { } added)
            {
                PaintTheme(added);
            }
        };

        // What the program waits on, or a list of the window's own, takes the field's place (axChatCloud D33), one control at a time.
        Area.TabIndex = 0;
        SizeChanged += (_, _) => FitBottom();

        // The bundle's status bar pair (no AccessibleName, no Spring; StatusLayout keeps both inside the strip).
        (StateLabel, PlaceLabel) = StatusLayout.Pair(StatusBar);

        // The window has two places, the view and the control at the bottom (the field, or the control area in its
        // place): every focus key moves between them, so a hidden control never takes the focus (app-kit AK-2).
        foreach (var key in new[] { PlaceKey, Keys.Shift | PlaceKey, BundleKeys.NextControl, BundleKeys.PreviousControl, BundleKeys.NextControlAlso })
        {
            AddKey(KeyKind.Moves, new Command("Switch between the view and the field", key, SwitchPlace) { Mark = CommandMark.Open });
        }

        // The overlay is hidden until a notice shows; it then fills the space of the hidden view and field. The
        // window adds its menu items to MenuBar after this constructor.
        Controls.Add(Overlay);
        Controls.Add(Transcript);
        // Docked from the last added: the name line, added before the field, lands above it.
        Controls.Add(_inputName);
        Controls.Add(Input);
        Controls.Add(Area);
        Controls.Add(StatusBar);
        Controls.Add(MenuBar);
        Transcript.BringToFront();
        MainMenuStrip = MenuBar;
    }

    /// <summary>The app's model, as the base sees it: the lines, the system lines, the bookmarks.</summary>
    protected LineStore Model { get; }

    /// <summary>The read-only transcript with its single-key navigation.</summary>
    protected TranscriptView Transcript { get; }

    /// <summary>The multi-line field at the bottom: the message to Claude, the command to the shell, the expression.</summary>
    protected AxKitTextBox Input { get; } = new();

    /// <summary>Actions, Insert template puts a template into the field at the bottom, never sent (docs/axTemplate/SPEC.md TP-5.2, TP-5.4).</summary>
    protected override AxKitTextBox? TemplateField => Input;

    /// <summary>What takes the field's place: Claude's question, the recent commands.</summary>
    protected ControlArea Area { get; } = new();

    /// <summary>The type's places (<see cref="ConversationPlaces"/>, docs/axKit/workflow-graph.md WG-1.1): the text and the field; the choice in the field's place is what is over it.</summary>
    protected internal override IReadOnlyList<(Place Place, Control Control)> Places => [(ConversationPlaces.Text, Transcript), (ConversationPlaces.Field, Input)];

    /// <summary>The menu bar; the window adds its menus.</summary>
    protected MenuStrip MenuBar { get; } = new();

    /// <summary>The status bar, which holds the two labels below.</summary>
    protected StatusStrip StatusBar { get; } = new();

    /// <summary>The left status label: the program's state.</summary>
    protected ToolStripStatusLabel StateLabel { get; }

    /// <summary>The right status label: the folder, or the shell's prompt.</summary>
    protected ToolStripStatusLabel PlaceLabel { get; }

    /// <summary>The control at the bottom of the window: the field, or the control area's list or field in its place.</summary>
    protected Control BottomControl => Area.Current ?? Input;

    // ---- what the window fills in ----

    /// <summary>The window's own pass after the transcript changed (a frame ended, a line went in), after the view and the status bar: the tick, the speech, the attention.</summary>
    protected abstract void OnTranscriptChanged();

    /// <summary>The status bar's two labels for the moment, through <see cref="SetStatus"/>.</summary>
    protected abstract void UpdateStatus();

    /// <summary>The window's own keys that are no command (axChatCloud's Ctrl+O guard), after read to the end and before the command list.</summary>
    protected virtual bool ProcessConsoleKey(Keys keyData) => false;

    /// <summary>After the view took the changed lines and the status bar followed, before the window's own pass: the console window's music.</summary>
    protected virtual void OnModelSynced()
    {
    }

    // ---- the window base's hooks, filled in for every conversation window ----

    protected override void HideForNotice()
    {
        Transcript.Visible = false;
        Input.Visible = false;
        Area.Visible = false;
    }

    /// <summary>The view, and the field or the control area, whichever was in place when the notice closes.</summary>
    protected override void ShowAfterNotice()
    {
        Transcript.Visible = true;
        Input.Visible = Area.Current is null;
        Area.Visible = Area.Current is not null;
    }

    // ---- the field's own hold (docs/axKit/SPEC.md AX-6.4; AxKit.Core/KeyHold, rule 3) ----

    /// <summary>
    /// The hold on the field's Enter: started when the window itself puts the focus back into the field because a
    /// question that arrived by itself has closed (<see cref="FocusFieldByItself"/>). The user was in the question's
    /// list a moment ago and may have an Enter on its way to it; in the field it would send whatever stands there,
    /// a message half typed or nothing at all, which a program under the window takes as its own Enter. Never
    /// started by the user's own move to the field, nor after a list the user opened (axTerminal's recent commands,
    /// whose Enter puts a command into the field for the next Enter to run).
    /// </summary>
    private readonly KeyHold _fieldHold = new();

    /// <summary>
    /// A notice that held its keys (a question, an error, what a run through axKit Tools opened) closes and gives the focus
    /// back to the field: the Enter that answered it, pressed twice, must not send the field either (a doubled Enter
    /// on a notice would otherwise send the message field). After a notice the user opened, the focus goes back as it
    /// came.
    /// </summary>
    protected override void FocusBackAfterNotice(Control target, bool held, bool same)
    {
        if (held && ReferenceEquals(target, Input))
        {
            FocusFieldByItself();
            return;
        }

        base.FocusBackAfterNotice(target, held, same);
    }

    /// <summary>The focus put into the field by the window, in place of a control that arrived by itself or a notice that held: Enter there waits a moment (<see cref="_fieldHold"/>).</summary>
    private void FocusFieldByItself()
    {
        _fieldHold.Start(Environment.TickCount64);
        Input.Focus();
    }

    /// <summary>
    /// Whether Enter in the field may send now, asked where the field's Enter is taken (<see cref="KeyHold"/>, rule
    /// 4: the console window's Enter and Ctrl+Enter): not while the field's hold runs, and then the press is heard.
    /// </summary>
    protected bool FieldTakesEnter()
    {
        if (!_fieldHold.Holding(Environment.TickCount64))
        {
            return true;
        }

        AnswerKeys.HeldBack();
        return false;
    }

    /// <summary>
    /// Whether a key message is the repeat of a key held down and no press (<see cref="AnswerKeys.IsRepeat"/>, the one
    /// rule: the mark Windows gives a repeat, or in a text an Enter within Windows' repeat delay and a margin of the Enter before it, as NVDA
    /// sends a held Enter on), for a conversation window's own filter of its keys: axChatLocal's, which ends the
    /// reading of a reply at a press and must not take a held Enter for one. Asked after the thread's first filter
    /// has taken the message, as every filter a window adds is.
    /// </summary>
    protected static bool IsKeyRepeat(in Message message) => AnswerKeys.IsRepeat(message);

    /// <summary>
    /// Enter in the field, plain or with Ctrl, read before any command or handler of the window: a repeat of it (the
    /// key was down already, or an Enter within Windows' repeat delay and a margin of the one before, <see cref="AnswerKeys.IsRepeat"/>) never
    /// sends, in any conversation window, so that an Enter held down a moment too long does not send again into
    /// whatever the program asks next (one taken by its time has what it cut off said once the key is let go,
    /// <see cref="AnswerKeys.RepeatTaken"/>); and a press within the field's hold is heard and
    /// sends nothing (<see cref="_fieldHold"/>). While an AI assistant's request waits behind the message, the press
    /// shows it and is consumed whole: no message, no command, no line to a shell (<see cref="ShowWaitingRequest"/>,
    /// docs/axKit/mcp.md MC-7.3b). Shift+Enter is the field's own new line and repeats as text does.
    /// </summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData is Keys.Enter or BundleKeys.MainAction && Input.Focused && !NoticeOpen)
        {
            if (AnswerKeys.IsRepeat(msg))
            {
                // No sound: an Enter taken as held by its time alone has what it cut off said once the key is let go.
                AnswerKeys.RepeatTaken(msg);
                return true;
            }

            if (!FieldTakesEnter())
            {
                return true;
            }

            if (ShowWaitingRequest(RequestShowing.AtEnter))
            {
                return true;
            }
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>The bottom of the window, whichever control is there when the notice closes and the one that had the focus is gone (an answered question's list).</summary>
    protected override Control FocusTarget => BottomControl;

    /// <summary>
    /// MC-6.5: the view is the console window's main text, the conversation or the terminal, wherever the focus is: the
    /// focus is nearly always in the field at the bottom, and axKit Tools would otherwise read that field (an empty
    /// message) and never the conversation. The field the focus is in is named beside it (<c>McpChannel</c>).
    /// </summary>
    internal override TextBoxBase? McpMainText(TextBoxBase? focused) => Transcript;

    /// <summary>Everything is announced on the view, the control NVDA reads the window by.</summary>
    protected override Control AnnounceSource => Transcript;

    /// <summary>A reader keeps their line while the notice hides the view (axChatCloud FR-3.3): the notice opened from the view.</summary>
    protected override void OnNoticeOpened(Control? focusBefore) => KeepCaret(keep => keep.NoticeOpened(ReferenceEquals(focusBefore, Transcript)));

    /// <summary>Cleared after the notice's action, so that a system line the action adds does not move a reader's caret.</summary>
    protected override void OnNoticeClosed() => KeepCaret(keep => keep.NoticeClosed());

    // ---- the reader's line and the questions that arrive while he reads (axChatCloud FR-3.3, D33; the maintainer, 2026-12-22) ----

    /// <summary>The one rule of whether the view keeps its caret on its line while it has not the focus (Core's <see cref="CaretKeep"/>).</summary>
    private readonly CaretKeep _caretKeep = new();

    /// <summary>A move of the focus or a notice told to the rule, and the view given its answer.</summary>
    private void KeepCaret(Action<CaretKeep> moved)
    {
        moved(_caretKeep);
        Transcript.KeepCaret = _caretKeep.Keeps;
    }

    /// <summary>The window's focus key between the view and the bottom of the window, Tab, the key named in the words of a question that arrives while the user reads (<see cref="SayBesideReader"/>).</summary>
    private const Keys PlaceKey = Keys.Tab;

    /// <summary>
    /// Whether a list that arrives by itself now leaves the focus where the user reads (Core's
    /// <see cref="QuestionOpening.StaysWithReader"/>): the view is the window's active control (the one with the focus, or
    /// the one that gets it when the window comes to the front) and the user's switch, Go to a question as it arrives
    /// while I read the conversation, is off. Never in a window whose settings have no such switch (axCalc): there every
    /// list takes the focus as before.
    /// </summary>
    protected bool QuestionStaysWithReader => Settings is SignalSettings signals && QuestionOpening.StaysWithReader(ReferenceEquals(ActiveControl, Transcript), signals.GoToQuestionsWhileReading);

    /// <summary>
    /// The words said once as such a list arrives, "Attention. Permission request. Tab goes to it", through the base's
    /// one place of the attention requests (<see cref="AxKitForm.RequestWordBesideReader"/>), the key from this window's
    /// focus keys; kept until the list is visited, and said again each time the window becomes the active one while it
    /// still shows (<see cref="OnActivated"/>). Nothing said, and its sound again at each activation, where
    /// <see cref="AxKitForm.BesideReaderSoundAlone"/>.
    /// </summary>
    protected void SayBesideReader(EventKind kind, AskType type, bool background, bool cuts)
    {
        _unvisited.LeftBeside(new BesideReaderWords(kind, type, background));
        RequestWordBesideReader(kind, type, background, PlaceKeyText, cuts);
    }

    /// <summary>The key named in those words, Tab, as said (<see cref="BundleKeys.Text"/>).</summary>
    protected static string PlaceKeyText => BundleKeys.Text(PlaceKey);

    /// <summary>The list left beside the reader and not visited yet, whose words the window says again as it comes to the front (Core's <see cref="UnvisitedQuestion"/>).</summary>
    private readonly UnvisitedQuestion _unvisited = new();

    /// <summary>
    /// The window becomes the active one while a list that arrived by itself and was left beside the reader still shows
    /// unvisited: its words are said again, after what NVDA reads of the window, and the focus stays where it was (the
    /// second reader's finding of 2026-12-22: said from a window behind, where NVDA speaks nothing, they were never heard).
    /// In a window that hears such a list by its sound alone (<see cref="AxKitForm.BesideReaderSoundAlone"/>, axChatCloud)
    /// its sound is played again in place of the words (the maintainer's answer of 2026-12-23, "The attention sound again").
    /// </summary>
    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        if (_unvisited.AtActivation(RequestShows) is { } words)
        {
            if (BesideReaderSoundAlone)
            {
                Log.Info("Attention request: the window became the active one with a request unvisited beside the reader, its sound again");
                RequestSound(words.Kind);
            }
            else
            {
                RequestWordBesideReader(words.Kind, words.Type, words.Background, PlaceKeyText, cuts: false);
            }
        }
    }

    /// <summary>The control a request put into the area (<see cref="MarkRequestShown"/>); what the area shows is a request while it is this one.</summary>
    private Control? _requestControl;

    /// <summary>
    /// The control the area shows now is a request: what a program or an AI assistant asks (a question of Claude Code, a
    /// permission request, an AI assistant's request to run a command, the field for the user's own words to such a
    /// question), never a list of the window's own, which a command opened (a key of the user's or a run through axKit
    /// Tools). Called by every road a request takes into the area, right after it shows.
    /// </summary>
    protected void MarkRequestShown()
    {
        _requestControl = Area.Current;
        // A request that took the focus as it was shown had its Enter before this mark: the keep of the view's line is told now.
        if (Area.ContainsFocus)
        {
            KeepCaret(keep => keep.RequestMarked());
        }
    }

    /// <summary>Whether the area shows a request now (<see cref="MarkRequestShown"/>): unlike the area's <c>Arrived</c>, never a list of the window's own that a run through axKit Tools opened.</summary>
    protected bool RequestShows => Area.Current is { } shown && ReferenceEquals(shown, _requestControl);

    /// <summary>
    /// The one guard of every list or field of the window's own (a command's: Recent commands, Open a conversation,
    /// Choose the model, a line entered from the view): while a request shows unanswered, the command is refused with
    /// "Answer the question first. Tab goes to it" (the key left out while the focus is in the request) and the request
    /// stays; true when it was refused, and the caller
    /// returns. Asked first by every caller of the area's <c>ShowList</c> and <c>ShowField</c> that is not a request's
    /// own road (<c>OwnListGuardTests</c>; bundle AX-6.4: a request is never emptied unanswered).
    /// </summary>
    protected bool OwnListRefused()
    {
        if (!RequestShows)
        {
            return false;
        }

        // The key is named only while the focus is elsewhere: from the request itself, Tab would leave it.
        var inRequest = ActiveControl is { } active && (ReferenceEquals(active, Area) || Area.Contains(active));
        Refuse(inRequest ? QuestionOpening.AnswerFirstWords : QuestionOpening.AnswerFirst(PlaceKeyText));
        return true;
    }

    /// <summary>The bold font of the field's name line, the window's own: the one before disposed when a new one is made (<see cref="ApplyFont"/>), the last with the window (<see cref="Dispose(bool)"/>).</summary>
    private Font? _inputNameFont;

    protected override void ApplyFont(Font font)
    {
        Transcript.Font = font;
        Input.Font = font;
        var before = _inputNameFont;
        _inputNameFont = new Font(font, FontStyle.Bold);
        _inputName.Font = _inputNameFont;
        before?.Dispose();
        _inputName.Height = TextRenderer.MeasureText("Wg", font).Height + 6;
        Area.Font = font;
        FitBottom();
    }

    /// <summary>The window's controls go first, then the name line's bold font, which no control uses any more.</summary>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _inputNameFont?.Dispose();
        }
    }

    /// <summary>
    /// The bottom of the window after the font or the size changed: the field is three lines of its font and never more
    /// than a third of the window, so a larger text makes the lines taller, the view keeps the rest, and a message past
    /// the field's rows wraps and scrolls (the bundle's text size rule); the control area never goes below the field's
    /// height, and never past half the window by its own rule.
    /// </summary>
    private void FitBottom()
    {
        var line = TextRenderer.MeasureText("Wg", Input.Font).Height;
        Input.Height = Math.Max(line + 8, Math.Min(line * 3 + 8, ClientSize.Height / 3));
        Area.MinimumHeight = Input.Height;
        Area.FitHeight();
    }

    /// <summary>The update's steps as system lines in the transcript (axChatCloud FR-1.10).</summary>
    protected override void UpdateNoted(string message) => Model.AddSystemLine(message);

    /// <summary>A settings file that could not be read is a system line, not a notice over the start of the program.</summary>
    protected override void SettingsNotRead(string error) =>
        Model.AddSystemLine(SettingsFile.Heading(error) + " " + error);

    /// <summary>A sentence about the start is a system line (AX-9.5a).</summary>
    protected override void StartNote(string sentence) => Model.AddSystemLine(sentence);

    /// <summary>A settings file that could not be written is a system line too (AX-5.9).</summary>
    protected internal override void SettingsNotSaved(string sentence) => Model.AddSystemLine(sentence);

    /// <summary>An error the user must see: logged, a system line in the transcript, the status, and the notice (axChatCloud FR-13.1).</summary>
    protected sealed override void Fail(string message)
    {
        Log.Error(message);
        Model.AddSystemLine(message);
        UpdateStatus();
        ShowError(FailTitle, message, recorded: FailTitle);
    }

    /// <summary>The focus starts in the field (axChatCloud FR-6.1, axTerminal AT-2.2); a notice shown by what follows takes it from here and gives it back.</summary>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Input.Focus();
    }

    // ---- keys and focus (axChatCloud FR-6, axTerminal AT-2.2) ----

    /// <summary>
    /// The keys that are no command: read to the end, a pattern of a modifier pair with any quick key letter, then the
    /// window's own (<see cref="ProcessConsoleKey"/>). The focus keys, find, the bookmark, the music and the window's
    /// menu keys are its command list (app-kit AK-2), which the base runs after this.
    /// </summary>
    protected sealed override bool ProcessWindowKey(Keys keyData)
    {
        // Ctrl+Alt with a quick key letter reads that kind of line to the end, from anywhere (axChatCloud FR-5, D36).
        if ((keyData & Keys.Modifiers) == _keys.ReadToEnd && Transcript.ReadToEnd(keyData & Keys.KeyCode))
        {
            return true;
        }

        return ProcessConsoleKey(keyData);
    }

    /// <summary>
    /// The key test's words (AX-8.12) for the keys that are no command of the list: Ctrl+Alt with a quick key letter
    /// from anywhere, and in the view its quick keys, the bookmark letter, the line number and the way back.
    /// </summary>
    protected override string? KeyTestOwn(Keys key)
    {
        var code = key & Keys.KeyCode;
        var modifiers = key & Keys.Modifiers;
        var quick = _keys.QuickKeys.FirstOrDefault(k => k.Key == code);
        if (modifiers == _keys.ReadToEnd && quick is not null)
        {
            return $"reads every {quick.Name} from the caret's line to the end";
        }

        if (Input.Focused && key == Keys.Enter)
        {
            // The field's Enter is each window's own handler (a message to Claude, a command line to the shell).
            return "sends what the field holds";
        }

        if (!Transcript.Focused || modifiers is not (Keys.None or Keys.Shift))
        {
            return null;
        }

        if (quick is not null)
        {
            return $"moves to the {(modifiers == Keys.Shift ? "previous" : "next")} {quick.Name}";
        }

        if (modifiers == Keys.Shift)
        {
            return null;
        }

        return code == _keys.BookmarkToggle ? "bookmarks this line, or takes its bookmark away"
            : code == _keys.LineNumber ? "says the line number"
            : code == _keys.JumpBack ? "goes back to the line before the jump"
            : null;
    }

    /// <summary>Tab, Shift+Tab and the bundle's focus keys: the view, or the control at the bottom when the view has the focus.</summary>
    private void SwitchPlace()
    {
        if (Transcript.Focused)
        {
            BottomControl.Focus();
        }
        else
        {
            Transcript.Focus();
        }
    }

    /// <summary>
    /// Alt+1, Alt+2 and the Navigate menu (axChatCloud FR-6.5, D26): the control takes the focus, and NVDA announces the
    /// change. When it has the focus already, its name is spoken instead, so the key also answers "where am I".
    /// </summary>
    protected void GoTo(Control control)
    {
        if (control.Focused)
        {
            Announce(control.AccessibleName ?? string.Empty, true);
            return;
        }

        control.Focus();
    }

    /// <summary>
    /// The field comes back in the control area's place, with the focus when the area had it. When what closes
    /// arrived by itself (a question a program asked, <see cref="ControlArea.Arrived"/>), the field's Enter then waits
    /// a moment (<see cref="FocusFieldByItself"/>); after a list the user opened it does not.
    /// </summary>
    protected virtual void CloseArea()
    {
        if (Area.Current is null)
        {
            return;
        }

        var focus = Area.ContainsFocus;
        var arrived = Area.Arrived;
        Input.Visible = !NoticeOpen;
        if (focus && arrived)
        {
            FocusFieldByItself();
        }
        else if (focus)
        {
            Input.Focus();
        }

        Area.Clear();
    }

    /// <summary>m, the window's own key for it (<see cref="TranscriptKeys.BookmarkLine"/>, Ctrl+K in axChatCloud) or Navigate → Bookmark this line (axChatCloud FR-3.9): the model adds or removes the bookmark line and the result is spoken.</summary>
    private void ToggleBookmark(Line line)
    {
        if (Model.ToggleBookmark(line) is not ({ } bookmark, var added))
        {
            Announce("Line gone", true);
            return;
        }

        Announce($"{bookmark.Text} {(added ? "added" : "removed")}", true);
    }

    // ---- the transcript and the status bar ----

    /// <summary>The model changed: the view takes the lines, the status bar follows (and the console window's music), then the window's own pass.</summary>
    private void OnModelChanged()
    {
        Transcript.Sync(Model.Lines);
        UpdateStatus();
        OnModelSynced();
        OnTranscriptChanged();
    }

    /// <summary>The two status labels, fitted into the strip when either changed (axChatCloud §6.2).</summary>
    protected void SetStatus(string state, string place)
    {
        if (Input.NavigationMode)
        {
            // AX-8.13: a command field in navigation mode, said with the state wherever the status is read (F9 too).
            state += ", field in " + TextModes.StatusPart;
        }

        if (StateLabel.Text == state && PlaceLabel.Text == place)
        {
            return;
        }

        StateLabel.Text = state;
        PlaceLabel.Text = place;
        StatusLayout.Fit(StatusBar, StateLabel, PlaceLabel);
    }

    // ---- find (axChatCloud FR-3.7, axTerminal AT-4.5) ----

    /// <summary>Ctrl+F: the bundle's Find notice over the view's search. Find next closes it and searches from the caret; an empty field keeps it open. axTerminal searches its screen view instead while one shows (its SPEC.md AT-9.10).</summary>
    protected virtual void FindDialog() => ShowFind(text => Transcript.Find(text, backward: false));

    /// <summary>F3 and Shift+F3: the last text again from the caret; the Find notice when there is none yet.</summary>
    protected virtual void FindNext(bool backward)
    {
        if (FindText.Length == 0)
        {
            FindDialog();
            return;
        }

        Transcript.Find(FindText, backward);
    }

    // ---- the menu items every conversation window has, for the window to place ----

    /// <summary>Find…, Find next and Find previous as commands of the Navigate menu (axChatCloud FR-3.7).</summary>
    protected void AddFindItems(ToolStripMenuItem menu)
    {
        // Each moves the caret in the conversation: read for the gate, the place for the contract (app-kit.md AK-2.7).
        Add(menu, new Command("&Find...", BundleKeys.Find, FindDialog) { Mark = CommandMark.Read, Text = TextTaken.Free, Moves = true });
        Add(menu, new Command("Find &next", BundleKeys.FindNext, () => FindNext(backward: false)) { Mark = CommandMark.Read, Moves = true });
        Add(menu, new Command("Find &previous", BundleKeys.FindPrevious, () => FindNext(backward: true)) { Mark = CommandMark.Read, Moves = true });
    }

    /// <summary>Next bookmark and Previous bookmark for the Navigation menu (axChatCloud FR-3.9), with the view's letters named; Bookmark this line is Context's (<see cref="CreateTranscriptContext"/>).</summary>
    protected void AddBookmarkItems(ToolStripMenuItem menu)
    {
        var view = _transcriptName.ToLowerInvariant();
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Next bookmar&k", null, (_, _) => Transcript.JumpToBookmark(backward: false)) { ShortcutKeyDisplayString = $"{BundleKeys.Text(_keys.Bookmark.Key)} in the {view}" }, CommandMark.Open));
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Pre&vious bookmark", null, (_, _) => Transcript.JumpToBookmark(backward: true)) { ShortcutKeyDisplayString = $"Shift+{BundleKeys.Text(_keys.Bookmark.Key)} in the {view}" }, CommandMark.Open));
    }

    /// <summary>
    /// The field as the window's taking of a chosen line (<see cref="TranscriptView.LineChosen"/>) will make it, its
    /// number and the count with it; null when the line goes nowhere. The window's own taking calls it too, so that the
    /// question a run through axKit Tools asks names exactly what the field will hold. By default the line alone.
    /// </summary>
    protected virtual string? FieldWithChosenLine(int number, int count, string line) => line;

    /// <summary>
    /// The bar's Context menu of a conversation window (AX-9.11): what acts on the line the transcript's
    /// caret is on and the selection: the line handed to the window (<paramref name="chooseText"/>: axChatCloud's quote
    /// into the message, axTerminal's copy into the field), Bookmark this line (a command with its key), Copy the
    /// selection. Shift+F10, the Applications key and a right click in the transcript and the field open it
    /// (<see cref="AxKitForm.ContextFromControl"/>).
    /// </summary>
    protected ToolStripMenuItem CreateTranscriptContext(string chooseText)
    {
        var view = _transcriptName.ToLowerInvariant();
        var menu = new ToolStripMenuItem();
        // Act, with the line in the question: a tool that chose the line with Find would put words of its choice into
        // the field the user's next Enter sends. What the question names is the field as the window's own taking of the
        // line makes it, from the line the choice hands on, never the caret's line of the text box, which a reading
        // break splits.
        menu.DropDownItems.Add(CommandPalette.Carrying(CommandPalette.Marked(new ToolStripMenuItem(chooseText, null, (_, _) => Transcript.ChooseLine()) { ShortcutKeyDisplayString = $"Enter in the {view}" }, CommandMark.Act),
            () => AxKit.Core.Mcp.McpRun.PutInField(Transcript.ChosenLine() is { } line ? FieldWithChosenLine(line.Number, line.Count, line.Text) : null)));
        var bookmark = Add(menu, new Command("&Bookmark this line", _keys.BookmarkLine, Transcript.ToggleBookmark) { Mark = CommandMark.Change });
        bookmark.ShortcutKeyDisplayString = $"{BundleKeys.Text(_keys.BookmarkLine)}, or {BundleKeys.Text(_keys.BookmarkToggle)} in the {view}";
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Copy the selection", null, (_, _) => Transcript.Copy()) { ShortcutKeyDisplayString = $"Ctrl+C in the {view}" }, CommandMark.Act));
        ContextFromControl(Transcript);
        ContextFromControl(Input);
        return menu;
    }
}
