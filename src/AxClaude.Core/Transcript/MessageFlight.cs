using AxKit.Core.Pty;

namespace AxClaude.Core.Transcript;

/// <summary>
/// One message in flight to Claude Code's screen (docs/axClaude/SPEC.md D33, "One message in flight"): the checks its
/// writes in the window's queue ask right before each goes, with what they remember between them, every way its flight
/// ends after its Enter, and every word the window says or writes about it. Pure, so that the very checks the window
/// wires (src/AxClaude/MainForm.Input.cs, <c>MessageChecks</c>) are run by the tests over the recordings, a frame at a
/// time and with the recorded clock (the seventh review of 2026-11-27, L9). The rules are <see cref="QueuedWrite"/>'s:
/// the text typed only onto a bare row (<see cref="First"/>), the rest while it still goes where it was meant to
/// (<see cref="Rest"/>), the Enter once the row shows it (<see cref="Enter"/>), the Enter once more after
/// <see cref="AgainMs"/> (<see cref="Again"/>), and the wait until Claude Code has taken it or the limit has come
/// (<see cref="Taken"/>). Once its Enter went the message is Claude Code's: no check says over any more (the eighth
/// review of 2026-11-28, M-A). Every way its flight ends after the Enter is one <see cref="FlightEnd"/>, at the limit
/// (<see cref="Taken"/>), cut short by the interrupt, a stop, Claude Code's own end or a failed check
/// (<see cref="CutShort"/>; the ninth review of 2026-11-29, H1), or, for an end that waits on a later frame, decided by
/// the frame that settles it (<see cref="Decide"/>; the tenth review of 2026-11-29). A check that says over, before the
/// Enter, leaves its reason in <see cref="Why"/>. The window only calls these and says or writes what they return (the
/// tenth review: "move, don't add"); the rules review by review are notes/message-path.md. The model is asked as of
/// the last frame's end (K3). The eleventh review of 2026-11-30: "taken" and "after" are read only from output, never
/// from a clock, a name or a guess; a frame counts as after the Enter, or after an interrupt, only when it holds output
/// taken after it (<see cref="ClaudeModel.FrameOutput"/> against <see cref="ClaudeModel.Output"/> at the event, M1).
/// </summary>
public sealed class MessageFlight
{
    /// <summary>How long the text waits for a bare row, its Enter for the row to show it, and its flight for the row to be bare again.</summary>
    public const int WaitMs = 3000;

    /// <summary>How long after its Enter the row may still hold the message before the Enter is sent once more (FR-2.1: Claude Code drops an Enter in its first seconds).</summary>
    public const int AgainMs = 1500;

    private readonly ClaudeModel _model;
    private readonly Func<string?> _waitIdentity;
    private readonly Func<long> _clock;
    private readonly bool _askedThen;
    private readonly string? _waitedFor;
    private long _firstAsked = -1;
    private long _enterAsked = -1;
    private long _enteredAt;
    private long _outputAtEnter;
    private long _outputAtCut;
    private bool _interrupted;
    private bool _clears;
    private bool _decidedAtCut;
    private bool _rowHoldsIt;

    /// <summary>
    /// A message queued now: what Claude Code waits on now is what it is bound to (<see cref="QueuedWrite.MessageGoes"/>).
    /// <paramref name="own"/> for the user's own message from the message field, which the row is compared with
    /// without its hidden characters (M1) and which goes back into the field when it is given back; any other text, an
    /// offered line among them, only with them. <paramref name="shown"/> for a line an AI offered, as the question
    /// showed it: <c>AiCaution.LineNotSent</c> first, then the line as <c>McpOffer.Shown</c> makes it; every word about
    /// it starts with that (root rule 11).
    /// </summary>
    public MessageFlight(ClaudeModel model, string text, Func<string?> waitIdentity, Func<long> clock, bool own = false, string? shown = null)
    {
        _model = model;
        Text = text;
        _waitIdentity = waitIdentity;
        _clock = clock;
        Own = own;
        Shown = shown;
        _askedThen = model.PromptPending;
        _waitedFor = waitIdentity();
        Hides = AxKit.Core.DisplayText.HoldsHidden(text);
    }

    public string Text { get; }

    /// <summary>Whether it is the user's own message from the message field.</summary>
    public bool Own { get; }

    /// <summary>A line an AI offered, as the question showed it under the AI caution's words; null for any other text.</summary>
    public string? Shown { get; }

    /// <summary>Whether the text holds a hidden character, a line end and a tab aside (<see cref="AxKit.Core.DisplayText.HoldsHidden"/>): it gets no second Enter (K4, M1).</summary>
    public bool Hides { get; }

    /// <summary>Whether its first write went, so that Claude Code's row may hold it.</summary>
    public bool Typed { get; private set; }

    /// <summary>Whether its Enter went: from then on the window counts it as sent, and it is never given back (M-A).</summary>
    public bool Entered { get; private set; }

    /// <summary>Whether its flight is over: Claude Code has taken it, the limit after its Enter has come, or it was cut short after its Enter (<see cref="CutShort"/>). Its <see cref="End"/> may still wait on a later frame (<see cref="Undecided"/>).</summary>
    public bool Done { get; private set; }

    /// <summary>How its flight ended (<see cref="FlightEnd"/>), once it is <see cref="Done"/>.</summary>
    public FlightEnd End { get; private set; }

    /// <summary>Whether its end waits on a later frame (<see cref="FlightEnd.Asked"/>, <see cref="FlightEnd.Interrupted"/>, <see cref="FlightEnd.Unseen"/>), which <see cref="Decide"/> reads.</summary>
    public bool Undecided => Done && End is FlightEnd.Asked or FlightEnd.Interrupted or FlightEnd.Unseen;

    /// <summary>Whether it was sent into a question, which it answers: a draft on the row under that question is not its own (L3 of the eleventh review).</summary>
    public bool IntoQuestion => _askedThen;

    /// <summary>
    /// Whether Claude Code was seen taking it: a frame with output after its Enter showed the prompt row bare, nothing
    /// asked, and, after the user's Ctrl+C (<see cref="GivenBack.Cleared"/>), a frame from before the key, whose bare
    /// row may be the key's own (the eleventh review of 2026-11-30, FR-2.3a). Only such a message is one an interrupt
    /// may put back on the row (<see cref="Restorable"/>).
    /// </summary>
    public bool SeenTaken { get; private set; }

    /// <summary>The text that FR-2.3a's silent Ctrl+U may empty the row of after a later interrupt: this one's when it was <see cref="SeenTaken"/>, else null.</summary>
    public string? Restorable => SeenTaken ? Text : null;

    /// <summary>Claude Code's own line about the draft left on its row, as the frame showed it (<see cref="ClaudeModel.PromptRemark"/>); null when none stood.</summary>
    public string? Remark { get; private set; }

    /// <summary>Why the check that said over said it.</summary>
    public GivenBack Why { get; private set; } = GivenBack.Asked;

    /// <summary>Whether it still goes where it was meant to.</summary>
    public bool Goes() => QueuedWrite.MessageGoes(_askedThen, _waitedFor, _model.PromptPending, _waitIdentity());

    /// <summary>
    /// The message's writes for the window's queue, in order, each with the pause after it and its check: each line,
    /// Claude Code's Ctrl+J between two (a lone newline write: text and a line break in one write is a paste), the
    /// Enter, the Enter again, and an empty write where the queue waits until Claude Code has taken it
    /// (<see cref="AxKit.Core.Pty.WriteQueue"/> writes no empty text). The window queues these and nothing else for a
    /// message, and the tests queue the same.
    /// </summary>
    public IReadOnlyList<(string Text, int DelayAfter, Func<WriteCheck> Check)> Writes()
    {
        var writes = new List<(string, int, Func<WriteCheck>)>();
        var lines = Text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            writes.Add((lines[i], i == lines.Length - 1 ? 100 : 30, i == 0 ? First : Rest));
            if (i < lines.Length - 1)
            {
                writes.Add((ClaudeCodeKeys.NewLine, 30, Rest));
            }
        }

        writes.Add((ClaudeCodeKeys.Enter, 50, Enter));
        writes.Add((ClaudeCodeKeys.Enter, 50, Again));
        writes.Add((string.Empty, 50, Taken));
        return writes;
    }

    /// <summary>Whether the Enter was sent once more, the row still holding the message after <see cref="AgainMs"/>.</summary>
    public bool EnteredAgain { get; private set; }

    /// <summary>Its first write: only onto a bare prompt row (<see cref="QueuedWrite.MessageFirst"/>); a row not drawn by the limit is a reason of its own (M3).</summary>
    public WriteCheck First()
    {
        var now = _clock();
        _firstAsked = _firstAsked < 0 ? now : _firstAsked;
        var draft = _model.PromptDraft;
        var check = QueuedWrite.MessageFirst(_askedThen, _waitedFor, _model.PromptPending, _waitIdentity(), draft, now - _firstAsked, WaitMs);
        Typed |= check == WriteCheck.Goes;
        return check == WriteCheck.Over ? Over(!Goes() ? GivenBack.Asked : draft is null ? GivenBack.NotDrawn : GivenBack.NotBare) : check;
    }

    /// <summary>Its other lines and line breaks: while it still goes where it was meant to.</summary>
    public WriteCheck Rest() => Goes() ? WriteCheck.Goes : Over(GivenBack.Asked);

    /// <summary>
    /// Its Enter: once the frame shows it whole on the row (<see cref="QueuedWrite.MessageEnter"/>). The output taken
    /// by then is noted: only a frame with output after it counts as after the Enter (M1 of the eleventh review). A
    /// command that ends Claude Code (<see cref="ClaudeCodeTexts.EndsClaudeCode"/>) flies as any message does, its
    /// Enter sent again when the row still holds it and a draft said (M2); it counts as taken only when Claude Code
    /// has really ended (<see cref="CutShort"/> with <see cref="GivenBack.Ended"/>).
    /// </summary>
    public WriteCheck Enter()
    {
        var now = _clock();
        _enterAsked = _enterAsked < 0 ? now : _enterAsked;
        var check = QueuedWrite.MessageEnter(_askedThen, _waitedFor, _model.PromptPending, _waitIdentity(), _model.PromptHolds(Text, hiddenAside: Own), now - _enterAsked, WaitMs);
        if (check == WriteCheck.Goes)
        {
            _enteredAt = now;
            _outputAtEnter = _model.Output;
            Entered = true;
        }

        return check == WriteCheck.Over ? Over(Goes() ? GivenBack.NotShown : GivenBack.Asked) : check;
    }

    /// <summary>The Enter once more while the row still holds it, never for a text with a hidden character (<see cref="QueuedWrite.EnterAgain"/>), and never once its flight is over.</summary>
    public WriteCheck Again()
    {
        if (Done)
        {
            return WriteCheck.Skip;
        }

        var check = QueuedWrite.EnterAgain(_askedThen, _model.PromptPending, _model.PromptHolds(Text, hiddenAside: Own), Hides, _clock() - _enteredAt, AgainMs);
        EnteredAgain |= check == WriteCheck.Goes;
        return check;
    }

    /// <summary>
    /// Whether Claude Code has taken it (<see cref="QueuedWrite.Taken"/>): not yet while the row is not bare in a frame
    /// with output after the Enter (M1), until the limit; then skipped, whatever the row shows, and the flight is
    /// over, its end read off the frame (<see cref="Read"/>).
    /// </summary>
    public WriteCheck Taken()
    {
        if (Done)
        {
            return WriteCheck.Skip;
        }

        var check = QueuedWrite.Taken(_askedThen, _model.PromptPending, AfterEnter ? _model.PromptDraft : null, _clock() - _enteredAt, WaitMs);
        if (check == WriteCheck.Skip)
        {
            Ended(Read());
        }

        return check;
    }

    /// <summary>
    /// Its flight cut short after its Enter (the ninth review of 2026-11-29, H1): the queue was dropped before Claude
    /// Code was seen taking it. Never given back: its Enter went. A flight already over keeps its end.
    /// <list type="bullet">
    /// <item>A stop (<see cref="GivenBack.Stopped"/>): <see cref="FlightEnd.Stopped"/> whatever the frame shows, since Claude Code, gone, may not have taken it.</item>
    /// <item>Claude Code's own end (<see cref="GivenBack.Ended"/>; the tenth review, M2): a command that ends Claude Code is taken, its end being its answer (the eleventh review, M2); otherwise only a bare row in a frame with output after the Enter is taken, and anything else, a row not drawn among them, is <see cref="FlightEnd.Stopped"/> and written out (L2), since no row is left to hold it.</item>
    /// <item>The interrupt, and the user's Ctrl+C from the Send key menu (<see cref="GivenBack.Cleared"/>; M1, M4): decided from the last frame only when it holds output after the Enter; otherwise <see cref="FlightEnd.Interrupted"/>, which the first frame with output after the interrupt decides (<see cref="Decide"/>). A draft found after an interrupt is said in words that never claim Claude Code had not taken it: never taken, or put back by Claude Code (FR-2.3a), the frames cannot tell.</item>
    /// <item>A check that failed: from the last frame (<see cref="Read"/>).</item>
    /// </list>
    /// The output taken at the cut is noted: the window writes the interrupt's key right after, so only output taken
    /// later is after the key.
    /// </summary>
    public FlightEnd CutShort(GivenBack why)
    {
        if (Done)
        {
            return End;
        }

        _interrupted = why is GivenBack.Interrupted or GivenBack.Cleared;
        _clears = why == GivenBack.Cleared;
        _outputAtCut = _model.Output;
        Ended(why switch
        {
            GivenBack.Stopped => FlightEnd.Stopped,
            GivenBack.Ended => ClaudeCodeTexts.EndsClaudeCode(Text) || AfterEnter && !_model.PromptPending && _model.PromptDraft is { Length: 0 } ? FlightEnd.Taken : FlightEnd.Stopped,
            GivenBack.Interrupted or GivenBack.Cleared when !AfterEnter => FlightEnd.Interrupted,
            _ => Read(),
        });
        _decidedAtCut = !Undecided;
        return End;
    }

    /// <summary>
    /// For an end that waits on a later frame (<see cref="Undecided"/>), asked by the window at every frame's end: the
    /// end this frame settles, or null while it settles nothing. Only a frame with output after the event counts (M1 of
    /// the eleventh review): after the interrupt, output after the interrupt; else output after the Enter. Then a
    /// command's own screen is taken (<see cref="ClaudeCodeTexts.IsCommandScreen"/>, M3); a question keeps it waiting,
    /// as asked; a frame that asks nothing and draws the row decides by <see cref="AfterAsked"/>: a bare row taken, a
    /// draft left on the row, which the window says once. The window ends the watch itself when it types onto the row.
    /// </summary>
    public FlightEnd? Decide()
    {
        if (!Undecided || !(_interrupted ? AfterCut : AfterEnter))
        {
            return null;
        }

        if (_model.PromptPending && !CommandScreen)
        {
            End = FlightEnd.Asked;
            return null;
        }

        var end = CommandScreen ? FlightEnd.Taken : AfterAsked(false, _model.PromptDraft);
        if (end is { } settled)
        {
            Ended(settled);
        }

        return end;
    }

    /// <summary>
    /// What the last frame says of a message whose Enter went: taken for a message sent into a question, which it
    /// answered, and for a slash command whose own screen a frame with output after its Enter draws
    /// (<see cref="CommandScreen"/>; /permissions and /tasks draw it in the row's place); asked when Claude Code asks
    /// anything else; left on the row when the row shows a draft (any draft); taken when the row is bare or not drawn
    /// in a frame with output after the Enter; unseen when a frame with no output after the Enter shows no draft
    /// (<see cref="FlightEnd.Unseen"/>, M1 of the eleventh review), which the first frame with output after it decides.
    /// </summary>
    private FlightEnd Read() =>
        _askedThen ? FlightEnd.Taken
        : _model.PromptPending ? (CommandScreen ? FlightEnd.Taken : FlightEnd.Asked)
        : _model.PromptDraft is { Length: > 0 } ? FlightEnd.LeftOnRow
        : AfterEnter ? FlightEnd.Taken
        : FlightEnd.Unseen;

    /// <summary>Whether the last frame holds output taken after the Enter (M1 of the eleventh review): an empty quiet frame never does.</summary>
    private bool AfterEnter => _model.FrameOutput > _outputAtEnter;

    /// <summary>Whether the last frame holds output taken after the cut, which the window writes the interrupt's key right after.</summary>
    private bool AfterCut => _model.FrameOutput > _outputAtCut;

    /// <summary>Whether a frame with output after the Enter shows the command's own screen or question (<see cref="ClaudeCodeTexts.IsCommandScreen"/>, M3 of the eleventh review): no other screen means it was taken.</summary>
    private bool CommandScreen => AfterEnter && ClaudeCodeTexts.IsCommandScreen(Text, _model.PendingScreen?.Title ?? _model.PendingQuestion?.Title);

    private void Ended(FlightEnd end)
    {
        Done = true;
        End = end;
        Remark = end == FlightEnd.LeftOnRow ? _model.PromptRemark : null;
        _rowHoldsIt = end == FlightEnd.LeftOnRow && _model.PromptHolds(Text, hiddenAside: Own);
        SeenTaken = end == FlightEnd.Taken && !_askedThen && AfterEnter && !(_clears && AfterCut)
            && !_model.PromptPending && _model.PromptDraft is { Length: 0 };
    }

    /// <summary>
    /// The first whole frame after a question that asks nothing (the ninth review of 2026-11-29, M2): null while it
    /// still asks or draws no row; <see cref="FlightEnd.Taken"/> for a bare row; <see cref="FlightEnd.LeftOnRow"/> for
    /// a draft on the row.
    /// </summary>
    public static FlightEnd? AfterAsked(bool asks, string? draft) =>
        asks || draft is null ? null
        : draft.Length == 0 ? FlightEnd.Taken
        : FlightEnd.LeftOnRow;

    /// <summary>
    /// Whether an Enter of the empty field queued behind these flights is dropped when its turn comes (the tenth review
    /// of 2026-11-29, L1): one of them ended with a draft left on the row. It was pressed before that was said, and
    /// for a text with a hidden character it would be the second Enter K4 never sends.
    /// </summary>
    public static bool DropsEmptyEnter(IEnumerable<MessageFlight> ahead) => ahead.Any(one => one.Done && one.End == FlightEnd.LeftOnRow);

    /// <summary>
    /// What a write that goes by what Claude Code's row shows of an earlier message asks first, while that message's
    /// end waits on a later frame (<paramref name="mark"/>, the window's watch; L1 of the eleventh review of
    /// 2026-11-30): the empty field's Enter, and the row emptied after an interrupt (FR-2.3a). The last frame may be
    /// one from before the event, which still shows the message: not yet while the end is undecided, for
    /// <see cref="WaitMs"/> after <paramref name="waitedMs"/> began; then skipped, and nothing is written by it. Goes
    /// at once while no end waits, and the write's own check decides.
    /// </summary>
    public static WriteCheck UndecidedWait(MessageFlight? mark, long waitedMs) =>
        mark is not { Undecided: true } ? WriteCheck.Goes
        : waitedMs < WaitMs ? WriteCheck.NotYet
        : WriteCheck.Skip;

    /// <summary>Said when an Enter of the empty field waited for an earlier message's end and none came (<see cref="UndecidedWait"/>, L1).</summary>
    public const string EmptyEnterUndecidedSaid = "Your Enter in the empty field was not sent: Claude Code has not yet shown what became of the message before it";

    // ---- The words: every word the window says or writes about a flight (the tenth review, H1 and L6) ----

    /// <summary>The first words of a message as a line of the conversation names it (the ninth review of 2026-11-29, L3): its first line's first six words, with "..." when more follows, every hidden character written out.</summary>
    public static string FirstWords(string text)
    {
        var lines = text.Trim().Replace("\r\n", "\n").Split('\n');
        var words = lines[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var first = string.Join(' ', words.Take(6));
        return AxKit.Core.DisplayText.Visible(words.Length > 6 || lines.Length > 1 ? first + "..." : first);
    }

    /// <summary>Whose Enter it was, the one table of it (L6): the user's own, an AI's offered line's, or one axClaude typed for a command of its own or of a menu.</summary>
    private string EnterOf => Own ? "your Enter" : Shown is not null ? "its Enter" : $"the Enter axClaude sent for \"{FirstWords(Text)}\"";

    /// <summary>How a line of the conversation names it: by its first words; a line an AI offered as "it", after the line itself.</summary>
    private string Named => Shown is not null ? "it" : $"\"{FirstWords(Text)}\"";

    /// <summary>What every word about a line an AI offered starts with: that line, the AI caution first (H2).</summary>
    private string Lead => Shown is null ? string.Empty : Capital(Shown) + ". ";

    /// <summary>The message whole, as a line written out holds it: a line an AI offered as <see cref="Shown"/>.</summary>
    private string Whole => Shown is null ? Text.Replace("\n", " / ") : Capital(Shown);

    /// <summary>Whose message it is, as the closing question names it (L4 of the eleventh review, the one place of it): the user's own, a line an AI offered as "it", after the line itself (<see cref="Lead"/>), or a command axClaude typed by its first words.</summary>
    private string Whose => Own ? "a message you sent" : Shown is not null ? "it" : $"\"{FirstWords(Text)}\", which axClaude sent";

    /// <summary>
    /// What the window says, and the line it writes in the conversation, when its flight ended with a draft left on
    /// Claude Code's row (M-A; the ninth review, H2 and L3), with Claude Code's own line about it (<see cref="Remark"/>)
    /// when one stood. For a line an AI offered both start with it, whole: the advice that Enter in the empty field
    /// sends it never comes first (root rule 11). After an interrupt (M1 of the tenth review) the words never say
    /// Claude Code had not taken it: it may have kept it or put it back. <paramref name="fieldEmpty"/>: the advice to
    /// press Enter in the empty field is given as such only while the field is empty (L6: an interrupt can have put a
    /// second message back into it). The row holding other text than the message is said as "a draft", never as the
    /// message not taken (M5 of the eleventh review). Decided at the user's Ctrl+C from the Send key menu
    /// (<see cref="GivenBack.Cleared"/>, M4), from a frame with output after the Enter, before the key: what the row
    /// shows, then that the key clears it, and no advice to press Enter.
    /// </summary>
    public (string Said, string Line) DraftLeftWords(bool fieldEmpty)
    {
        var advice = fieldEmpty
            ? "Enter in the empty field sends it, the Send key menu can clear it"
            : "the Send key menu can clear it, and Enter sends it once the message field is empty";
        var claudes = Remark is null ? string.Empty : $". Claude Code says: {Remark}";
        var what = !_rowHoldsIt ? "a draft" : Own ? "your message" : Named;
        if (_clears && _decidedAtCut)
        {
            return ($"{Lead}Claude's prompt row shows {what}{claudes}. {CtrlCClears}",
                _rowHoldsIt
                    ? $"{Lead}Claude's prompt row showed {Named} when you pressed {ClaudeCodeKeys.CtrlCName}, which clears it."
                    : $"{Lead}Claude's prompt row showed a draft after {Named} when you pressed {ClaudeCodeKeys.CtrlCName}, which clears it.");
        }

        if (_interrupted)
        {
            return ($"{Lead}Claude's prompt row shows {what} after the interrupt: {advice}{claudes}",
                _rowHoldsIt
                    ? $"{Lead}After the interrupt Claude's prompt row shows {Named}: Claude Code may have kept it or put it back."
                    : $"{Lead}After the interrupt of {Named} Claude's prompt row shows a draft.");
        }

        return ($"{Lead}Claude's prompt row still shows a draft after {EnterOf}: {advice}{claudes}",
            _rowHoldsIt
                ? $"{Lead}Claude Code had not taken {Named} yet when axClaude last looked: a draft is still on Claude's prompt row."
                : $"{Lead}Claude's prompt row shows a draft after {(Own ? "your Enter of " + Named : EnterOf)}.");
    }

    /// <summary>What follows the row's words when the user's Ctrl+C from the Send key menu cut the flight (M4 of the eleventh review): the key clears the row.</summary>
    public const string CtrlCClears = $"Your {ClaudeCodeKeys.CtrlCName} clears it.";

    /// <summary>
    /// The conversation's line when Claude stopped before axClaude saw Claude Code take it (the ninth review, H1): the
    /// text written out whole, as a message given back on a stop is, so that a restart that empties the conversation
    /// writes it again; never "not sent", since its Enter went.
    /// </summary>
    public string StoppedLine() =>
        $"Claude stopped before axClaude saw Claude Code take a message whose Enter had gone, so it may not have taken it: {Whole}.";

    /// <summary>What is said, and the line written, when a check failed after its Enter (H1 of the tenth review): a line an AI offered named as it was shown, the caution first; whose Enter it was by <see cref="EnterOf"/>.</summary>
    public (string Said, string Line) FailedWords() =>
        (Shown is null ? $"An error in axClaude after {EnterOf}, in its log" : "An error in axClaude after the Enter of a line an AI offered, in its log",
            Shown is null
                ? $"axClaude could not check Claude's prompt row after {(Own ? "your Enter of " + Named : EnterOf)}, an error that is in its log."
                : $"{Lead}axClaude could not check Claude's prompt row after its Enter, an error that is in its log.");

    /// <summary>The line written when deciding its end threw (L7 of the tenth review): the message whole, so that nothing sent is lost.</summary>
    public string UndecidedLine() =>
        $"axClaude could not tell whether Claude Code took a message whose Enter had gone, an error that is in its log: {Whole}.";

    /// <summary>
    /// What the closing question says while this flight's message may be lost by closing (L2 of the tenth review),
    /// claiming no more than the frames showed; null when nothing is at stake: a draft said as left while the row still
    /// shows a draft, or an end still undecided while Claude Code asks. An undecided end with no row drawn and nothing
    /// asked is not at stake. Whose message it is comes from <see cref="Whose"/> (L4 of the eleventh review), a line an
    /// AI offered after the line itself; a row that holds other text is "a draft", never the message not taken (M5).
    /// </summary>
    public string? AtStake() =>
        End == FlightEnd.LeftOnRow && _model.PromptDraft is { Length: > 0 }
            ? Lead + (_interrupted ? $"Claude's prompt row shows a draft after you interrupted {Whose}."
                : _rowHoldsIt ? $"When axClaude last looked, Claude Code had not taken {Whose}."
                : $"Claude's prompt row shows a draft after {Whose}.") + " If you close now, it is lost."
        : Undecided && _model.PromptPending
            ? $"{Lead}Claude Code asked something right after {Whose}, before axClaude saw it take {(Shown is null ? "the message" : "the line")}. If you close now, it may be lost."
        : null;

    /// <summary>
    /// What the closing question says while a message is still on its way (L4 of the eleventh review: until then the
    /// window's own words): whose it is, and, once its Enter went, no more than that axClaude has not yet seen Claude
    /// Code take it. <paramref name="first"/> is the oldest flight not over.
    /// </summary>
    public static string OnItsWay(MessageFlight first)
    {
        var subject = first.Own ? "A message you sent" : first.Shown is not null ? "It" : $"The command \"{FirstWords(first.Text)}\" axClaude sent";
        return first.Lead + (first.Entered
            ? $"{subject} is still on its way to Claude: axClaude has not yet seen Claude Code take it. If you close now, it may be lost."
            : $"{subject} is still on its way to Claude, which has not taken it yet. If you close now, it is lost.");
    }

    /// <summary>Said when Enters of the empty field queued behind a message went with it (the ninth review, L4; the tenth, L8: also with no message queued).</summary>
    public static string EmptyEntersLost(int count) =>
        count == 1 ? "Your Enter in the empty field was not sent" : $"Your {count} Enters in the empty field were not sent";

    /// <summary>Said when an Enter of the empty field is dropped behind a flight that left a draft on the row (<see cref="DropsEmptyEnter"/>, L1).</summary>
    public const string EmptyEnterBeforeDraftSaid = "Your Enter in the empty field was not sent: it was pressed before axClaude said the draft. Enter again sends it";

    private static string Capital(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    private WriteCheck Over(GivenBack why)
    {
        Why = why;
        return WriteCheck.Over;
    }
}

/// <summary>
/// Why messages whose Enter had not gone were given back (D33): Claude Code began to ask while one was typed; its row
/// did not show the message; its row held other text, so nothing was typed; its row was not drawn, so nothing was
/// typed (the eighth review of 2026-11-28, M3); the user interrupted; Claude stopped; Claude Code ended by itself (the
/// tenth review of 2026-11-29, M2; given back as for a stop, and a flight whose Enter went is decided from its final
/// frame); a check failed (the seventh review, L2); the user's Ctrl+C from the Send key menu, which clears Claude Code's
/// row, cut the queue as the interrupt does (the eleventh review of 2026-11-30, M4; given back as for the interrupt). A
/// message whose Enter went is never given back (the eighth review, M-A).
/// </summary>
public enum GivenBack { Asked, NotShown, NotBare, NotDrawn, Interrupted, Stopped, Ended, Failed, Cleared }

/// <summary>
/// How the flight of a message whose Enter went ended (the ninth review of 2026-11-29, H1 and M2; the tenth, M1), read
/// off one whole frame: taken (the row bare or not drawn, the message answered a question it was sent into, a command
/// ended Claude Code or drew its own screen); left on the row (a draft there, nothing asked), which the window says
/// once; asked (Claude Code asks something), after which the window looks at the first frame that asks nothing;
/// interrupted (cut by the interrupt before a frame with output after its Enter), which the first frame with output
/// after the interrupt decides (<see cref="MessageFlight.Decide"/>); stopped (Claude stopped before it was seen taken),
/// which the window writes out; unseen (the last frame holds no output after its Enter and shows no draft: nothing yet
/// shows what Claude Code did with it; the eleventh review of 2026-11-30, M1), which the first frame with output after
/// the Enter decides. Never given back.
/// </summary>
public enum FlightEnd { Taken, LeftOnRow, Asked, Interrupted, Stopped, Unseen }
