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
/// the last frame's end (K3).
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
    private int _framesAtEnter;
    private int _framesAtCut;
    private bool _interrupted;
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

    /// <summary>Whether its end waits on a later frame (<see cref="FlightEnd.Asked"/>, <see cref="FlightEnd.Interrupted"/>), which <see cref="Decide"/> reads.</summary>
    public bool Undecided => Done && End is FlightEnd.Asked or FlightEnd.Interrupted;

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
    /// Its Enter: once the frame shows it whole on the row (<see cref="QueuedWrite.MessageEnter"/>). The frame it went
    /// on is remembered (M1 of the tenth review). A command that ends Claude Code (<see cref="ClaudeCodeTexts.EndsClaudeCode"/>)
    /// is taken at its Enter: nothing is drawn again to show it (M2).
    /// </summary>
    public WriteCheck Enter()
    {
        var now = _clock();
        _enterAsked = _enterAsked < 0 ? now : _enterAsked;
        var check = QueuedWrite.MessageEnter(_askedThen, _waitedFor, _model.PromptPending, _waitIdentity(), _model.PromptHolds(Text, hiddenAside: Own), now - _enterAsked, WaitMs);
        if (check == WriteCheck.Goes)
        {
            _enteredAt = now;
            _framesAtEnter = _model.FramesKept;
            Entered = true;
            if (ClaudeCodeTexts.EndsClaudeCode(Text))
            {
                Ended(FlightEnd.Taken);
            }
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
    /// Whether Claude Code has taken it (<see cref="QueuedWrite.Taken"/>): not yet while the row is not bare, until the
    /// limit; then skipped, whatever the row shows, and the flight is over, its end read off the frame (<see cref="Read"/>).
    /// </summary>
    public WriteCheck Taken()
    {
        if (Done)
        {
            return WriteCheck.Skip;
        }

        var check = QueuedWrite.Taken(_askedThen, _model.PromptPending, _model.PromptDraft, _clock() - _enteredAt, WaitMs);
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
    /// <item>Claude Code's own end (<see cref="GivenBack.Ended"/>; the tenth review, M2): its final frame decides, as the limit would; taken stays taken, and anything else is <see cref="FlightEnd.Stopped"/>, since no row is left to hold it.</item>
    /// <item>The interrupt (M1): decided from the last frame only when a whole frame has ended since the Enter; otherwise <see cref="FlightEnd.Interrupted"/>, which the first whole frame after the interrupt decides (<see cref="Decide"/>). A draft found after an interrupt is said in words that never claim Claude Code had not taken it: never taken, or put back by Claude Code (FR-2.3a), the frames cannot tell.</item>
    /// <item>A check that failed: from the last whole frame.</item>
    /// </list>
    /// </summary>
    public FlightEnd CutShort(GivenBack why)
    {
        if (Done)
        {
            return End;
        }

        _interrupted = why == GivenBack.Interrupted;
        _framesAtCut = _model.FramesKept;
        Ended(why switch
        {
            GivenBack.Stopped => FlightEnd.Stopped,
            GivenBack.Ended => Read() == FlightEnd.Taken ? FlightEnd.Taken : FlightEnd.Stopped,
            GivenBack.Interrupted when _model.FramesKept == _framesAtEnter => FlightEnd.Interrupted,
            _ => Read(),
        });
        return End;
    }

    /// <summary>
    /// For an end that waits on a later frame (<see cref="Undecided"/>), asked by the window at every whole frame: the
    /// end this frame settles, or null while it settles nothing. An interrupt's end waits for the first whole frame
    /// after the interrupt. Then a command's own screen is taken (M2); a question keeps it waiting, as asked; a frame
    /// that asks nothing and draws the row decides by <see cref="AfterAsked"/>: a bare row taken, a draft left on the
    /// row, which the window says once. The window ends the watch itself when it types onto the row.
    /// </summary>
    public FlightEnd? Decide()
    {
        if (!Undecided || End == FlightEnd.Interrupted && _model.FramesKept <= _framesAtCut)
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
    /// What a whole frame says of a message whose Enter went: taken for a message sent into a question, which it
    /// answered, and for a slash command whose own screen the frame draws after its Enter (M2 of the tenth review:
    /// /permissions and /tasks draw it in the row's place); asked when Claude Code asks something else; left on the
    /// row when the row shows a draft (any draft); taken when the row is bare or not drawn.
    /// </summary>
    private FlightEnd Read() =>
        _askedThen ? FlightEnd.Taken
        : _model.PromptPending ? (CommandScreen ? FlightEnd.Taken : FlightEnd.Asked)
        : _model.PromptDraft is { Length: > 0 } ? FlightEnd.LeftOnRow
        : FlightEnd.Taken;

    /// <summary>Whether the frame shows a screen drawn after the Enter of a slash command: the command's own.</summary>
    private bool CommandScreen => Text.StartsWith('/') && _model.PendingScreen is not null && _model.FramesKept > _framesAtEnter;

    private void Ended(FlightEnd end)
    {
        Done = true;
        End = end;
        Remark = end == FlightEnd.LeftOnRow ? _model.PromptRemark : null;
        _rowHoldsIt = end == FlightEnd.LeftOnRow && _model.PromptHolds(Text, hiddenAside: Own);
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

    /// <summary>
    /// What the window says, and the line it writes in the conversation, when its flight ended with a draft left on
    /// Claude Code's row (M-A; the ninth review, H2 and L3), with Claude Code's own line about it (<see cref="Remark"/>)
    /// when one stood. For a line an AI offered both start with it, whole: the advice that Enter in the empty field
    /// sends it never comes first (root rule 11). After an interrupt (M1 of the tenth review) the words never say
    /// Claude Code had not taken it: it may have kept it or put it back. <paramref name="fieldEmpty"/>: the advice to
    /// press Enter in the empty field is given as such only while the field is empty (L6: an interrupt can have put a
    /// second message back into it).
    /// </summary>
    public (string Said, string Line) DraftLeftWords(bool fieldEmpty)
    {
        var advice = fieldEmpty
            ? "Enter in the empty field sends it, the Send key menu can clear it"
            : "the Send key menu can clear it, and Enter sends it once the message field is empty";
        var claudes = Remark is null ? string.Empty : $". Claude Code says: {Remark}";
        if (_interrupted)
        {
            var what = !_rowHoldsIt ? "a draft" : Own ? "your message" : Named;
            return ($"{Lead}Claude's prompt row shows {what} after the interrupt: {advice}{claudes}",
                _rowHoldsIt
                    ? $"{Lead}After the interrupt Claude's prompt row shows {Named}: Claude Code may have kept it or put it back."
                    : $"{Lead}After the interrupt of {Named} Claude's prompt row shows a draft.");
        }

        return ($"{Lead}Claude's prompt row still shows a draft after {EnterOf}: {advice}{claudes}",
            $"{Lead}Claude Code had not taken {Named} yet when axClaude last looked: a draft is still on Claude's prompt row.");
    }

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
    /// asked is not at stake.
    /// </summary>
    public string? AtStake() =>
        End == FlightEnd.LeftOnRow && _model.PromptDraft is { Length: > 0 }
            ? (_interrupted ? "Claude's prompt row shows a draft after you interrupted a message you sent." : "Claude Code had not taken a message you sent when axClaude last looked.") + " If you close now, it is lost."
        : Undecided && _model.PromptPending
            ? "Claude Code asked something right after a message you sent, before axClaude saw it take the message. If you close now, it may be lost."
        : null;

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
/// frame); a check failed (the seventh review, L2). A message whose Enter went is never given back (the eighth review, M-A).
/// </summary>
public enum GivenBack { Asked, NotShown, NotBare, NotDrawn, Interrupted, Stopped, Ended, Failed }

/// <summary>
/// How the flight of a message whose Enter went ended (the ninth review of 2026-11-29, H1 and M2; the tenth, M1), read
/// off one whole frame: taken (the row bare or not drawn, the message answered a question it was sent into, a command
/// ended Claude Code or drew its own screen); left on the row (a draft there, nothing asked), which the window says
/// once; asked (Claude Code asks something), after which the window looks at the first frame that asks nothing;
/// interrupted (cut by the interrupt before a whole frame after its Enter), which the first whole frame after the
/// interrupt decides (<see cref="MessageFlight.Decide"/>); stopped (Claude stopped before it was seen taken), which the
/// window writes out. Never given back.
/// </summary>
public enum FlightEnd { Taken, LeftOnRow, Asked, Interrupted, Stopped }
