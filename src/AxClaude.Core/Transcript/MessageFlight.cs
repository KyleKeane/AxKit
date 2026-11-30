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
/// The twelfth review of 2026-11-30: every word about the row says what axClaude saw and when it looked, never what
/// Claude Code did with the message (the one table, <see cref="DraftLeftWords"/> and the words after it), and every
/// decision over a flight is here, the window only calling it (<see cref="Ask"/>, <see cref="EmptyEnterAt"/>,
/// <see cref="ClearCheck"/>, <see cref="CutByKey"/>; L4).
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
    private readonly Func<MessageFlight?>? _markOf;
    private long _markAsked = -1;
    private long _firstAsked = -1;
    private long _enterAsked = -1;
    private long _enteredAt;
    private long _outputAtEnter;
    private long _outputAtCut;
    private long _cutAt;
    private bool _interrupted;
    private bool _clears;
    private bool _decidedAtCut;
    private bool _late;
    private bool _rowHoldsIt;

    /// <summary>
    /// A message queued now: what Claude Code waits on now is what it is bound to (<see cref="QueuedWrite.MessageGoes"/>).
    /// <paramref name="own"/> for the user's own message from the message field, which the row is compared with
    /// without its hidden characters (M1) and which goes back into the field when it is given back; any other text, an
    /// offered line among them, only with them. <paramref name="shown"/> for a line an AI offered, as the question
    /// showed it: <c>AiCaution.LineNotSent</c> first, then the line as <c>McpOffer.Shown</c> makes it; every word about
    /// it starts with that (root rule 11). <paramref name="mark"/>: the window's watch of an earlier flight whose end
    /// waits on a later frame (L2 of the twelfth review of 2026-11-30): the first write waits while it is undecided
    /// (<see cref="First"/>).
    /// </summary>
    public MessageFlight(ClaudeModel model, string text, Func<string?> waitIdentity, Func<long> clock, bool own = false, string? shown = null, Func<MessageFlight?>? mark = null)
    {
        _model = model;
        Text = text;
        _waitIdentity = waitIdentity;
        _clock = clock;
        _markOf = mark;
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
    /// asked (the eleventh review of 2026-11-30, FR-2.3a), and never after the user's Ctrl+C
    /// (<see cref="GivenBack.Cleared"/>; M1 of the twelfth review: a row cleared by the user's own key is never a
    /// message seen taken). Only such a message is one an interrupt may put back on the row (<see cref="Restorable"/>).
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

    /// <summary>
    /// Its first write: only onto a bare prompt row (<see cref="QueuedWrite.MessageFirst"/>); a row not drawn by the
    /// limit is a reason of its own (M3). While the end of an earlier flight waits on a later frame (the window's mark),
    /// the last frame may be one from before that flight's event: the first write waits for its end, <see cref="WaitMs"/>
    /// at most (<see cref="UndecidedWait"/>), then asks its own check (L2 of the twelfth review of 2026-11-30); never for
    /// a message sent into a question, which a draft under the question is not its own.
    /// </summary>
    public WriteCheck First()
    {
        var now = _clock();
        if (!_askedThen && _firstAsked < 0 && _markOf?.Invoke() is { Undecided: true } mark && !ReferenceEquals(mark, this))
        {
            _markAsked = _markAsked < 0 ? now : _markAsked;
            if (UndecidedWait(mark, now - _markAsked) == WriteCheck.NotYet)
            {
                return Goes() ? WriteCheck.NotYet : Over(GivenBack.Asked);
            }
        }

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

    /// <summary>
    /// The Enter once more while the row still holds it, never for a text with a hidden character
    /// (<see cref="QueuedWrite.EnterAgain"/>), and never once its flight is over. The row is read only from a frame
    /// with output after the Enter (L1 of the twelfth review of 2026-11-30: Claude Code redraws after an Enter it
    /// drops, SPEC.md §4.4 item 23; until then a frame from before the Enter, which still showed the message, sent it).
    /// </summary>
    public WriteCheck Again()
    {
        if (Done)
        {
            return WriteCheck.Skip;
        }

        var check = QueuedWrite.EnterAgain(_askedThen, _model.PromptPending, AfterEnter, _model.PromptHolds(Text, hiddenAside: Own), Hides, _clock() - _enteredAt, AgainMs);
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
    /// <item>The interrupt (M1 of the eleventh review): a message sent into a question, which it answered, is taken first (L4 of the thirteenth review of 2026-11-30: until then, cut before a frame with output after its Enter, it was <see cref="FlightEnd.Interrupted"/>, replaced the window's mark of an earlier flight still undecided, and a later frame said an earlier draft as its own); else decided from the last frame only when it holds output after the Enter; otherwise <see cref="FlightEnd.Interrupted"/>, which the first frame with output after the interrupt decides, or, when none has come <see cref="WaitMs"/> after it, the last frame (<see cref="Decide"/>; M3 of the twelfth review of 2026-11-30). A draft found after an interrupt is said in words that say what the row showed and when, never what Claude Code did with it.</item>
    /// <item>The user's Ctrl+C from the Send key menu (<see cref="GivenBack.Cleared"/>; M1 of the twelfth review): decided at the cut from the last frame, whatever output it holds, since the key may clear the row (or, in a turn, Claude Code may put the message back: the words say neither, L1 of the thirteenth review): a draft is said as the row showed it before the key, and a bare row is never one seen taken (<see cref="SeenTaken"/>).</item>
    /// <item>A check that failed: from the last frame (<see cref="Read"/>).</item>
    /// </list>
    /// The output taken at the cut is noted, and when: the window writes the interrupt's key right after, so only output
    /// taken later is after the key.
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
        _cutAt = _clock();
        Ended(why switch
        {
            GivenBack.Stopped => FlightEnd.Stopped,
            GivenBack.Ended => ClaudeCodeTexts.EndsClaudeCode(Text) || AfterEnter && !_model.PromptPending && _model.PromptDraft is { Length: 0 } ? FlightEnd.Taken : FlightEnd.Stopped,
            GivenBack.Cleared => Read(lastFrame: true),
            GivenBack.Interrupted when _askedThen => FlightEnd.Taken,
            GivenBack.Interrupted when !AfterEnter => FlightEnd.Interrupted,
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
    /// M3 of the twelfth review of 2026-11-30: when no output has come after the interrupt <see cref="WaitMs"/> after
    /// it, the last frame decides as <see cref="Read"/> decides at the limit (a draft left on the row, a bare or undrawn
    /// row taken, a question still asked), and the words say that axClaude saw nothing drawn after the key. Until then
    /// such an end stayed undecided for good: no draft was said, closing never asked, and every Enter of the empty field
    /// was refused. The window asks again when the wait is over, and before every write that reads the row.
    /// </summary>
    public FlightEnd? Decide()
    {
        if (!Undecided)
        {
            return null;
        }

        var after = _interrupted ? AfterCut : AfterEnter;
        var late = _interrupted && !after && _clock() - _cutAt >= WaitMs;
        if (!after && !late)
        {
            return null;
        }

        if (_model.PromptPending && !CommandScreen)
        {
            End = FlightEnd.Asked;
            return null;
        }

        var end = CommandScreen ? FlightEnd.Taken
            : late ? (_model.PromptDraft is { Length: > 0 } ? FlightEnd.LeftOnRow : FlightEnd.Taken)
            : AfterAsked(false, _model.PromptDraft);
        if (end is { } settled)
        {
            _late = late;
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
    /// <paramref name="lastFrame"/>: the last frame decides whatever output it holds (the Send key menu's Ctrl+C, M1 of
    /// the twelfth review), a bare or undrawn row being taken.
    /// </summary>
    private FlightEnd Read(bool lastFrame = false) =>
        _askedThen ? FlightEnd.Taken
        : _model.PromptPending ? (CommandScreen ? FlightEnd.Taken : FlightEnd.Asked)
        : _model.PromptDraft is { Length: > 0 } ? FlightEnd.LeftOnRow
        : AfterEnter || lastFrame ? FlightEnd.Taken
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
        SeenTaken = end == FlightEnd.Taken && !_askedThen && AfterEnter && !_clears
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

    // ---- The decisions the window asks (the twelfth review of 2026-11-30, L4: the window holds no condition over a
    // flight's state beyond calling these) ----

    /// <summary>
    /// One check of one of its writes, asked for the window (<c>MessageChecks</c>): the check's answer and what it
    /// changed, so that the window acts on each change once without reading the flight's state itself (L4 of the
    /// twelfth review of 2026-11-30).
    /// </summary>
    public FlightStep Ask(Func<WriteCheck> check)
    {
        var typed = Typed;
        var entered = Entered;
        var again = EnteredAgain;
        var done = Done;
        var answer = check();
        var nowTyped = !typed && Typed;
        return new FlightStep(answer, nowTyped && !IntoQuestion, !entered && Entered, !again && EnteredAgain, !done && Done);
    }

    /// <summary>The flights of a dropped queue whose Enter went, which are cut short, and those whose Enter had not gone, which are given back, each in order (<c>WritesDropped</c>).</summary>
    public static (List<MessageFlight> Entered, List<MessageFlight> NotEntered) ByEnter(IEnumerable<MessageFlight> flights)
    {
        var all = flights.ToList();
        return (all.Where(one => one.Entered).ToList(), all.Where(one => !one.Entered).ToList());
    }

    /// <summary>The text Claude Code's row may hold of messages given back (FR-2.3a): the first one's, when its first write went; else null.</summary>
    public static string? RowMayHold(IReadOnlyList<MessageFlight> givenBack) => givenBack.Count > 0 && givenBack[0].Typed ? givenBack[0].Text : null;

    /// <summary>Whether a key sent to Claude Code from the Send key menu is an interrupt (L2 of the twelfth review of 2026-11-30): Ctrl+C and Escape both, which set the window's flag of an interrupt since the last message (FR-2.3a).</summary>
    public static bool KeyInterrupts(string key) => key == ClaudeCodeKeys.CtrlC || key == ClaudeCodeKeys.Escape;

    /// <summary>
    /// How a key sent from the Send key menu cuts the queue (the tenth review of 2026-11-29, M4; the eleventh, M4): an
    /// interrupt's key while a flight whose Enter went is in it cuts it as the interrupt does, Ctrl+C as the key that
    /// clears the row (<see cref="GivenBack.Cleared"/>), Escape as the interrupt; null when the key cuts nothing.
    /// </summary>
    public static GivenBack? CutByKey(string key, IEnumerable<MessageFlight> flights) =>
        KeyInterrupts(key) && flights.Any(one => one.Entered) ? (key == ClaudeCodeKeys.CtrlC ? GivenBack.Cleared : GivenBack.Interrupted) : null;

    /// <summary>
    /// What is ahead of an Enter of the empty field when it is pressed (M2 of the twelfth review of 2026-11-30): the
    /// flights in the queue and the window's mark, an earlier flight whose end waits on a later frame. Until then the
    /// mark was not counted: an Enter pressed while an interrupted flight's end waited went after the draft was said,
    /// pressed before it.
    /// </summary>
    public static IReadOnlyList<MessageFlight> AheadOfEmptyEnter(IEnumerable<MessageFlight> queued, MessageFlight? mark) =>
        mark is { Undecided: true } ? [.. queued, mark] : [.. queued];

    /// <summary>Whether an Enter of the empty field is queued at all (FR-2.1): while Claude Code asks, while an earlier flight's end waits on a later frame, or while the row shows a draft; else "Nothing to send".</summary>
    public static bool EmptyEnterQueues(ClaudeModel model, MessageFlight? mark) =>
        model.PromptPending || mark is { Undecided: true } || model.PromptDraft is { Length: > 0 };

    /// <summary>
    /// The turn of an Enter of the empty field (FR-2.1; the seventh review, L6; the tenth, L1; the eleventh, L1; the
    /// twelfth, M2): sent into the question it was pressed at while that very question waits; else it waits while an
    /// earlier flight's end is undecided, three seconds at most; it is dropped when a flight ahead of it
    /// (<see cref="AheadOfEmptyEnter"/>) ended with a draft left on the row, which was said after it was pressed; it
    /// sends a draft the row shows while nothing is asked; else nothing to send, or over when a question came between.
    /// </summary>
    public static EmptyEnterTurn EmptyEnterAt(bool askedThen, string? waitedFor, ClaudeModel model, string? waitsOnNow, MessageFlight? mark, IReadOnlyList<MessageFlight> ahead, long waitedMs)
    {
        var wait = askedThen ? WriteCheck.Goes : UndecidedWait(mark, waitedMs);
        if (wait == WriteCheck.NotYet)
        {
            return EmptyEnterTurn.Waits;
        }

        if (wait == WriteCheck.Skip)
        {
            return EmptyEnterTurn.Undecided;
        }

        if (!askedThen && DropsEmptyEnter(ahead))
        {
            return EmptyEnterTurn.BeforeDraft;
        }

        if (askedThen ? QueuedWrite.MessageGoes(true, waitedFor, model.PromptPending, waitsOnNow) : !model.PromptPending && model.PromptDraft is { Length: > 0 })
        {
            return EmptyEnterTurn.Goes;
        }

        return !askedThen && !model.PromptPending ? EmptyEnterTurn.NothingToSend : EmptyEnterTurn.Asked;
    }

    /// <summary>
    /// The flight the row's emptying after an interrupt waits for (FR-2.3a; L1 of the eleventh review): the window's
    /// mark, while its end is undecided, when there was an interrupt since the last message and no message was given
    /// back; else null.
    /// </summary>
    public static MessageFlight? ClearWaitsOn(string? givenBack, bool interrupted, MessageFlight? mark) =>
        givenBack is null && interrupted && mark is { Undecided: true } ? mark : null;

    /// <summary>
    /// The first check of the keys that empty Claude Code's row before the next message (FR-2.3a; L4 of the twelfth
    /// review of 2026-11-30, from the window): while <paramref name="waiting"/>, the flight the interrupt cut, is still
    /// the mark and undecided, not yet, three seconds at most (over when the next message no longer goes); then the row
    /// is emptied only of the message given back (<paramref name="known"/>) or of the interrupted one when it was seen
    /// taken, and only while the row holds exactly that text (<see cref="QueuedWrite.ClearGivenBack"/>); skipped
    /// otherwise.
    /// </summary>
    public static WriteCheck ClearCheck(string? known, MessageFlight? waiting, MessageFlight? mark, long waitedMs, bool messageGoes, ClaudeModel model)
    {
        if (waiting is not null && UndecidedWait(ReferenceEquals(mark, waiting) ? waiting : null, waitedMs) == WriteCheck.NotYet)
        {
            return messageGoes ? WriteCheck.NotYet : WriteCheck.Over;
        }

        var last = waiting is null ? known : waiting.Restorable;
        return last is null ? (messageGoes ? WriteCheck.Skip : WriteCheck.Over) : QueuedWrite.ClearGivenBack(messageGoes, model.PromptHolds(last));
    }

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

    /// <summary>What the Enter's line names when the row showed other text: whose Enter it was, the message by its first words (an AI's line as "its Enter", the line itself coming first).</summary>
    private string EnterOfNamed => Own ? "your Enter of " + Named : EnterOf;

    /// <summary>
    /// The key that cut the flight, as the words name it (the twelfth review of 2026-11-30): the user's Ctrl+C from
    /// the Send key menu, or the interrupt (Ctrl+I, Claude, Interrupt, or Escape from the Send key menu).
    /// </summary>
    private string CutBy => _clears ? $"your {ClaudeCodeKeys.CtrlCName}" : "the interrupt";

    /// <summary>
    /// The table of words about what Claude Code's prompt row held when a flight ended with a draft left on it (the
    /// twelfth review of 2026-11-30, "words true by construction"): what the window says and the line it writes in the
    /// conversation, each saying what axClaude saw and when it looked, never what Claude Code did with the message
    /// (<c>MessageFlightTests.Every_word_about_the_row_says_when_axClaude_looked</c>). One row for each way such an
    /// end is decided:
    /// <list type="bullet">
    /// <item>At the user's Ctrl+C from the Send key menu, from the last frame (M1): what the row last showed before
    /// the key, and nothing of what the key did to the row (L1 of the thirteenth review: in a turn Claude Code may put
    /// the message back); no advice to press Enter, and no line of Claude Code's.</item>
    /// <item>At an interrupt, from a frame with output after the Enter: what the row last showed before the key.</item>
    /// <item>After an interrupt, with no output drawn after it within the wait (M3): what the row last showed before
    /// the key, and that axClaude saw nothing drawn after it.</item>
    /// <item>After an interrupt, by a frame with output after the key: what the row showed when axClaude looked after
    /// it, the line naming the Enter first (L2 of the thirteenth review).</item>
    /// <item>Otherwise (the wait after the Enter, a check that failed, the first frame that asks nothing after a
    /// question): what the row last showed when axClaude looked after the Enter.</item>
    /// </list>
    /// Claude Code's own line about the draft follows when one stood (<see cref="Remark"/>, M-A). For a line an AI
    /// offered both start with it, whole: the advice that Enter in the empty field sends it never comes first (root rule
    /// 11; the ninth review, H2). <paramref name="fieldEmpty"/>: the advice to press Enter in the empty field only while
    /// the field is empty (the tenth review, L6). The row holding other text than the message is "a draft" (M5 of the
    /// eleventh review).
    /// </summary>
    public (string Said, string Line) DraftLeftWords(bool fieldEmpty)
    {
        var advice = fieldEmpty
            ? "Enter in the empty field sends it, the Send key menu can empty the row"
            : "the Send key menu can empty the row, and Enter sends it once the message field is empty";
        var claudes = Remark is null ? string.Empty : $". Claude Code says: {Remark}";
        var what = !_rowHoldsIt ? "a draft" : Own ? "your message" : Named;
        var shown = _rowHoldsIt ? Named : "a draft";
        var of = _rowHoldsIt ? string.Empty : Shown is null ? $" of {Named}" : " of the line";
        if (_clears && _decidedAtCut)
        {
            // L1 of the thirteenth review: what the key does to the row is Claude Code's (in a turn it may put the
            // message back), so the words say only what the row last showed before it.
            return ($"{Lead}Claude's prompt row last showed {what} before {CutBy}.",
                $"{Lead}After the Enter{of}, Claude's prompt row last showed {shown} before {CutBy}.");
        }

        if (_interrupted && (_late || _decidedAtCut))
        {
            var nothing = _late ? ", and axClaude saw nothing drawn after it" : string.Empty;
            return ($"{Lead}Claude's prompt row last showed {what} before {CutBy}{nothing}: {advice}{claudes}",
                $"{Lead}After the Enter{of}, Claude's prompt row last showed {shown} before {CutBy}{nothing}.");
        }

        if (_interrupted)
        {
            return ($"{Lead}Claude's prompt row last showed {what} when axClaude looked after {CutBy}: {advice}{claudes}",
                $"{Lead}After the Enter{of}, Claude's prompt row showed {shown} when axClaude looked after {CutBy}.");
        }

        // After the Enter axClaude typed for a command, the command is named by the Enter, not twice.
        var held = !_rowHoldsIt ? "a draft" : Own ? "your message" : "it";
        return ($"{Lead}Claude's prompt row last showed {held} when axClaude looked after {EnterOf}: {advice}{claudes}",
            _rowHoldsIt
                ? $"{Lead}Claude's prompt row last showed {Named} when axClaude looked after its Enter."
                : $"{Lead}Claude's prompt row last showed a draft when axClaude looked after {EnterOfNamed}.");
    }

    /// <summary>
    /// The conversation's line when Claude stopped before axClaude saw the row empty after the message's Enter (the
    /// ninth review, H1): the text written out whole, as a message given back on a stop is, so that a restart that
    /// empties the conversation writes it again; never "not sent", since its Enter went; never what Claude Code did
    /// with it (the twelfth review of 2026-11-30).
    /// </summary>
    public string StoppedLine() =>
        $"Claude stopped before axClaude saw Claude's prompt row empty after a message whose Enter had gone: {Whole}.";

    /// <summary>What is said, and the line written, when a check failed after its Enter (H1 of the tenth review): a line an AI offered named as it was shown, the caution first; whose Enter it was by <see cref="EnterOf"/>.</summary>
    public (string Said, string Line) FailedWords() =>
        (Shown is null ? $"An error in axClaude after {EnterOf}, in its log" : "An error in axClaude after the Enter of a line an AI offered, in its log",
            Shown is null
                ? $"axClaude could not check Claude's prompt row after {EnterOfNamed}, an error that is in its log."
                : $"{Lead}axClaude could not check Claude's prompt row after its Enter, an error that is in its log.");

    /// <summary>The line written when deciding its end threw (L7 of the tenth review): the message whole, so that nothing sent is lost.</summary>
    public string UndecidedLine() =>
        $"axClaude could not read Claude's prompt row after a message whose Enter had gone, an error that is in its log: {Whole}.";

    /// <summary>
    /// What the closing question says while this flight's message may be lost by closing (L2 of the tenth review),
    /// saying what axClaude saw when it last looked (the twelfth review of 2026-11-30); null when nothing is at stake:
    /// a draft said as left while the row still shows a draft, an end still undecided while Claude Code asks, or an
    /// interrupted end still undecided while the last frame, from before anything drawn after the interrupt, shows a
    /// draft ("may be lost"; L5 of the thirteenth review of 2026-11-30). An undecided end with no row drawn and nothing
    /// asked is not at stake. Whose message it is comes from
    /// <see cref="Whose"/> (L4 of the eleventh review), a line an AI offered after the line itself; a row that holds
    /// other text is "a draft" (M5), read as the last frame shows it now.
    /// </summary>
    public string? AtStake() =>
        End == FlightEnd.LeftOnRow && _model.PromptDraft is { Length: > 0 }
            ? Lead + (_model.PromptHolds(Text, hiddenAside: Own)
                ? $"When axClaude last looked, Claude's prompt row showed {Whose}."
                : $"When axClaude last looked, Claude's prompt row showed a draft after {Whose}.") + " If you close now, it is lost."
        : Undecided && _model.PromptPending
            ? $"{Lead}When axClaude last looked, Claude Code asked something, and axClaude had not seen its prompt row empty after {Whose}. If you close now, it may be lost."
        : End == FlightEnd.Interrupted && Undecided && _model.PromptDraft is { Length: > 0 }
            ? Lead + (_model.PromptHolds(Text, hiddenAside: Own)
                ? $"When axClaude last looked, Claude's prompt row showed {Whose}"
                : $"When axClaude last looked, Claude's prompt row showed a draft after {Whose}") + $", and axClaude had not yet seen anything drawn after {CutBy}. If you close now, it may be lost."
        : null;

    /// <summary>
    /// What the closing question says while a message is still on its way (L4 of the eleventh review: until then the
    /// window's own words): whose it is, and, once its Enter went, no more than what axClaude has not yet seen (the
    /// twelfth review). <paramref name="first"/> is the oldest flight not over.
    /// </summary>
    public static string OnItsWay(MessageFlight first)
    {
        var subject = first.Own ? "A message you sent" : first.Shown is not null ? "It" : $"The command \"{FirstWords(first.Text)}\" axClaude sent";
        return first.Lead + (first.Entered
            ? $"{subject} is still on its way to Claude: axClaude has not yet seen Claude's prompt row empty after its Enter. If you close now, it may be lost."
            : $"{subject} is still on its way to Claude: its Enter has not gone yet. If you close now, it is lost.");
    }

    /// <summary>Said when an Enter of the empty field waited for an earlier message's end and none came (<see cref="UndecidedWait"/>, L1 of the eleventh review).</summary>
    public const string EmptyEnterUndecidedSaid = "Your Enter in the empty field was not sent: axClaude has not yet seen what became of the message before it";

    /// <summary>
    /// What the log says of messages given back (<c>GiveBack</c>, from the window; L4 of the twelfth review of
    /// 2026-11-30): fixed words, never a text that was sent.
    /// </summary>
    public static string GivenBackLog(GivenBack why) => why switch
    {
        GivenBack.Asked => "The rest of a message was not written: Claude Code began to ask something while it was typed",
        GivenBack.NotShown => "A message's Enter was never written: Claude's prompt row did not show the message",
        GivenBack.NotBare => "A message was not typed: Claude's prompt row held other text",
        GivenBack.NotDrawn => "A message was not typed: Claude's prompt row was not shown",
        GivenBack.Interrupted => "A message was given back: interrupted before its Enter",
        GivenBack.Cleared => $"A message was given back: {ClaudeCodeKeys.CtrlCName} from the Send key menu before its Enter",
        GivenBack.Failed => "A message was given back: a check of the write queue failed",
        _ => "A message was given back: Claude stopped",
    };

    /// <summary>
    /// The texts of messages given back that do not go into the message field (F2): all of them when the field held
    /// other text (<paramref name="restored"/> false), else every one that is not the user's own; a line an AI offered
    /// as it was shown (K5). The window writes them out on a stop when there are any.
    /// </summary>
    public static List<string> NotIntoField(IReadOnlyList<MessageFlight> dropped, bool restored) =>
        dropped.Where(one => !(restored && one.Own)).Select(TextOf).ToList();

    /// <summary>
    /// The line the conversation gets, and what is said, when messages whose Enter had not gone are given back
    /// (<c>GiveBack</c>, from the window; L4 of the twelfth review of 2026-11-30): why, where the user's own messages
    /// went (<paramref name="restored"/>: back into the field, one after another), the messages after the first, and
    /// every text not put into the field (<see cref="NotIntoField"/>): the user's own "here" when the field held other
    /// text, a line an AI offered only as "not put into the field" (L5 of the fourteenth review of 2026-11-30). The
    /// user's Ctrl+C is named as such (<see cref="GivenBack.Cleared"/>), never as an interrupt; none of the words says
    /// what Claude Code did with a message, only that its Enter had not gone, and a word about what the row held says
    /// when axClaude looked (L4 of the fourteenth). <paramref name="askedWords"/>: what the window says when Claude
    /// asked something meanwhile. Every count is the list's (M1 of the thirteenth review): how many came after the
    /// first, how many of those are in the field (the user's own alone), and "your 3 messages" when more than one is
    /// back. Enter's advice says what Enter will do (M1 of the fourteenth): "sends it again" only for one message back
    /// that is the first, "sends it" for the user's message behind a line an AI offered, which is named once ("your
    /// message after the line", L2), and "sends the field as one message" when several are back.
    /// </summary>
    public static (string Line, string Said) GivenBackWords(GivenBack why, IReadOnlyList<MessageFlight> dropped, bool restored, string askedWords)
    {
        // M1 of the thirteenth review of 2026-11-30: every count is read from the list itself. The messages after the
        // first are counted; those of them in the field are only the user's own (a line an AI offered is never put
        // into the field, and is named among the texts not put into it).
        var first = dropped[0].Own;
        var back = restored ? dropped.Count(one => one.Own) : 0;
        var later = dropped.Count - 1;
        var laterBack = restored ? dropped.Skip(1).Count(one => one.Own) : 0;
        var what = first ? "your message" : "the line";

        // The line: the field's part and the messages after the first. A line an AI offered first: the user's messages
        // after it are named once, in one sentence (L2 of the fourteenth review).
        var field = first && back > 0 ? " The message is back in the message field." : string.Empty;
        var after = later == 0 ? string.Empty
            : laterBack == 0 ? $" The {Counted(later)} sent after it {(later == 1 ? "was" : "were")} not typed either."
            : first && laterBack == later ? $" The {Counted(later)} sent after it {(later == 1 ? "was not typed either and is" : "were not typed either and are")} in the field after it."
            : first ? $" The {later} messages sent after it were not typed either; {laterBack} of them {(laterBack == 1 ? "is" : "are")} in the field after it."
            : laterBack == later ? (later == 1 ? " Your message sent after it was not typed either and is back in the message field." : $" Your {later} messages sent after it were not typed either and are back in the message field, one after another.")
            : $" The {later} messages sent after it were not typed either; {laterBack} of them {(laterBack == 1 ? "is back in the message field" : "are back in the message field, one after another")}.";

        // Enter's advice (M1 of the fourteenth review), only where the row did not show the message: Enter sends the
        // field as it stands. Right after what is in the field, before any text not put into it.
        var advice = why != GivenBack.NotShown || back == 0 ? null
            : back > 1 ? "Enter sends the field as one message, or edit it first"
            : first ? "Enter sends it again"
            : "Enter sends it";
        var early = first && back == 1;
        var told = field + (early && advice is not null ? $" {advice}." : string.Empty) + after + (!early && advice is not null ? $" {advice}." : string.Empty);

        var mine = restored ? new List<string>() : dropped.Where(one => one.Own).Select(TextOf).ToList();
        var others = dropped.Where(one => !one.Own).Select(TextOf).ToList();
        var kept = (mine.Count == 0 ? string.Empty : $" The message field held other text, so {(mine.Count == 1 ? "it is" : "they are")} here: {string.Join(" / ", mine)}.")
            + (others.Count == 0 ? string.Empty : $" Not put into the field: {string.Join(" / ", others)}.");
        var line = why switch
        {
            GivenBack.NotShown => $"Not sent yet: Claude's prompt row did not show {what}, so its Enter was not sent.",
            GivenBack.NotBare => $"Not sent: Claude's prompt row held other text when axClaude looked before typing {what}, so it was not typed. The Send key menu can empty the row.",
            GivenBack.NotDrawn => $"Not sent: Claude's prompt row was not shown when axClaude looked before typing {what}, so it was not typed.",
            GivenBack.Failed => "Not sent: axClaude could not check Claude's prompt row, an error that is in its log.",
            GivenBack.Interrupted => $"Not sent: you interrupted before the Enter of {what}.",
            GivenBack.Cleared => $"Not sent: your {ClaudeCodeKeys.CtrlCName} came before the Enter of {what}.",
            GivenBack.Stopped or GivenBack.Ended => $"Not sent: Claude stopped before the Enter of {what}.",
            _ => $"Not sent: Claude asked something while {what} was being typed to it.",
        } + told + kept;

        // What is said: the same counts, short. A line an AI offered first: the user's messages after it (L2).
        var isBack = first
            ? back == 1 ? "the message is back in the message field" : $"your {back} messages are back in the message field, one after another"
            : back == 1 ? "your message after the line was not typed and is back in the message field" : $"your {back} messages after the line were not typed and are back in the message field, one after another";
        var said = why switch
        {
            GivenBack.NotShown => restored ? $"Not sent yet: {isBack}; {advice}" : "Not sent yet: Claude's prompt row did not show it",
            GivenBack.NotBare => restored ? $"Not sent: Claude's prompt row held other text when axClaude looked; {isBack}" : "Not sent: Claude's prompt row held other text when axClaude looked",
            GivenBack.NotDrawn => restored ? $"Not sent: Claude's prompt row was not shown when axClaude looked; {isBack}" : "Not sent: Claude's prompt row was not shown when axClaude looked",
            GivenBack.Failed => restored ? $"Not sent: an error in axClaude; {isBack}" : "Not sent: an error in axClaude",
            GivenBack.Interrupted or GivenBack.Cleared => restored ? $"Not sent: {isBack}" : "Not sent",
            _ => askedWords,
        };

        // The messages after the first not yet named: those back in the field are named by isBack where it is said.
        var named = restored && why is not (GivenBack.Asked or GivenBack.Stopped or GivenBack.Ended) ? laterBack : 0;
        var rest = later - named;
        return (line, rest == 0 ? said
            : named == 0 ? rest == 1 ? $"{said}; the one after it was not typed either" : $"{said}; the {rest} after it were not typed either"
            : rest == 1 ? $"{said}; one more was not typed either" : $"{said}; {rest} more were not typed either");
    }

    private static string Counted(int count) => count == 1 ? "message" : $"{count} messages";

    private static string TextOf(MessageFlight one) => one.Shown ?? one.Text.Replace("\n", " / ");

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
/// row, cut the queue as the interrupt does (the eleventh review of 2026-11-30, M4; given back as for the interrupt, in
/// words of its own since the twelfth, L4). A
/// message whose Enter went is never given back (the eighth review, M-A).
/// </summary>
public enum GivenBack { Asked, NotShown, NotBare, NotDrawn, Interrupted, Stopped, Ended, Failed, Cleared }

/// <summary>
/// How the flight of a message whose Enter went ended (the ninth review of 2026-11-29, H1 and M2; the tenth, M1), read
/// off one whole frame: taken (the row bare or not drawn, the message answered a question it was sent into, a command
/// ended Claude Code or drew its own screen); left on the row (a draft there, nothing asked), which the window says
/// once; asked (Claude Code asks something), after which the window looks at the first frame that asks nothing;
/// interrupted (cut by the interrupt before a frame with output after its Enter), which the first frame with output
/// after the interrupt decides, or the last frame when none has come three seconds after it (<see cref="MessageFlight.Decide"/>;
/// the twelfth review of 2026-11-30, M3); stopped (Claude stopped before it was seen taken),
/// which the window writes out; unseen (the last frame holds no output after its Enter and shows no draft: nothing yet
/// shows what Claude Code did with it; the eleventh review of 2026-11-30, M1), which the first frame with output after
/// the Enter decides. Never given back.
/// </summary>
public enum FlightEnd { Taken, LeftOnRow, Asked, Interrupted, Stopped, Unseen }

/// <summary>
/// What one check of a flight's write answered and changed (<see cref="MessageFlight.Ask"/>; the twelfth review of
/// 2026-11-30, L4): its answer; whether its first write went just now, outside a question, which ends the window's
/// watch of an earlier flight (from then on a draft on the row is this one's); whether its Enter went (it counts as
/// sent); whether the Enter went once more; whether its flight is over (the window hands its end to the one decision).
/// </summary>
public readonly record struct FlightStep(WriteCheck Answer, bool EndsWatch, bool Sent, bool SentAgain, bool Ended);

/// <summary>
/// The turn of an Enter of the empty field (<see cref="MessageFlight.EmptyEnterAt"/>): it waits; it is dropped because
/// the end of the message before it stayed undecided; it is dropped because a flight ahead of it left a draft that was
/// said after it was pressed; it goes; nothing is on the row to send; a question came between, which drops it with
/// what is behind it.
/// </summary>
public enum EmptyEnterTurn { Waits, Undecided, BeforeDraft, Goes, NothingToSend, Asked }
