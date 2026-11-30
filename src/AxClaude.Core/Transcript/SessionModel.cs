using System.Text;
using System.Text.RegularExpressions;
using AxKit.Core.Transcript;

namespace AxClaude.Core.Transcript;

/// <summary>
/// What the last frame showed of Claude's work (<see cref="SessionModel.Work"/>; docs/axClaude/events-and-grounding.md
/// EG-1.2): a spinner row or "esc to interrupt" (<see cref="ScreenWork.Working"/>), a mode line with neither
/// (<see cref="ScreenWork.Idle"/>), or no mode line read in that frame, so the screen says nothing either way
/// (<see cref="ScreenWork.Unknown"/>).
/// </summary>
public enum ScreenWork { Unknown, Idle, Working }

/// <summary>
/// Owns the transcript: the ordered list of lines built from the screen plus the marker and system lines the app
/// inserts, on the bundle's <see cref="LineStore"/>, which holds the lines, the screen, the parser, the bookmarks and
/// the cap. Feed it the raw console bytes; it raises <see cref="LineStore.Changed"/> at the end of every frame.
/// Single threaded: call everything from one thread.
/// </summary>
public sealed partial class SessionModel : ClaudeModel
{
    /// <summary>A sent message and the block the app prints for it (FR-4.1); <see cref="Placed"/> once the block is in the transcript, which happens once.</summary>
    private sealed record PendingSend(string Text, IReadOnlyList<Line> Block, DateTime Created)
    {
        public bool Placed { get; set; }
    }

    // A send whose echo never came is forgotten after this, counted only while Claude is idle: a message queued behind
    // a long step (a subagent, a slow build) is echoed when Claude gets to it, however long that takes.
    private static readonly TimeSpan PendingLifetime = TimeSpan.FromMinutes(30);

    /// <summary>Spoken when Ctrl+O replaces the prompt with Claude's detailed view, and when the prompt is back.</summary>
    public const string TranscriptViewOpened = "Claude's detailed view is on. Press Ctrl+O to turn it off.";
    public const string TranscriptViewClosed = "Claude's detailed view is off.";

    private readonly List<PendingSend> _pending = [];
    /// <summary>The last line of the previous run in this window, set by <see cref="ResetScreen"/>: the replay marking starts after it (FR-4.8).</summary>
    private Line? _runBoundary;
    private Line? _anchor;

    /// <summary>
    /// Claude is repainting the conversation from the top of the screen (<see cref="OnHomed"/>): the lines it prints
    /// are copies and stay hidden. The repaint is one burst of many frames, so it ends when the output goes quiet
    /// (<see cref="EndFrame"/>), not with the frame that started it.
    /// </summary>
    private bool _repainting;

    /// <summary>The first row of this run's banner ("Claude Code v2.1.309", then the model and the folder); null until Claude draws it.</summary>
    private Line? _banner;
    private Line? _responseStartedFor;

    public SessionModel(int columns, int rows)
        : base(columns, rows)
    {
        AttachScreen();
    }

    /// <summary>Claude's cursor sits on a prompt row, so it is waiting for an answer (FR-7.2).</summary>
    public override bool PromptPending { get; protected set; }

    /// <summary>The question Claude waits on, read off the screen (<see cref="QuestionReader"/>); null while none is pending.</summary>
    public override Question? PendingQuestion { get; protected set; }

    /// <summary>Claude waits for the user's own words for an answer (after "Other"), on its "Enter text for …" row.</summary>
    public override bool AwaitsText => TextPrompt is not null;

    /// <summary>
    /// The "Enter text for option 4 (Other), or Escape for the list:" row Claude waits on, up to its own end
    /// (<see cref="LineClassifier.TextPromptOf"/>): what the user types is drawn after it on the same row, and with
    /// it the window took every key of a typed answer for a new thing to show (until 2026-11-27); null when it waits on none.
    /// </summary>
    public override string? TextPrompt { get; protected set; }

    /// <summary>
    /// The screen of Claude's that waits for keys named on its hint row (<see cref="ScreenReader"/>: <c>/status</c>,
    /// <c>/tasks</c>, <c>/help</c> …); null when none waits. <see cref="PromptPending"/> is set while one does.
    /// </summary>
    public override ClaudeScreen? PendingScreen { get; protected set; }

    /// <summary>
    /// The feedback drafts Claude's mode line counts ("1 feedback draft"): queued by Claude Code's SendFeedback tool
    /// and waiting in /feedback, which the app opens when the count rises (D33). Zero until a mode line counts one.
    /// </summary>
    public override int FeedbackDrafts { get; protected set; }

    /// <summary>
    /// The title of the draft Claude printed its card for last ("Product feedback drafted: &lt;title&gt;"), the one
    /// /feedback opens on (<see cref="FeedbackDraftWatch"/>); null until a card is drawn. Read only with
    /// <see cref="DetectScreens"/>, as the card's rows are.
    /// </summary>
    public override string? DraftTitle { get; protected set; }

    /// <summary>Look for screens that wait on a hint row (<see cref="PendingScreen"/>) and hide the feedback card; off with the Answer from a list option (<c>QuestionNotices</c>).</summary>
    public override bool DetectScreens { get; set; } = true;

    /// <summary>A spinner row or an "esc to interrupt" hint was on screen at the end of the last frame.</summary>
    public override bool Working { get; protected set; }

    /// <summary>
    /// What the last frame showed of Claude's work, telling a frame that showed Claude idle from one that showed no
    /// mode line at all, which <see cref="Working"/> cannot (EG-1.2): a screen of Claude's over the prompt, a question,
    /// the moments before the first mode line. <see cref="ScreenWork.Unknown"/> from the start of a run.
    /// </summary>
    public ScreenWork Work { get; private set; }

    /// <summary>
    /// Rises by one whenever the conversation or the run starts afresh: a start, a restart, New session and a folder
    /// change (<see cref="StartRun"/>), and Claude's own /clear (<see cref="ClearConversation"/>). Whoever keeps state
    /// about the turn in progress forgets it when the number changes (EG-1.3, EG-4.9).
    /// </summary>
    public int Epoch { get; private set; }

    /// <summary>
    /// Whether a turn of Claude's is open, as the window learns it from better evidence than the screen (Claude Code's
    /// turn marks and events, EG-1.4); null while the window has none, and then the screen decides, as
    /// <see cref="Working"/> says. With a value it takes <see cref="Working"/>'s place where a sent message's block is
    /// held or placed (<see cref="Busy"/>), and nowhere else.
    /// </summary>
    public bool? TurnOpen { get; set; }

    /// <summary>
    /// Claude is busy with a turn, for the three rules that hold a sent message's block back until Claude takes it up
    /// (<see cref="Send"/>, <see cref="PlaceBlocksWithoutEcho"/>, the expiry of a send in <see cref="CompleteFrame"/>):
    /// the window's word when it has one, else the screen's. A screen can show no sign of work while a turn runs.
    /// </summary>
    private bool Busy => TurnOpen ?? Working;

    /// <summary>
    /// While set, every line Claude prints is hidden: a restart in the same folder with --continue replays a
    /// conversation the window already shows (FR-4.8). The window clears it once Claude is ready; a question or an
    /// exit before that shows the hidden lines after all (<see cref="ShowHiddenLines"/>).
    /// </summary>
    public override bool HideReplay { get; set; }

    public override string? Spinner { get; protected set; }

    /// <summary>Messages Claude shows as queued inside its working block (sent while it was busy, not yet taken up).</summary>
    public override int QueuedMessages { get; protected set; }

    /// <summary>Ctrl+O opened Claude's detailed transcript view: the prompt is gone until Ctrl+O is pressed again.</summary>
    public override bool TranscriptViewOpen { get; protected set; }

    public override string? Mode { get; protected set; }

    /// <summary>
    /// The background work Claude's mode line counts, "1 shell" or "1 shell, 2 agents"; null when none runs. Kept while
    /// a screen of Claude's hides the mode line, like <see cref="Mode"/>.
    /// </summary>
    public override string? Background { get; protected set; }

    /// <summary>
    /// The agents Claude Code's panel of running agents shows, top to bottom, read off its rows in either form
    /// (<see cref="LineClassifier.AgentOf"/>); empty when the panel is gone. What the latest frame with a mode line
    /// shows: kept while a screen of Claude's hides the mode line, like <see cref="Background"/>, so that /tasks
    /// opened over the panel does not read as every agent finished. The same list object for as long as the rows
    /// stay as they are, so a redraw costs nothing; <see cref="AgentPanel.Changes"/> says what changed between two.
    /// </summary>
    public override IReadOnlyList<BackgroundAgent> BackgroundAgents { get; protected set; } = [];

    /// <summary>
    /// The number in Claude Code's row "Waiting for 2 background agents to finish", shown when a turn has ended
    /// and background agents still run; zero while the row is not shown. Kept like <see cref="BackgroundAgents"/>.
    /// </summary>
    public override int BackgroundAgentsAwaited { get; protected set; }

    /// <summary>
    /// The dynamic workflows Claude Code's live rows show, top to bottom (<see cref="LineClassifier.WorkflowOf"/>: the
    /// name, the percent, the steps done of all, the time); empty when no such row is shown. Kept like
    /// <see cref="BackgroundAgents"/>, and the same list object for as long as the rows read the same.
    /// </summary>
    public override IReadOnlyList<BackgroundWorkflow> BackgroundWorkflows { get; protected set; } = [];

    /// <summary>The number in Claude Code's row "Waiting for 1 dynamic workflow to finish"; zero while the row is not shown. Kept like <see cref="BackgroundAgents"/>.</summary>
    public override int BackgroundWorkflowsAwaited { get; protected set; }

    /// <summary>
    /// Work in the background of a kind axClaude does not know: the progress rows with the mark whose details match
    /// no known form (<see cref="ClaudeCodeTexts.ProgressRow"/>), one thing each, or the number of a waiting row of
    /// another kind, the larger of the two, since both may show the same things. Kept like <see cref="BackgroundAgents"/>.
    /// </summary>
    public override int BackgroundUnknown { get; protected set; }

    /// <summary>
    /// Show Claude Code's live progress rows in the conversation (FR-7.10; the user's option, off at first): the agents'
    /// rows, the workflows' rows, the waiting row, as <see cref="LineKind.Progress"/> lines, which are never spoken.
    /// Off, they are hidden with the mode line. Either way they count as interface rows for the chrome block, so the
    /// spinner and the mode line above them stay hidden. Applies from the next frame end.
    /// </summary>
    public override bool ShowProgressRows { get; set; }

    /// <summary>The agent rows of the frame being read, bottom to top, and those <see cref="BackgroundAgents"/> was made from.</summary>
    private readonly List<string> _agentRows = [];
    private readonly List<string> _agentRowsShown = [];
    private int _agentsAwaited;

    /// <summary>The same for the workflows' rows and <see cref="BackgroundWorkflows"/>, and the counts of the frame being read.</summary>
    private readonly List<string> _workflowRows = [];
    private readonly List<string> _workflowRowsShown = [];
    private int _workflowsAwaited;
    private int _unknownRows;
    private int _unknownAwaited;

    /// <summary>The last waiting row read and what it said, so that an unchanged one is not matched again.</summary>
    private string? _waitText;
    private BackgroundKind _waitKind;
    private int _waitCount;

    /// <summary>The lines of the progress rows of the frame being read, which <see cref="Classify"/> gives <see cref="LineKind.Progress"/>.</summary>
    private readonly List<Line> _progressLines = [];

    /// <summary>The lines made or written since the last frame's end; emptied when a frame has been read (<see cref="ApplyChrome"/>).</summary>
    private readonly HashSet<Line> _rewritten = [];

    /// <summary>
    /// The rows at or above the cursor that stood in the conversation at the last frame's end, visible, and were not
    /// written since: lines the user may have read, which are never taken for a slash-command list drawn under them
    /// (<see cref="HideCompletionRows"/>). Of the frame being read.
    /// </summary>
    private readonly HashSet<Line> _stood = [];

    public override string? SessionName { get; protected set; }

    /// <summary>
    /// The name Claude was started with (<c>--name demo</c>, FR-8.6), which the window sets: Claude draws it on a row
    /// of its own above the prompt (" demo", 2.1.309), chrome like the mode line; unknown to the model, it closed the
    /// chrome block there, the mode line was never read and "Ready" never came (found by tools/AxAutomate, 2026-10-23).
    /// The title is no help: Claude replaces it with a summary of the conversation.
    /// </summary>
    public override string? StartName { get; set; }

    /// <summary>Raised once per response marker when the first reply, thinking or tool line appears after it.</summary>
    public override event Action? ResponseStarted;

    /// <summary>Raised with the text of one of Claude's own bracketed announcement rows, such as "accept edits on".</summary>
    public override event Action<string>? Announcement;

    /// <summary>
    /// Raised with the letter of each of Claude Code's turn marks in the console stream (OSC 133; EG-1.1): <c>A</c> a
    /// turn starts, <c>C</c> and <c>D</c> it ends. Other letters are not raised. Raised inside <see cref="LineStore.Feed"/>,
    /// as <see cref="LineStore.Bell"/> and the frame end's <see cref="LineStore.Changed"/> are, so the three arrive in the
    /// order of the stream.
    /// </summary>
    public event Action<char>? Marked;

    /// <summary>
    /// The output went quiet (the app calls this after 100 ms without output, and at exit): the frame work of
    /// <see cref="CompleteFrame"/>, and the end of a repaint, which arrives as one burst of frames.
    /// </summary>
    public override void EndFrame()
    {
        CompleteFrame();
        _repainting = false;
    }

    /// <summary>
    /// Claude draws its banner once per run, and again under the prompt when it redraws its screen in place, as it does
    /// when it strips an invisible character from a message sent in its first moments ("Removed 1 invisible character ·
    /// review and press Enter to send", Claude Code 2.1.309; the trust-banner-fast fixture). The copy is a repaint:
    /// the banner row and the rows after it that repeat the first banner's are hidden, as a repaint from the top is.
    /// A restart is a new run, with a banner of its own.
    /// </summary>
    private void HideRepeatedBanner()
    {
        for (var r = 0; r < Rows; r++)
        {
            if (_screen.LineAt(r) is not { } line || !LineClassifier.IsBannerTop(line.Text))
            {
                continue;
            }

            if (_banner is null || !_lines.Contains(_banner))
            {
                _banner = line;
                continue;
            }

            if (line == _banner)
            {
                continue;
            }

            line.RepaintHidden = true;
            var first = _lines.IndexOf(_banner);
            for (var k = 1; k <= 2 && first + k < _lines.Count && _screen.LineAt(r + k) is { } next && next.Text == _lines[first + k].Text; k++)
            {
                next.RepaintHidden = true;
            }
        }
    }

    /// <summary>
    /// The lines of a message's draft under its prompt row (<c>$  What is 2 plus 2?</c>, then <c>Answer in one line.</c>),
    /// while the message waits for its echo: the prompt row is chrome, and the rows under it are below the cursor and
    /// chrome too, until Claude draws something under them, as it does when it refuses an early Enter and draws its
    /// screen again below (the early-two-lines fixture, 2026-10-23); the second line then showed in the conversation.
    /// A row that continues a pending message's text after such a prompt row is hidden as a copy.
    /// </summary>
    private void HideDraftRows()
    {
        if (_pending.Count == 0)
        {
            return;
        }

        for (var r = 0; r < Rows; r++)
        {
            if (_screen.LineAt(r) is not { ChromeHidden: true } prompt || !prompt.Text.StartsWith(ClaudeCodeTexts.PromptDollar) || prompt.Text.Length < 2)
            {
                continue;
            }

            var draft = Squeeze(prompt.Text[1..]);
            if (draft.Length == 0)
            {
                continue;
            }

            foreach (var send in _pending)
            {
                var target = Squeeze(send.Text);
                if (!target.StartsWith(draft, StringComparison.Ordinal))
                {
                    continue;
                }

                for (var next = r + 1; next < Rows && draft.Length < target.Length && _screen.LineAt(next) is { } row && row.Text.Length > 0; next++)
                {
                    var longer = draft + Squeeze(row.Text);
                    if (!target.StartsWith(longer, StringComparison.Ordinal))
                    {
                        break;
                    }

                    draft = longer;
                    row.RepaintHidden = true;
                }

                break;
            }
        }
    }

    /// <summary>Recomputes chrome, classification, echo handling and status from the current screen.</summary>
    protected override void CompleteFrame()
    {
        if (!Busy && QueuedMessages == 0)
        {
            // A loop, not RemoveAll with a lambda: that captured the clock and allocated on every idle frame (D24).
            var now = Clock();
            for (var i = _pending.Count - 1; i >= 0; i--)
            {
                if (now - _pending[i].Created > PendingLifetime)
                {
                    _pending.RemoveAt(i);
                }
            }
        }

        _screen.PullRowText();
        KeepFrame();
        _anchor = ApplyChrome(out var spinner, out var mode, out var background, out var drafts, out var working);
        HideRepeatedBanner();
        HideDraftRows();
        Spinner = spinner;
        if (mode is not null)
        {
            Background = background;
            FeedbackDrafts = drafts;
            BackgroundAgentsAwaited = _agentsAwaited;
            BackgroundWorkflowsAwaited = _workflowsAwaited;
            BackgroundUnknown = Math.Max(_unknownRows, _unknownAwaited);
            ReadAgents();
            ReadWorkflows();
        }

        Mode = mode ?? Mode;
        Working = working;
        Work = working ? ScreenWork.Working : mode is not null ? ScreenWork.Idle : ScreenWork.Unknown;
        Classify();
        JoinWrappedRows();
        HandleEchoes();
        PlaceBlocksWithoutEcho();
        var promptRow = PromptRowAtCursor();
        PromptPending = promptRow >= 0;
        PendingQuestion = PromptPending ? QuestionReader.Read(ScreenRows(), promptRow, Columns) : null;
        TextPrompt = PromptPending && _screen.LineAt(promptRow) is { } prompt && LineClassifier.IsTextPrompt(prompt.Text) ? LineClassifier.TextPromptOf(prompt.Text) : null;
        if (!PromptPending && DetectScreens && !working && SurveyAboveCursor())
        {
            // A feedback survey above Claude's own prompt waits as a question too, answered by its key alone.
            PendingQuestion = SurveyReader.Read(ScreenRows(), _screen.CursorRow);
            PromptPending = PendingQuestion is not null;
        }

        // A screen of Claude's that waits on its hint row waits for the user just as a question does (D33).
        PendingScreen = PromptPending || !DetectScreens ? null : ReadPendingScreen();
        PromptPending |= PendingScreen is not null;
        CheckResponseStarted();
        Trim();
        RaiseChanged();
    }

    /// <summary>
    /// Records that the user sent a message and prints its exchange block: the input marker, the message lines, a
    /// blank line, the output marker and a blank line (FR-4.1). While Claude is idle the block goes in at once at
    /// the end of the conversation, above the chrome block, where the <c>you:</c> echo is about to appear (and is
    /// hidden). While Claude works the message is held outside the conversation: Claude queues it and draws it
    /// inside its working block, and the block is printed only when Claude takes the message up and echoes it
    /// (FR-4.7), so the message and its response arrive together. Nothing is moved afterwards (D22).
    /// Returns false when no block applies (empty text, a slash command, or an answer to a waiting prompt; a message
    /// the user sends into a question on purpose, FR-2.10, gets its block with <paramref name="evenWhilePrompting"/>).
    /// </summary>
    public override bool Send(string text, bool evenWhilePrompting = false)
    {
        var trimmed = text.Trim();
        if (trimmed.Length == 0 || trimmed.StartsWith(ClaudeCodeTexts.CommandStart) || (PromptPending && !evenWhilePrompting))
        {
            return false;
        }

        // The exchange block (FR-4.1), made as every source's is (ClaudeModel.ExchangeBlock). Classify skips app
        // lines, so the markers' levels stick and a message line is never mistaken for a label.
        var block = ExchangeBlock(trimmed);
        var send = new PendingSend(trimmed, block, Clock());
        _pending.Add(send);
        if (!Busy)
        {
            InsertBlock(send, AnchorIndex());
            RaiseChanged();
        }

        return true;
    }

    /// <summary>
    /// The newest send of <paramref name="text"/> that Claude has not echoed, taken back (<see cref="ClaudeModel.TakeBack"/>):
    /// out of the sends waiting for their echo, its block out of the conversation when it was put there, and its
    /// number given again when no block was made after it.
    /// </summary>
    public override void TakeBack(string text)
    {
        var trimmed = text.Trim();
        var index = _pending.FindLastIndex(send => send.Text == trimmed);
        if (index < 0)
        {
            return;
        }

        var send = _pending[index];
        _pending.RemoveAt(index);
        if (send.Placed)
        {
            foreach (var line in send.Block)
            {
                _lines.Remove(line);
            }
        }

        var marker = send.Block[0].Text;
        var last = $"# Input {ExchangeCount}";
        if (marker == last || marker.StartsWith(last + " (", StringComparison.Ordinal))
        {
            ExchangeCount--;
        }

        RaiseChanged();
    }

    /// <summary>
    /// Whether Claude's prompt row holds the text sent, whole (<see cref="DraftAt"/>): the draft on the nearest prompt
    /// row at or above the cursor, read from its start to the cursor's row, is the text, blanks aside, since a draft
    /// wraps at the width wherever the screen breaks it. Claude drops an Enter in its first seconds after the prompt
    /// shows, leaving the message typed and unsent (found by tools/QaRun, 2026-10-23); the window sends Enter again
    /// while this holds (FR-2.1), and since the fourth review of 2026-11-27 a message's Enter waits for it
    /// (<see cref="QueuedWrite.MessageEnter"/>). Until the fifth review of that day any row that began with a dollar
    /// sign and a blank and held the text's first forty characters anywhere passed: a reply's row quoting a command,
    /// a row that held the message and more, a row that held the start of a longer one (L5). Both sides are compared as
    /// Claude Code draws them (the sixth review of that day, F4): without blanks and without every character
    /// <see cref="AxKit.Core.DisplayText"/> calls hidden, which Claude Code takes out of a prompt ("Removed 1
    /// invisible character from your prompt", <see cref="ClaudeCodeTexts.RemovedFromPrompt"/>); and a line of the
    /// message, which the window writes in one piece, may stand on the row as the mark of a paste
    /// (<see cref="ClaudeCodeTexts.PastedMark"/>, the one form a recording shows). The shell mode's row is in no
    /// recording yet; its form here is the one the fifth review assumed, and it is to be recorded before the release.
    /// The seventh review of that day: the row is read as the last frame's end showed it (K3, <see cref="KeepFrame"/>);
    /// a text that holds a hidden character is held only by a row that shows it with that character (K4: no Enter
    /// goes for a text the row was not seen with), the comparison without them staying for a text that has none; and
    /// a blank between two words on one row counts, only a row join may lose one (L3, <see cref="DraftIs"/>). The eighth
    /// review of 2026-11-28 (M1): a line end or a tab is no hidden character (<see cref="AxKit.Core.DisplayText.HoldsHidden"/>),
    /// and the user's own message (<paramref name="hiddenAside"/>) is compared without its hidden characters, as until
    /// the seventh review: the user wrote them, and Claude Code taking one out harms nothing; its second Enter is never
    /// sent (<see cref="QueuedWrite.EnterAgain"/>).
    /// </summary>
    public override bool PromptHolds(string text, bool hiddenAside = false)
    {
        var keepHidden = !hiddenAside && AxKit.Core.DisplayText.HoldsHidden(text);
        var lines = text.Trim().Replace("\r\n", "\n").Split('\n').Select(line => Squeezed(line, keepHidden)).ToList();
        if (lines.All(line => line.Length == 0))
        {
            return false;
        }

        // The cursor stands on the draft's last line: its prompt row is up to one row per line above, and one more for
        // each screen width the text wraps over, a few more besides.
        var wrapped = Columns > 0 ? text.Length / Columns : 0;
        return DraftAt(_frameRows, _frameCursor, 4 + lines.Count + wrapped) is { } draft && DraftIs(draft, lines, keepHidden);
    }

    /// <summary>
    /// Claude Code's own line about the draft on its prompt row, as the last frame's end showed it (the eighth review
    /// of 2026-11-28, M-A): <see cref="ClaudeCodeTexts.RemovedForReview"/> above the row, or
    /// <see cref="ClaudeCodeTexts.RemovedFromPrompt"/> under the mode line; null when none stands. Read off the kept
    /// rows when a check asks, never on the frame path.
    /// </summary>
    public override string? PromptRemark
    {
        get
        {
            for (var r = _frameRows.Length - 1; r >= 0; r--)
            {
                if (_frameRows[r]?.Trim() is { Length: > 0 } row && (ClaudeCodeTexts.RemovedForReview().IsMatch(row) || ClaudeCodeTexts.RemovedFromPrompt().IsMatch(row)))
                {
                    return row;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Whether a draft, its rows as the screen has them joined by line ends, is the message's lines in order, each as
    /// typed or as the mark of a paste in its place (<see cref="ClaudeCodeTexts.PastedMark"/>): the window writes each
    /// line in one write, which Claude Code may take for a paste and draw collapsed. Both sides are read as
    /// <see cref="Squeezed"/> makes them, so that a run of blanks is one blank; a blank between two words on one row
    /// must be a blank of the message (the seventh review of 2026-11-27, L3: "a b" is not "ab"; until then every blank
    /// was taken out of both sides); a row join stands for a line end of the message, or for the blank the width broke
    /// the draft at, or for nothing, a word broken in two. The marks of one draft are numbered in order, so that one
    /// paste drawn twice does not stand for two lines. A mark never stands for a line of a text compared with its
    /// hidden characters (<paramref name="keepHidden"/>; the ninth review of 2026-11-29, L2): a mark shows none of
    /// them, and K4 holds such a text only by a row that shows it with them.
    /// </summary>
    private static bool DraftIs(string draft, IReadOnlyList<string> lines, bool keepHidden)
    {
        var wanted = string.Join('\n', lines);
        var at = 0;
        var paste = 0;
        var rows = draft.Split('\n');
        for (var r = 0; r < rows.Length; r++)
        {
            if (r > 0 && at < wanted.Length && wanted[at] is '\n' or ' ')
            {
                at++;
            }

            var row = Squeezed(rows[r], keepHidden);
            for (var i = 0; i < row.Length;)
            {
                var lineStart = at == 0 || (at <= wanted.Length && wanted[at - 1] == '\n');
                if (lineStart && !keepHidden && ClaudeCodeTexts.PastedMark().Match(row, i) is { Success: true } mark
                    && int.Parse(mark.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) is var number && number > paste)
                {
                    // The mark stands for one whole line of the message.
                    paste = number;
                    i += mark.Length;
                    var end = wanted.IndexOf('\n', at);
                    at = end < 0 ? wanted.Length : end;
                    continue;
                }

                if (at >= wanted.Length || wanted[at] != row[i])
                {
                    return false;
                }

                at++;
                i++;
            }
        }

        return at == wanted.Length;
    }

    /// <summary>
    /// A text as a draft is compared: every run of blanks one blank, none at the ends, and every hidden character taken
    /// out (Claude Code takes them out of a prompt) unless <paramref name="keepHidden"/>, for a text that holds one
    /// (the seventh review of 2026-11-27, K4). A tab and a line end are blanks, never taken out (the ninth review of
    /// 2026-11-29, M1: until then "col1", a tab, "col2" was compared as "col1col2", which no row shows, and its Enter
    /// never went).
    /// </summary>
    private static string Squeezed(string text, bool keepHidden)
    {
        var blanks = text.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
        var source = keepHidden ? blanks : AxKit.Core.DisplayText.WithoutHidden(blanks);
        var builder = new StringBuilder(source.Length);
        var blank = false;
        foreach (var c in source)
        {
            if (char.IsWhiteSpace(c))
            {
                blank = builder.Length > 0;
                continue;
            }

            if (blank)
            {
                builder.Append(' ');
                blank = false;
            }

            builder.Append(c);
        }

        return builder.ToString();
    }

    /// <summary>What a draft on Claude Code's prompt row holds, empty for a bare prompt, null when no prompt row stands at or above the cursor (<see cref="DraftAt"/>), as the last frame's end showed it (K3).</summary>
    public override string? PromptDraft => DraftAt(_frameRows, _frameCursor, 8);

    /// <summary>
    /// The rows' text and the cursor's row as of the last frame's end (<see cref="KeepFrame"/>), which every reading of
    /// the prompt row for a message in flight reads (the seventh review of 2026-11-27, K3): the window asks between two
    /// chunks, inside a frame, and until then read the live cursor, which the parser had already moved into the next
    /// frame, over rows of the one before (trust-banner-fast at 8119 ms read the message and the banner under it while
    /// the frame showed the row bare). Arrays reused frame after frame: a frame allocates nothing for them (D24).
    /// </summary>
    private string?[] _frameRows = [];

    private int _frameCursor = -1;

    /// <summary>The chunks of output taken so far (<see cref="LineStore.Fed"/>; the eleventh review of 2026-11-30, M1).</summary>
    public override long Output => Fed;

    /// <summary>The chunks of output taken when the last frame ended (<see cref="KeepFrame"/>), the cursor's brackets and the quiet alike: a frame holds output after an event only when this is larger than <see cref="Output"/> was at the event (M1).</summary>
    public override long FrameOutput => _frameOutput;

    private long _frameOutput;

    /// <summary>The frame's rows and cursor kept, right after the row text is pulled (<see cref="CompleteFrame"/>), stamped with the output taken by then.</summary>
    private void KeepFrame()
    {
        _frameOutput = Fed;
        if (_frameRows.Length != Rows)
        {
            _frameRows = new string?[Rows];
        }

        _frameCursor = _screen.CursorRow;
        for (var r = 0; r < Rows; r++)
        {
            // A row without a line is read off its cells when it kept them: the prompt row after /clear keeps its dollar
            // sign but has no line until something is printed on it (ClearConversation). Nothing is made for any other.
            _frameRows[r] = _screen.LineAt(r)?.Text ?? (r <= _frameCursor ? _screen.UnlinedText(r) : null);
        }
    }

    /// <summary>
    /// The draft on the nearest prompt row within <paramref name="depth"/> rows at or above the cursor, read from the
    /// prompt row's text after its mark down to the cursor's row, the rows joined by line ends; empty for a bare
    /// prompt; null when the nearest such row is none of Claude Code's drafts. A dollar sign's row counts only in the
    /// draft's own form, the dollar sign and the no-break space Claude Code puts after it
    /// (<see cref="LineClassifier.IsDraftRow"/>; every recording under tests/fixtures draws a draft so, a blank
    /// after the no-break space), never a row that starts with a dollar sign and a plain blank, as a reply's quoted
    /// command does. A row of the shell mode's mark (<see cref="ClaudeCodeTexts.PromptBang"/>, not yet in a
    /// recording) holds its line with the mark. The question rows that start with "&gt; " are none.
    /// </summary>
    private static string? DraftAt(string?[] rows, int cursor, int depth)
    {
        for (var row = Math.Min(cursor, rows.Length - 1); row >= 0 && row >= cursor - depth; row--)
        {
            if (rows[row] is not { Length: > 0 } text)
            {
                continue;
            }

            string first;
            if (LineClassifier.IsBarePrompt(text))
            {
                first = string.Empty;
            }
            else if (LineClassifier.IsDraftRow(text))
            {
                first = text[2..];
            }
            else if (text[0] == ClaudeCodeTexts.PromptBang && char.IsWhiteSpace(text[1]))
            {
                first = text;
            }
            else if (LineClassifier.IsPromptRow(text))
            {
                return null;
            }
            else
            {
                continue;
            }

            var draft = new StringBuilder(first);
            for (var below = row + 1; below <= cursor && below < rows.Length; below++)
            {
                draft.Append('\n').Append(rows[below]);
            }

            return draft.ToString().Trim();
        }

        return null;
    }

    /// <summary>A line of the app's own (<c>System: …</c>, FR-4.5), above Claude's live block.</summary>
    public override void AddSystemLine(string text)
    {
        _lines.Insert(AnchorIndex(), NewLine(LineKind.System, "System: " + text));
        RaiseChanged();
    }

    /// <summary>
    /// Records the question or screen Claude waits on (D33): the line <c>Question: title</c> in front of its first row,
    /// found again with q. Claude redraws an answered question as a one-line result, so the record is what stays. The
    /// same question shown again (the next key of a screen) is not recorded twice. /btw's side answer is recorded as
    /// <c>btw: question</c> instead (<see cref="LineKind.SideQuestion"/>, found with b, not q; the user's ask of
    /// 2026-11-14), named by the newest question, which stays the first of the screen's lines while its history is
    /// browsed (the 14-side-answer script), so a browse adds no second record.
    /// </summary>
    public override void MarkQuestion()
    {
        var (title, row) = PendingQuestion is { } question ? (question.Title, question.FirstRow)
            : PendingScreen is { } screen ? (screen.Title, screen.FirstRow)
            : (null, -1);
        if (title is null)
        {
            return;
        }

        var side = PendingQuestion is null && PendingScreen is { } shown ? ScreenActions.SideQuestion(shown) : null;
        var kind = side is null ? LineKind.Question : LineKind.SideQuestion;
        // Without the quote marker Claude draws in front of a set's question ("> What is your favourite colour?").
        var text = side is not null ? "btw: " + side
            : "Question: " + (title.StartsWith(ClaudeCodeTexts.QuoteMark, StringComparison.Ordinal) ? title[ClaudeCodeTexts.QuoteMark.Length..] : title);
        var first = _screen.LineAt(row);
        var index = first is null ? -1 : _lines.LastIndexOf(first);
        index = index >= 0 ? index : AnchorIndex();
        // Already recorded: the line in front of the first row, past any bookmark dropped between them.
        var previous = index - 1;
        while (previous >= 0 && _lines[previous].Kind == LineKind.Bookmark)
        {
            previous--;
        }

        if (previous >= 0 && _lines[previous] is { } before && before.Kind == kind && before.Text == text)
        {
            return;
        }

        _lines.Insert(index, NewLine(kind, text));
        RaiseChanged();
    }

    /// <summary>
    /// The exchange blocks for the conversation Claude replays at startup with --continue (FR-4.8). Each visible
    /// <c>you:</c> row that is not a slash command gets <c># Input n from previous session</c> in front of it and,
    /// before the reply row that follows, a blank line, <c># Output n from previous session Reply from Claude</c>
    /// and a blank line; the <c>you:</c> rows stay as the message. n counts from 1 in replay order; the live
    /// numbering is separate and starts at 1 for every run of the app. Only this run's output is looked at: the
    /// rows of an earlier run in the same window end at <see cref="_runBoundary"/> and were marked then. The last
    /// past output marker counts as a response already started, so the replay never announces "Claude is
    /// responding". Called once Claude is ready.
    /// </summary>
    public override void MarkReplayedExchanges()
    {
        var start = _runBoundary is null ? 0 : _lines.LastIndexOf(_runBoundary) + 1;
        var n = 0;
        var changed = false;
        var end = AnchorIndex();
        for (var i = start; i < end; i++)
        {
            var line = _lines[i];
            if (line.Hidden || line.IsMarker || !IsPastMessage(line))
            {
                continue;
            }

            n++;
            if (i > start && _lines[i - 1].Kind == LineKind.InputMarker)
            {
                continue;
            }

            _lines.Insert(i, NewLine(LineKind.InputMarker, $"# Input {n} from previous session", 1));
            i++;
            end++;
            var reply = ReplyStart(i + 1, end);
            if (reply > 0)
            {
                var output = NewLine(LineKind.OutputMarker, $"# Output {n} from previous session Reply from Claude", 1);
                _lines.InsertRange(reply, [NewLine(LineKind.UserMessage, string.Empty), output, NewLine(LineKind.UserMessage, string.Empty)]);
                _responseStartedFor = output;
                end += 3;
                i = reply + 2;
            }

            changed = true;
        }

        if (changed)
        {
            RaiseChanged();
        }
    }

    /// <summary>A replayed message row: a <c>you:</c> row followed by something other than a slash command.</summary>
    private static bool IsPastMessage(Line line)
    {
        if (line.Kind != LineKind.UserEcho)
        {
            return false;
        }

        var rest = line.Text.AsSpan(ClaudeCodeTexts.YouLabel.Length).TrimStart();
        return rest.Length > 0 && rest[0] != ClaudeCodeTexts.CommandStart;
    }

    /// <summary>The first reply row (claude:, thinking:, tool:) at or after <paramref name="from"/>, or -1 when another message comes first.</summary>
    private int ReplyStart(int from, int end)
    {
        for (var j = from; j < end; j++)
        {
            var line = _lines[j];
            if (line.Hidden || line.IsMarker)
            {
                continue;
            }

            if (line.Kind == LineKind.UserEcho)
            {
                return -1;
            }

            if (line.Kind is LineKind.ClaudeReply or LineKind.Thinking or LineKind.Tool or LineKind.ToolError)
            {
                return j;
            }
        }

        return -1;
    }

    /// <summary>Stops hiding and shows every line hidden as a replay: Claude asked something or exited before it was ready (FR-4.8).</summary>
    public override void ShowHiddenLines()
    {
        HideReplay = false;
        var changed = false;
        foreach (var line in _lines)
        {
            changed |= line.ReplayHidden;
            line.ReplayHidden = false;
        }

        if (changed)
        {
            RaiseChanged();
        }
    }

    /// <summary>True when Claude's last lines say it found no conversation to continue (FR-9.1).</summary>
    public override bool SaidNoConversationToContinue()
    {
        for (var i = _lines.Count - 1; i >= 0 && i >= _lines.Count - 20; i--)
        {
            if (_lines[i].Text.StartsWith(ClaudeCodeTexts.NoConversationToContinue, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Freezes every line that is still on screen and starts a fresh screen for the next run of Claude in the same
    /// window (Restart Claude, a folder change): the lines stay, and the replay marking of the next run starts after
    /// the last of them (FR-4.8). The mode and the session name were the old run's and are forgotten, so the status
    /// says "starting" until the new Claude prints its mode line, which is also what tells the window it is ready.
    /// </summary>
    public override void ResetScreen()
    {
        _screen.PullRowText();
        // A message queued for the Claude that is being stopped never reaches it: its block goes in here, at the end
        // of the old run, so that what was sent is on record with no reply after it, and nothing waits for an echo
        // from the next run (FR-4.7).
        PlaceHeldBlocks();

        _pending.Clear();
        QueuedMessages = 0;
        _screen.DetachRows();
        _runBoundary = _lines.Count > 0 ? _lines[^1] : null;
        StartRun();
    }

    /// <summary>
    /// Empties the conversation for a new session (FR-8.6): every line goes, the messages held for an echo with
    /// them, and the exchange blocks and bookmarks count from 1 again, as at the first start of the app. The next
    /// run's replay is then marked from its first row, since nothing of an earlier run is left in the window.
    /// </summary>
    public override void Clear()
    {
        _lines.Clear();
        _pending.Clear();
        _runBoundary = null;
        _responseStartedFor = null;
        ExchangeCount = 0;
        ResetBookmarks();
        QueuedMessages = 0;
        StartRun();
    }

    /// <summary>
    /// Empties the conversation when Claude has emptied its own (<c>/clear</c>, FR-8.8), with Claude running on:
    /// every line goes, the messages held for an echo with them, the exchange blocks and bookmarks count from 1
    /// again, and the session name is forgotten with the conversation it named. In screen reader mode Claude prints
    /// nothing about it, so the window says so itself: a System line, the first line of the emptied conversation,
    /// and the spoken "Conversation cleared". Claude goes on drawing where its cursor stands and never rewrites the
    /// rows above it; the lines the screen would make for those rows when the next frame lands below them would
    /// read as blank lines, so they are made here, after the System line, and hidden until a frame writes on one
    /// (<see cref="Line.ClearedHidden"/>).
    /// </summary>
    private void ClearConversation()
    {
        // The cursor's row, Claude Code's prompt row, keeps its dollar sign: Claude Code draws the next draft after it
        // and never draws it again (the seventh review of 2026-11-27; the clear recording's last message).
        _screen.DetachRows(keepCells: _screen.CursorRow);
        _lines.Clear();
        _pending.Clear();
        _runBoundary = null;
        _responseStartedFor = null;
        _anchor = null;
        _banner = null;
        ExchangeCount = 0;
        ResetBookmarks();
        QueuedMessages = 0;
        SessionName = null;
        Epoch++;
        AddSystemLine("Conversation cleared by /clear; the previous one stays on disk, and /resume brings it back");
        for (var r = 0; r < _screen.CursorRow; r++)
        {
            _screen.EnsureLine(r).ClearedHidden = true;
        }

        Announcement?.Invoke("Conversation cleared");
    }

    private void StartRun()
    {
        AttachScreen();
        // The new run's screen has drawn no frame yet: no prompt row is read until it has (K3).
        _frameCursor = -1;
        _banner = null;
        Epoch++;
        Working = false;
        Work = ScreenWork.Unknown;
        Spinner = null;
        PromptPending = false;
        PendingQuestion = null;
        TextPrompt = null;
        PendingScreen = null;
        FeedbackDrafts = 0;
        DraftTitle = null;
        TranscriptViewOpen = false;
        Mode = null;
        Background = null;
        BackgroundAgents = [];
        BackgroundAgentsAwaited = 0;
        _agentRowsShown.Clear();
        BackgroundWorkflows = [];
        BackgroundWorkflowsAwaited = 0;
        BackgroundUnknown = 0;
        _workflowRowsShown.Clear();
        SessionName = null;
        RaiseChanged();
    }

    // ---- The screen's line store (LineStore): what the lines it creates, commits or rewrites mean here ----

    protected override Line CreateLine(Line? before)
    {
        var line = base.CreateLine(before);
        line.ReplayHidden = HideReplay;
        line.RepaintHidden = _repainting;
        _rewritten.Add(line);
        return line;
    }

    protected override void Commit(Line line)
    {
        if (line.Kind == LineKind.Progress && line.StickyChromeText == line.Text)
        {
            // A live progress row that scrolled away as it was: a moment of the live block, no longer live, so it
            // goes out of the conversation with the option on too (FR-7.10).
            line.ChromeHidden = true;
        }
        else if (!line.IsMarker && line.Kind is LineKind.Plain or LineKind.Progress)
        {
            // Written and scrolled away inside one frame: the frame-end pass never saw it. A progress row's line that
            // was written over since is whatever it holds now.
            line.Kind = LineClassifier.Classify(line.Text, false);
        }

        if (line.ChromeHidden && line.StickyChromeText != line.Text)
        {
            // Chrome at the last frame end, written over since (the first rows of a long reply land where the spinner
            // and the mode line stood) and scrolled away before this frame end: content, which no later pass revisits.
            line.ChromeHidden = false;
        }

        base.Commit(line);
    }

    protected override void TextChanged(Line line, string text)
    {
        // The row now shows something else: whatever the echo handling decided about it no longer applies, and a
        // row that held hidden replay text now holds live text once the replay is over.
        base.TextChanged(line, text);
        _rewritten.Add(line);
        line.EchoHidden = false;
        line.EchoHandled = false;
        line.ReplayHidden &= HideReplay;
        line.RepaintHidden &= _repainting;
        line.ClearedHidden = false;
    }

    // ---- internals ----

    /// <summary>The base's fresh screen with Claude's handlers on it: the repaint on a home, the session name from the title, the turn marks.</summary>
    private void AttachScreen()
    {
        var screen = NewScreen();
        screen.Homed += OnHomed;
        screen.TitleChanged += OnTitle;
        screen.Mark += OnMark;
        _repainting = false;
        _anchor = null;
    }

    /// <summary>
    /// A shell integration mark in Claude Code's stream: A when Claude takes a prompt up, C and D together when the
    /// turn ends (docs/axClaude/events-and-grounding.md section 4.1). B and what follows a letter mean nothing here.
    /// </summary>
    private void OnMark(char letter, string? rest)
    {
        if (letter is 'A' or 'C' or 'D')
        {
            Marked?.Invoke(letter);
        }
    }

    /// <summary>
    /// The cursor went to the top left corner with the screen not cleared since the last frame and text showing
    /// somewhere on it. Frames start at the first row of Claude's live block, below the conversation on screen, and
    /// Claude clears the screen before it starts afresh; so this is Claude repainting everything from the top. In a
    /// long session it printed the whole conversation again that way, as a burst of frames, reworded in places, and
    /// it was read out a second time. The lines on screen are let go with the text they had at the last frame end,
    /// and what the repaint prints gets lines of its own, hidden as copies until a later frame writes something else
    /// on their rows. Until 2.7.1 the test was a visible line on the top row alone, and a repaint that found a blank
    /// line there went through as new lines (a raw recording of 2026-10-17); the first draw of a session, the case
    /// the test is for, lands on a screen with no text at all.
    /// </summary>
    private void OnHomed()
    {
        if (_repainting || _screen.ClearedSinceFrameEnd || !ScreenShowsText())
        {
            return;
        }

        _screen.DetachRows();
        _repainting = true;
    }

    private bool ScreenShowsText()
    {
        for (var r = 0; r < Rows; r++)
        {
            if (_screen.LineAt(r) is { Hidden: false, Text.Length: > 0 })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Hides interface rows: everything below the cursor row, the prompt row itself, and the contiguous block of
    /// mode, spinner and tip rows directly above it; then the slash-command completion list and the draft row
    /// (<see cref="HideCompletionRows"/>). On the way it reads the spinner, the mode line, the background count, the
    /// live progress rows of background work (left shown with <see cref="ShowProgressRows"/>) and whether Claude
    /// works, counts the queued messages, follows Claude's detailed view and raises Claude's own announcements.
    /// Returns the topmost line of the chrome block, which is where the next marker is inserted.
    /// </summary>
    private Line? ApplyChrome(out string? spinner, out string? mode, out string? background, out int drafts, out bool working)
    {
        var cy = _screen.CursorRow;
        // The row read as the cursor row: the cursor's, or the prompt row above the resume rows of the last frame.
        var promptRow = ResumeRowsAbove(cy) ? cy - 3 : cy;
        Line? anchor = null;
        spinner = null;
        mode = null;
        background = null;
        drafts = 0;
        working = false;
        var blockOpen = true;
        var inQueued = false;
        var inCard = false;
        var queued = 0;
        var underAnnouncement = false;
        var transcriptView = false;
        List<string>? announcements = null;
        _agentRows.Clear();
        _agentsAwaited = 0;
        _workflowRows.Clear();
        _workflowsAwaited = 0;
        _unknownRows = 0;
        _unknownAwaited = 0;
        _progressLines.Clear();
        _stood.Clear();
        for (var r = Rows - 1; r >= 0; r--)
        {
            var line = _screen.LineAt(r);
            if (line is null)
            {
                continue;
            }

            bool chrome;
            if (r > cy)
            {
                chrome = true;
            }
            else if (r > promptRow)
            {
                // The blank cursor row under the resume rows is chrome; the two resume rows are the conversation's
                // and leave the block open above them (ClaudeCodeTexts.ResumeLabel).
                chrome = r == cy;
            }
            else if (!blockOpen)
            {
                // A row hidden as chrome earlier stays hidden until it is rewritten (for example the
                // slash-command list that remains on screen after /exit).
                chrome = line.StickyChromeText is { } sticky && sticky == line.Text;
            }
            else if (r == promptRow)
            {
                // Claude parks the cursor on an announcement row ("[accept edits on]") for a moment, under the prompt.
                underAnnouncement = LineClassifier.AnnouncementText(line.Text) is not null;
                transcriptView = LineClassifier.IsTranscriptViewRow(line.Text);
                // On a full screen Claude can leave the cursor on the mode line at the bottom row while it works, with
                // the spinner above it: those are chrome as they are above the cursor, or they were spoken as the reply.
                // The same for a live progress row, which a workflow draws as the lowest row (FR-7.10; the cursor on it
                // is not seen yet, and costs nothing to allow).
                chrome = LineClassifier.IsPromptRow(line.Text) || underAnnouncement || transcriptView
                    || LineClassifier.ModeText(line.Text) is not null || LineClassifier.IsProgressRow(line.Text);
            }
            else if (inQueued)
            {
                // A message sent while Claude was busy is drawn inside the block until Claude takes it up;
                // its rows move as the block changes, so they are not the echo the markers wait for.
                chrome = true;
                inQueued = !line.Text.StartsWith(ClaudeCodeTexts.YouLabel, StringComparison.Ordinal);
            }
            else if (inCard)
            {
                // The feedback card above its hint row, up to its title row (D33): Claude draws it again after every
                // turn while the draft waits, and the control area is where it is offered. Its plain rows only; a
                // blank or labelled row ends it.
                chrome = line.Text.Length > 0 && LineClassifier.Classify(line.Text, inPromptBlock: false) == LineKind.Plain;
                inCard = chrome;
                if (chrome && LineClassifier.FeedbackCardTitle(line.Text) is { } title)
                {
                    DraftTitle = title;
                    inCard = false;
                }
            }
            else
            {
                // The waiting row read before is known by its text: its pattern's match allocates (D24).
                chrome = line.Text.Length == 0 || line.Text == _waitText || LineClassifier.IsChrome(line.Text)
                    || (underAnnouncement && LineClassifier.IsBarePrompt(line.Text))
                    || (StartName is { Length: > 0 } startName && line.Text.Length > 1 && line.Text[0] == ' ' && line.Text.Trim() == startName);
                underAnnouncement = false;
                inQueued = chrome && LineClassifier.IsQueuedHint(line.Text);
                if (inQueued)
                {
                    queued++;
                }

                // With the control area off (DetectScreens) the card stays in the conversation, less its hint row,
                // whose keys do nothing in screen reader mode.
                inCard = chrome && DetectScreens && LineClassifier.IsFeedbackCardHint(line.Text);
            }

            if (r <= cy)
            {
                if (chrome)
                {
                    if (blockOpen)
                    {
                        if (line.StickyChromeText != line.Text && LineClassifier.AnnouncementText(line.Text) is { } announcement)
                        {
                            (announcements ??= []).Add(announcement);
                        }

                        line.StickyChromeText = line.Text;
                    }

                    anchor = line;
                    spinner ??= LineClassifier.SpinnerText(line.Text);
                    // The lowest mode line is the one Claude Code draws now, and it alone is read. An earlier one can
                    // stand on the screen above it, kept hidden by its remembered text (Claude Code 2.1.330 leaves the
                    // first one where it was; the fixture background-shells-330): read after the current one, it took
                    // the shells the current one counts away again, and neither the status bar nor the closing
                    // question knew of work in the background (the maintainer's report of 2026-11-18).
                    if (mode is null && LineClassifier.ModeText(line.Text) is { } m)
                    {
                        mode = m;
                        background = LineClassifier.BackgroundText(line.Text);
                        drafts = LineClassifier.FeedbackDrafts(line.Text);
                        working |= line.Text.Contains(ClaudeCodeTexts.InterruptHint, StringComparison.Ordinal);
                    }
                }
                else if (r <= promptRow)
                {
                    blockOpen = false;
                }
            }
            else
            {
                // Remembered for Commit: the row counts as content once something else is written on it.
                line.StickyChromeText = line.Text;
            }

            // The live progress rows of work in the background, in the live block or under the cursor (FR-7.10): read
            // into the agents, the workflows and the counts, and given their own kind; shown only with the option.
            var progress = chrome && line.Text.Length > 0 && (r > cy || blockOpen) && ReadProgressRow(line.Text);
            if (progress)
            {
                _progressLines.Add(line);
            }

            // Asked before the row's hiding is set anew: what it was at the last frame's end.
            if (r <= cy && !line.Hidden && !_rewritten.Contains(line))
            {
                _stood.Add(line);
            }

            line.ChromeHidden = chrome && !(progress && ShowProgressRows);
        }

        working |= spinner is not null;
        QueuedMessages = queued;
        if (transcriptView && !TranscriptViewOpen)
        {
            (announcements ??= []).Add(TranscriptViewOpened);
        }
        else if (!transcriptView && TranscriptViewOpen)
        {
            (announcements ??= []).Add(TranscriptViewClosed);
        }

        TranscriptViewOpen = transcriptView;
        HideCompletionRows(cy);
        _rewritten.Clear();

        if (announcements is not null)
        {
            foreach (var announcement in announcements)
            {
                Announcement?.Invoke(announcement);
            }
        }

        return anchor;
    }

    /// <summary>
    /// Whether the cursor stands on a blank row under the two rows Claude Code prints as it ends ("Resume this
    /// session with:" over the command), with a row above them for the prompt: the last frame of /exit.
    /// </summary>
    private bool ResumeRowsAbove(int cy) =>
        cy >= 3
        && _screen.LineAt(cy) is { Text.Length: 0 }
        && _screen.LineAt(cy - 1) is { } command && ClaudeCodeTexts.ResumeCommand().IsMatch(command.Text)
        && _screen.LineAt(cy - 2) is { } label && label.Text == ClaudeCodeTexts.ResumeLabel;

    /// <summary>
    /// Reads one interface row of the live block as a progress row of work in the background, if it is one: a
    /// workflow's row (first, since its time alone would read as an agent's), an agent's row in either form, another
    /// row with the mark (one thing of a kind not known), or the waiting row (its number, by the kind it names; the
    /// lowest of each kind counts). False for every other row. No allocation: the rows are kept as they are.
    /// </summary>
    private bool ReadProgressRow(string text)
    {
        if (text.Contains(ClaudeCodeTexts.AgentMark))
        {
            if (ClaudeCodeTexts.WorkflowRow().IsMatch(text))
            {
                _workflowRows.Add(text);
            }
            else if (ClaudeCodeTexts.IdleAgentRow().IsMatch(text) || ClaudeCodeTexts.AgentRow().IsMatch(text))
            {
                _agentRows.Add(text);
            }
            else if (ClaudeCodeTexts.ProgressRow().IsMatch(text))
            {
                _unknownRows++;
            }
            else
            {
                return false;
            }

            return true;
        }

        // The waiting row stands under every frame of a finished turn while work runs: its reading is kept, since a
        // match allocates and a frame that changes nothing must not (D24).
        BackgroundKind kind;
        int count;
        if (text == _waitText)
        {
            (kind, count) = (_waitKind, _waitCount);
        }
        else
        {
            kind = LineClassifier.BackgroundWaitOf(text, out count);
            if (kind != BackgroundKind.None)
            {
                (_waitText, _waitKind, _waitCount) = (text, kind, count);
            }
        }

        switch (kind)
        {
            case BackgroundKind.Agent:
                _agentsAwaited = _agentsAwaited == 0 ? count : _agentsAwaited;
                return true;
            case BackgroundKind.Workflow:
                _workflowsAwaited = _workflowsAwaited == 0 ? count : _workflowsAwaited;
                return true;
            case BackgroundKind.Other:
                _unknownAwaited = _unknownAwaited == 0 ? count : _unknownAwaited;
                return true;
            default:
                return false;
        }
    }

    /// <summary>Whether the rows of this frame differ from those last read; when they do, they become the rows read.</summary>
    private static bool RowsChanged(List<string> rows, List<string> shown)
    {
        var same = rows.Count == shown.Count;
        for (var i = 0; same && i < rows.Count; i++)
        {
            same = rows[i] == shown[i];
        }

        if (same)
        {
            return false;
        }

        shown.Clear();
        shown.AddRange(rows);
        return true;
    }

    /// <summary>
    /// Makes <see cref="BackgroundWorkflows"/> from the workflows' rows <see cref="ApplyChrome"/> found, only when the
    /// rows are not the ones it was made from, as <see cref="ReadAgents"/> does.
    /// </summary>
    private void ReadWorkflows()
    {
        if (!RowsChanged(_workflowRows, _workflowRowsShown))
        {
            return;
        }

        var workflows = new List<BackgroundWorkflow>(_workflowRows.Count);
        for (var i = _workflowRows.Count - 1; i >= 0; i--)
        {
            if (LineClassifier.WorkflowOf(_workflowRows[i]) is { } workflow)
            {
                workflows.Add(workflow);
            }
        }

        BackgroundWorkflows = workflows;
    }

    /// <summary>
    /// Makes <see cref="BackgroundAgents"/> from the agent rows <see cref="ApplyChrome"/> found, only when the rows
    /// are not the ones it was made from: the panel is redrawn often, and a frame that changes nothing must not allocate.
    /// </summary>
    private void ReadAgents()
    {
        if (!RowsChanged(_agentRows, _agentRowsShown))
        {
            return;
        }

        var agents = new List<BackgroundAgent>(_agentRows.Count);
        for (var i = _agentRows.Count - 1; i >= 0; i--)
        {
            if (LineClassifier.AgentOf(_agentRows[i]) is { } agent)
            {
                agents.Add(agent);
            }
        }

        BackgroundAgents = agents;
    }

    /// <summary>The slash-command completion list and the draft row, hidden wherever they stand above the cursor row (FR-3.5 d).</summary>
    private void HideCompletionRows(int cy)
    {
        // The slash-command completion list sits directly above the echoed draft row (`$ /ex`), and both can be left
        // above the cursor: a frame can end with the cursor inside the list before the draft row is printed, and after
        // /exit Claude prints its last lines under them. The draft row is hidden wherever it is, and list rows only as
        // the run directly above a draft row or ending at the cursor row: an aligned listing in a reply looks like a
        // list too (FR-3.5). Continuation rows only count directly under a list row; the Notepad hint goes wherever it is.
        // A row that stood in the conversation at the last frame's end and was not written since (_stood) is never the
        // list's, whatever it looks like: the list is drawn now, on rows that were interface rows or empty. Until
        // 2026-11-27 the last rows of a reply shaped like list rows ("/api/users      GET  lists users") were one
        // run with the list of the next slash command drawn under them, since blank rows continue a run, and were
        // hidden with it, for good.
        var runStart = -1;
        for (var r = 0; r <= cy; r++)
        {
            var line = _screen.LineAt(r);
            // Blank rows continue a run, never start one: since 2.1.326 Claude Code draws the draft row near the bottom
            // and leaves the rows between the list and it empty (the slash-suggestions fixtures, 2026-11-24).
            if (line is not null && !_stood.Contains(line) && (LineClassifier.IsCompletionRow(line.Text) || (runStart >= 0 && (line.Text.Length == 0 || LineClassifier.IsCompletionContinuation(line.Text)))))
            {
                if (runStart < 0)
                {
                    runStart = r;
                }

                continue;
            }

            if (line is not null && LineClassifier.IsDraftRow(line.Text))
            {
                HideRows(runStart < 0 ? r : runStart, r);
            }
            else if (line is not null && LineClassifier.IsNotepadHint(line.Text))
            {
                HideRows(r, r);
            }

            runStart = -1;
        }

        if (runStart >= 0)
        {
            HideRows(runStart, cy);
        }

        void HideRows(int from, int to)
        {
            for (var r = from; r <= to; r++)
            {
                if (_screen.LineAt(r) is { } line)
                {
                    line.ChromeHidden = true;
                    line.StickyChromeText = line.Text;
                }
            }
        }
    }

    /// <summary>
    /// Classifies the rows on screen. The reply block state (from a <c>claude:</c> row up to the next row of another
    /// kind) and the previous visible row's text run through the whole transcript, committed rows included, because
    /// a heading is only a heading inside a reply and after a blank row (§7.6). The rows under the label of an
    /// answered question's record (<see cref="LineKind.AnswerRecord"/>) are the record's while they continue it
    /// (<see cref="LineClassifier.ContinuesAnswerRecord"/>); the record is Claude Code's, so it neither is the reply
    /// nor ends it.
    /// </summary>
    private void Classify()
    {
        var inReply = false;
        string? previousText = null;
        Line? record = null;
        for (var i = 0; i < _lines.Count; i++)
        {
            var line = _lines[i];
            if (line.IsMarker)
            {
                continue;
            }

            if (!line.Committed)
            {
                var inPromptBlock = false;
                for (int j = i - 1, seen = 0; j >= 0 && seen < 12; j--)
                {
                    var previous = _lines[j];
                    if (previous.Hidden || previous.IsMarker)
                    {
                        continue;
                    }

                    seen++;
                    if (previous.Kind == LineKind.Prompt)
                    {
                        inPromptBlock = true;
                        break;
                    }
                }

                line.Kind = LineClassifier.Classify(line.Text, inPromptBlock);
                if (_progressLines.Count > 0 && _progressLines.Contains(line))
                {
                    // A live progress row of the live block (FR-7.10), by its place and its text, never by text alone.
                    line.Kind = LineKind.Progress;
                }
                else if (line.Kind == LineKind.Plain && record is not null && LineClassifier.ContinuesAnswerRecord(line.Text, record.Text, Columns))
                {
                    line.Kind = LineKind.AnswerRecord;
                }

                string? next = null;
                for (var j = i + 1; j < _lines.Count; j++)
                {
                    var candidate = _lines[j];
                    if (candidate.ChromeHidden || candidate.IsMarker)
                    {
                        continue;
                    }

                    next = candidate.Text;
                    break;
                }

                line.HeadingLevel = LineClassifier.HeadingLevel(line.Text, line.Kind, previousText, next, inReply);
            }

            if (line.Hidden)
            {
                continue;
            }

            record = line.Kind == LineKind.AnswerRecord ? line : null;
            if (line.Kind == LineKind.ClaudeReply)
            {
                inReply = true;
            }
            else if (line.Kind is not (LineKind.Plain or LineKind.AnswerRecord))
            {
                inReply = false;
            }

            previousText = line.Text;
        }
    }

    /// <summary>
    /// Claude hard-wraps long reply rows at the console width (§4.4 item 4). A plain row inside a <c>claude:</c> or
    /// <c>you:</c> block that follows a row within 20 characters of the width, and that starts with a space or a
    /// lowercase letter, is the rest of that row: the view shows the two as one line (FR-3.2a). Rows of a tool block
    /// never join, and a joined row is never a heading. Committed lines keep the flag they were given.
    /// </summary>
    private void JoinWrappedRows()
    {
        Line? previous = null;
        var inReply = false;
        foreach (var line in _lines)
        {
            if (line.Kind == LineKind.Bookmark)
            {
                // A bookmark stands in front of a row without ending the block or breaking the row off (FR-3.9).
                continue;
            }

            if (line.IsMarker)
            {
                previous = null;
                inReply = false;
                continue;
            }

            if (line.Hidden)
            {
                continue;
            }

            if (line.Kind == LineKind.AnswerRecord)
            {
                // Claude Code's record of an answered question: no row of the reply joins to it, and the reply goes on after it.
                if (!line.Committed)
                {
                    line.JoinedToPrevious = false;
                }

                previous = null;
                continue;
            }

            if (line.Kind != LineKind.Plain)
            {
                inReply = line.Kind is LineKind.ClaudeReply or LineKind.UserEcho;
                if (!line.Committed)
                {
                    line.JoinedToPrevious = false;
                }
            }
            else if (!line.Committed)
            {
                var text = line.Text;
                line.JoinedToPrevious = JoinWrappedLines && inReply && previous is not null
                    && previous.Text.Length > 0 && previous.Text.Length >= Columns - 20
                    && text.Length > 0 && (text[0] == ' ' || char.IsLower(text[0]));
                if (line.JoinedToPrevious)
                {
                    line.HeadingLevel = 0;
                }
            }

            previous = line;
        }
    }

    /// <summary>Puts the block into the transcript, once: a block the trim has dropped is not printed again.</summary>
    private void InsertBlock(PendingSend send, int at)
    {
        _lines.InsertRange(at, send.Block);
        send.Placed = true;
    }

    /// <summary>
    /// A send whose block is still held back (sent while Claude worked) but whose echo never came: once Claude is
    /// idle and shows nothing queued, the block goes in at the end of the conversation, where it would have gone at once.
    /// A frame with no mode line (<see cref="ScreenWork.Unknown"/>) says nothing either way and waits: Claude Code
    /// 2.1.326 draws a reply longer than the screen as a frame that ends on the reply's rows, after the turn's end mark
    /// and with the queued row drawn over, and the echo of the queued message comes a frame later (the queued
    /// fixture); placed at that frame, the block stood in the middle of the reply.
    /// </summary>
    private void PlaceBlocksWithoutEcho()
    {
        if (Busy || QueuedMessages > 0 || Work == ScreenWork.Unknown)
        {
            return;
        }

        PlaceHeldBlocks();
    }

    /// <summary>Inserts the exchange block of every held message that has none yet, at the anchor (FR-4.7).</summary>
    private void PlaceHeldBlocks()
    {
        foreach (var send in _pending)
        {
            if (!send.Placed)
            {
                InsertBlock(send, AnchorIndex());
            }
        }
    }

    /// <summary>
    /// Hides Claude's <c>you:</c> echo of a sent message: the app has printed the message itself (FR-4.1, D22), so
    /// the echo would show it twice. The echo block is found by text (<see cref="EchoBlock"/>), so wrapped rows and
    /// blank lines inside the message belong to it. A send whose block is still held back (sent while Claude
    /// worked) gets its block printed in front of the echo, which is where Claude took the message up (FR-4.7). An
    /// echo that repeats no sent text (a collapsed "[Pasted text]" placeholder) stays visible, so the user sees what
    /// Claude received. The queued copy inside the working block (chrome) is not the echo: it is skipped until the
    /// hint under it disappears and the row becomes content.
    /// </summary>
    private void HandleEchoes()
    {
        // The work for an echo is a separate method, called only for the rare echo row: a lambda capturing a local
        // of this loop's body would allocate a closure on every iteration over the whole transcript (D24).
        for (var i = 0; i < _lines.Count; i++)
        {
            var line = _lines[i];
            if (!line.Committed && !line.ChromeHidden && line.Kind == LineKind.UserEcho && !line.EchoHandled)
            {
                i = HandleEcho(i, line);
            }
        }
    }

    /// <summary>Handles the new echo at <paramref name="index"/>; returns the index of the last row it covers.</summary>
    private int HandleEcho(int index, Line line)
    {
        line.EchoHandled = true;
        // Echoes normally arrive in send order, but a message sent while Claude was busy is echoed later than one
        // sent after it was answered, so the echo belongs to the first send whose text it repeats. An echo that
        // repeats nothing is left alone: a you: row quoted in a tool result, replayed at startup or printed for a
        // slash command is not the message, and a held block whose echo never comes goes in once Claude is idle.
        for (var i = 0; i < _pending.Count; i++)
        {
            var send = _pending[i];
            if (EchoBlock(index, send.Text) is not { } block)
            {
                continue;
            }

            _pending.RemoveAt(i);
            if (!send.Placed)
            {
                InsertBlock(send, _lines.LastIndexOf(line));
            }

            foreach (var row in block)
            {
                row.EchoHidden = true;
            }

            return _lines.LastIndexOf(block[^1]);
        }

        // The echo of /clear, the first row above the live block, where Claude prints the command it takes up (a
        // you: /clear quoted in a tool result or replayed at startup stands elsewhere): Claude has emptied its
        // conversation, so the window empties its own (FR-8.8; recorded with 2.1.319, the clear fixture).
        if (line.Text == ClaudeCodeTexts.ClearEcho && _lines.LastIndexOf(line) == AnchorIndex() - 1)
        {
            ClearConversation();
            return _lines.Count;
        }

        return index;
    }

    /// <summary>
    /// The rows of Claude's echo of <paramref name="sentText"/> starting at the <c>you:</c> row <paramref name="start"/>,
    /// or null when the rows do not repeat the text. Rows are taken while the text so far, with all whitespace
    /// removed, is still a prefix of the sent text with its whitespace removed; blank rows inside the message and
    /// rows wrapped at the console width therefore belong to the block, and rows after the message do not.
    /// </summary>
    private List<Line>? EchoBlock(int start, string sentText)
    {
        var target = Squeeze(sentText);
        var block = new List<Line> { _lines[start] };
        var text = Squeeze(_lines[start].Text[ClaudeCodeTexts.YouLabel.Length..]);
        if (!target.StartsWith(text, StringComparison.Ordinal))
        {
            return null;
        }

        for (var j = start + 1; text.Length < target.Length && j < _lines.Count; j++)
        {
            var candidate = _lines[j];
            if (candidate.Committed || candidate.IsMarker || candidate.ChromeHidden)
            {
                break;
            }

            var longer = text + Squeeze(candidate.Text);
            if (!target.StartsWith(longer, StringComparison.Ordinal))
            {
                break;
            }

            text = longer;
            block.Add(candidate);
        }

        return text.Length == target.Length ? block : null;
    }

    private void CheckResponseStarted()
    {
        var index = -1;
        for (var i = _lines.Count - 1; i >= 0; i--)
        {
            if (_lines[i].Kind == LineKind.OutputMarker)
            {
                index = i;
                break;
            }
        }

        if (index < 0 || ReferenceEquals(_lines[index], _responseStartedFor))
        {
            return;
        }

        for (var j = index + 1; j < _lines.Count; j++)
        {
            var line = _lines[j];
            if (line.Hidden || line.IsMarker)
            {
                continue;
            }

            if (line.Kind is LineKind.ClaudeReply or LineKind.Thinking or LineKind.Tool or LineKind.ToolError or LineKind.Error)
            {
                _responseStartedFor = _lines[index];
                ResponseStarted?.Invoke();
                return;
            }
        }
    }

    /// <summary>
    /// The row of the prompt Claude waits on: the cursor row when it holds prompt text (<c>Enter selection</c>,
    /// <c>Enter y/n</c>, <c>Select with numbers</c>, <c>Enter text for</c>), else the row above a blank cursor row
    /// when that one does; -1 when Claude waits on nothing. Only the cursor row counts: a tool result or a replay can
    /// quote such text anywhere else (§4.4).
    /// </summary>
    private int PromptRowAtCursor()
    {
        var cy = _screen.CursorRow;
        var line = _screen.LineAt(cy);
        if (line is not null && LineClassifier.IsPromptText(line.Text))
        {
            return cy;
        }

        return (line is null || line.Text.Length == 0) && cy > 0 && _screen.LineAt(cy - 1) is { } above && LineClassifier.IsPromptText(above.Text) ? cy - 1 : -1;
    }

    /// <summary>
    /// The screen waiting on the cursor row. Runs at every frame end, so the rows are only gathered when the cursor
    /// row can be a hint or tab row: Claude's prompt row never is.
    /// </summary>
    private ClaudeScreen? ReadPendingScreen()
    {
        // Cheap tests first: this runs at every frame end. The hint row names Esc, a tab row has wide gaps, /mobile
        // leaves its hint row just above the cursor, a sent feedback report waits on "Any key to continue", and a
        // field of a draft being edited has its hint row a few rows under the cursor (D33), and the permissions screen's
        // search row is the cursor row while it is searched.
        var cy = _screen.CursorRow;
        var text = _screen.LineAt(cy)?.Text;
        if (text is null || !(text.Contains(ClaudeCodeTexts.KeyEsc, StringComparison.Ordinal) || text.Contains(ClaudeCodeTexts.WideGap, StringComparison.Ordinal)
            || text == ClaudeCodeTexts.AnyKeyToContinue
            || ScreenReader.EndsWithPressEnter(text)
            || ScreenReader.IsSearchRow(text)
            || (cy > 0 && _screen.LineAt(cy - 1)?.Text.Contains(ClaudeCodeTexts.KeyEsc, StringComparison.Ordinal) == true)
            || EditHintUnder(cy)))
        {
            return null;
        }

        return ScreenReader.Read(ScreenRows(), _screen.CursorRow);
    }

    /// <summary>
    /// The cheap test before <see cref="SurveyReader.Read"/>, run at every idle frame end without allocating: the cursor
    /// on a bare prompt row and a survey's answers row a few rows above it.
    /// </summary>
    private bool SurveyAboveCursor()
    {
        var cy = _screen.CursorRow;
        if (_screen.LineAt(cy) is not { } prompt || !LineClassifier.IsBarePrompt(prompt.Text))
        {
            return false;
        }

        for (var r = cy - 1; r >= 1 && cy - r <= 6; r--)
        {
            // Not trimmed: that allocated for the branch row ("  ● main") at every idle frame (D24); the answers row
            // starts at the first column.
            if (_screen.LineAt(r) is { } line && SurveyReader.IsAnswersRow(line.Text))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The hint row of a field being edited ("… · Esc to cancel edit") within a few rows under <paramref name="row"/>.</summary>
    private bool EditHintUnder(int row)
    {
        for (var r = row + 1; r < Rows && r - row <= ScreenReader.EditRows; r++)
        {
            if (_screen.LineAt(r)?.Text.Contains(ClaudeCodeTexts.CancelEditHint, StringComparison.Ordinal) == true)
            {
                return true;
            }
        }

        return false;
    }

    private string[] ScreenRows()
    {
        var rows = new string[Rows];
        for (var r = 0; r < Rows; r++)
        {
            rows[r] = _screen.LineAt(r)?.Text ?? string.Empty;
        }

        return rows;
    }

    private int AnchorIndex()
    {
        if (_anchor is { } anchor)
        {
            var index = _lines.LastIndexOf(anchor);
            if (index >= 0)
            {
                return index;
            }
        }

        return _lines.Count;
    }

    private void OnTitle(string title)
    {
        var text = title.Trim();
        if (text.Length == 0)
        {
            return;
        }

        // Session names arrive as "<state glyph> <name>"; other titles (the executable name at startup,
        // "Claude Code" before a name exists) are not names.
        if (!ClaudeCodeTexts.TitleGlyphs.Contains(text[0]))
        {
            return;
        }

        text = text[1..].Trim();
        if (text.Length > 0 && text != ClaudeCodeTexts.TitleWithoutName)
        {
            SessionName = text;
        }
    }

    /// <summary>The text with every whitespace character removed: how an echo is compared with the sent text, so that wrapped rows and blank lines do not matter.</summary>
    private static string Squeeze(string text) => WhitespaceRegex().Replace(text, string.Empty);

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
