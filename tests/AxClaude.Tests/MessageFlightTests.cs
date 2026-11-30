using System.Text;
using System.Text.RegularExpressions;
using AxClaude.Core.Transcript;
using AxKit.Core.Pty;
using static AxClaude.Tests.TestHelpers;

namespace AxClaude.Tests;

/// <summary>
/// A message in flight (docs/axClaude/SPEC.md D33, "One message in flight"), run with the very checks the window wires
/// (<see cref="MessageFlight"/>) through the window's own queue (<see cref="WriteQueue"/>), over the recordings, as the
/// window meets them: each chunk at its recorded time and cut at random, a frame ending at the cursor shown again or
/// after 100 ms of quiet, the queue asked whenever its pump would come round, with the recorded clock (the seventh
/// review of 2026-11-27, L9). The rule of the eighth review (2026-11-28, M-A): once a message's Enter went, axClaude
/// never gives it back; a draft left on Claude Code's row is said, and the user decides.
/// </summary>
public sealed class MessageFlightTests
{
    /// <summary>
    /// Every message and slash command of each recording, played with the window's own frame rule (a frame ends at
    /// the cursor shown again or after 100 ms of quiet) and cut at random, is taken once its Enter went, and none is
    /// given back after it (the eighth review of 2026-11-28, M-A). The permissions and tasks-screen recordings draw
    /// the command's screen in place of the prompt row in the frame that takes the command, so that no frame shows
    /// the row bare: until that review the last frame before the screen, which still showed the command, gave it
    /// back, taken as it was, for a second run. The /clear recording draws no prompt row from 13448 ms to 16144 ms
    /// after the command's Enter (the seventh review, K1). <paramref name="enteredByTheRecording"/>: the messages
    /// whose Enter the recording's script sent 150 ms after the text, whatever the row showed, before the window's
    /// check had come round to the frame that showed the draft (clear's last message: the quiet frame from 16066 ms,
    /// the check at 16065 and 16165 ms, the recording's Enter at 16116 ms; long-message's two: the recording's Enter
    /// before any quiet). The recording took them, the window's own Enter never went, and they come back before their
    /// Enter, never after it. The window sends no Enter but its own, so it meets no such case. The ninth review of
    /// 2026-11-29 (L1): the replay ends at the recording's exit as the window's stop does, and no message leaves a
    /// draft on the row or gets its Enter again; pumped on for ten seconds past the exit, as until then, /exit left
    /// a draft in four of the eight runs, an outcome no window meets. The tenth review of 2026-11-29 (M2, L5): each
    /// flight's end is asserted by its name, in forty runs of each recording, with the window's watch of an end that
    /// waits on a later frame replayed at every frame's end (<see cref="MessageFlight.Decide"/>); the recording's end
    /// is Claude Code ending by itself, which decides from its final frame; /permissions and /tasks are taken once their
    /// own screen is drawn. Until that review /exit ended stopped, written out in every run, and /tasks was never
    /// decided by the recording's end (the probe of that review). The eleventh review of 2026-11-30 (M1 to M3): a frame
    /// counts as after the Enter only with output after it, a screen means taken only when it is the command's own
    /// (<c>ClaudeCodeTexts.CommandScreens</c>), and /exit, no longer taken at its Enter, is taken by Claude Code's own
    /// end and still writes no line, its Enter never sent again.
    /// </summary>
    [Theory]
    [InlineData("clear-claude2.1.319-240x50.vt", "clear.script", new[] { "Reply with the single word again." })]
    [InlineData("steering-claude2.1.278-240x50.vt", "steering.script", new string[0])]
    [InlineData("long-message-claude2.1.278-240x50.vt", "long-message.script", new[] { "Please reply", "Second message" })]
    [InlineData("permissions-claude2.1.327-240x50.vt", "permissions.script", new string[0])]
    [InlineData("tasks-screen-claude2.1.281-240x50.vt", "tasks-screen.script", new string[0])]
    public void Every_recorded_message_is_taken_and_none_given_back(string name, string script, string[] enteredByTheRecording)
    {
        var messages = Messages(script);
        Assert.NotEmpty(messages);
        for (var seed = 1; seed <= 40; seed++)
        {
            foreach (var (flight, outcome) in Fly(name, messages, seed))
            {
                if (enteredByTheRecording.Any(start => flight.Text.StartsWith(start, StringComparison.Ordinal)))
                {
                    Assert.False(flight.Entered, $"{Shown(flight.Text)}, seed {seed}: the window's Enter never went");
                    Assert.True(outcome.StartsWith("given back", StringComparison.Ordinal) && flight.Why == GivenBack.NotShown, $"{Shown(flight.Text)}, seed {seed}: {outcome}");
                    continue;
                }

                // Taken by its own frames, by name: no draft left, no question left undecided, no line written on the
                // exit, and no Enter sent again.
                Assert.True(outcome == "taken" && flight.Done && flight.End == FlightEnd.Taken, $"{Shown(flight.Text)}, seed {seed}: {outcome}, end {flight.End}");
                Assert.False(flight.EnteredAgain, $"{Shown(flight.Text)}, seed {seed}: its Enter was sent again");
            }
        }
    }

    /// <summary>
    /// K1 on the /clear recording itself: the command's flight reaches the three seconds' limit on a row not drawn and is
    /// taken there, at once, so that the next message is not held behind it.
    /// </summary>
    [Fact]
    public void The_clear_commands_row_not_drawn_at_the_limit_counts_as_taken()
    {
        var flights = Fly("clear-claude2.1.319-240x50.vt", ["/clear"], seed: 5);
        var (flight, outcome) = flights.Single();
        Assert.Equal("taken", outcome);
        Assert.True(flight.Entered && flight.Done);
    }

    private const string Hello = "Reply with the single word hello.";

    private static string Bare() => $"{Esc}[?25l{Esc}[2J{Esc}[Hclaude: Hi.\r\n\r\n${ClaudeCodeTexts.DraftSpace}{Esc}[?25h";

    private static string Held(string draft) => $"{Esc}[?25l{Esc}[2J{Esc}[Hclaude: Hi.\r\n\r\n${ClaudeCodeTexts.DraftSpace} {draft.Replace("\n", "\r\n")}{Esc}[?25h";

    private static string Gone() => $"{Esc}[?25l{Esc}[2J{Esc}[Hclaude: Hi.\r\n\r\n{Esc}[?25h";

    private static string Question() => $"{Esc}[?25l\r\nPermission Required: Create file\r\nalpha.txt\r\nDo you want to create alpha.txt?\r\n1. Yes\r\n2. No\r\nSelect with numbers [1-2]. Then Enter to submit or Escape to cancel:{Esc}[?25h";

    /// <summary>
    /// M-A (the eighth review of 2026-11-28): once a message's Enter went, its flight is never given back, on a screen
    /// drawn here (a row of 80 columns): at the three seconds' limit a row that still shows the message, or holds other
    /// text, or is not drawn, or is bare, ends the flight as taken, and so does a question drawn over the held draft.
    /// Until that review the row that still showed the message gave it back (K1), and so did a question drawn over it
    /// (K2): a guess, which a screen drawn in the row's place in one frame made wrong, and the message was sent twice.
    /// A draft still on the row at the limit, the message or any other, is left there (<see cref="FlightEnd.LeftOnRow"/>):
    /// the window says so once, and the user decides. A question drawn over it ends the flight as asked (the ninth
    /// review of 2026-11-29, M2): the window looks at the first frame that asks nothing (<see cref="MessageFlight.Decide"/>).
    /// </summary>
    [Fact]
    public void A_flight_whose_Enter_went_is_never_given_back()
    {
        (WriteCheck Check, FlightEnd End) Run(string after, bool questionNext)
        {
            var now = 0L;
            var model = new SessionModel(80, 20);
            Feed(model, Bare());
            var flight = new MessageFlight(model, Hello, () => null, () => now);
            Assert.Equal(WriteCheck.Goes, flight.First());
            Feed(model, Held(Hello));
            Assert.Equal(WriteCheck.Goes, flight.Enter());
            Feed(model, after);
            now = 1500;
            flight.Again();
            if (questionNext)
            {
                Feed(model, Question());
                Assert.True(model.PromptPending, "the question is read");
            }

            now = questionNext ? 1600 : 3000;
            var check = flight.Taken();
            Assert.True(flight.Done, "the flight is over");
            Assert.Null(flight.Remark);
            return (check, flight.End);
        }

        Assert.Equal((WriteCheck.Skip, FlightEnd.LeftOnRow), Run(Held(Hello), questionNext: false));
        Assert.Equal((WriteCheck.Skip, FlightEnd.LeftOnRow), Run(Held("something else"), questionNext: false));
        Assert.Equal((WriteCheck.Skip, FlightEnd.Taken), Run(Gone(), questionNext: false));
        Assert.Equal((WriteCheck.Skip, FlightEnd.Taken), Run(Bare(), questionNext: false));
        Assert.Equal((WriteCheck.Skip, FlightEnd.Asked), Run(Held(Hello), questionNext: true));
        Assert.Equal((WriteCheck.Skip, FlightEnd.Asked), Run(Bare(), questionNext: true));
    }

    /// <summary>
    /// M1 of the tenth review (2026-11-29), the probe's case: the interrupt comes after Claude Code drew the row bare
    /// but before that frame ended (no cursor brackets, so it ends after 100 ms of quiet). No whole frame has ended since
    /// the Enter, so the interrupt decides nothing yet; the first whole frame after it does, and the message was seen
    /// taken. Until that review the interrupt read the frame of the Enter itself and said the draft as left, which the
    /// take had already emptied (the reviewer's probe on 2bdd16ee: "end LeftOnRow; after the frame ends the row reads
    /// empty"). A whole frame after the interrupt that shows the draft leaves it on the row in words that never say
    /// Claude Code had not taken it (it may have put it back, FR-2.3a).
    /// </summary>
    [Fact]
    public void An_interrupt_decides_only_from_a_whole_frame_after_the_Enter()
    {
        var now = 0L;
        var model = new SessionModel(80, 20);
        Feed(model, Bare());
        var flight = new MessageFlight(model, Hello, () => null, () => now, own: true);
        Assert.Equal(WriteCheck.Goes, flight.First());
        Feed(model, Held(Hello));
        Assert.Equal(WriteCheck.Goes, flight.Enter());
        now += 50;
        Feed(model, $"{Esc}[2J{Esc}[Hclaude: Hi.\r\n\r\nyou: {Hello}\r\n\r\n${ClaudeCodeTexts.DraftSpace}");
        Assert.Equal(FlightEnd.Interrupted, flight.CutShort(GivenBack.Interrupted));
        Assert.True(flight.Undecided);
        Assert.Null(flight.Decide());
        // The last whole frame still shows the message: it may be lost (L5 of the thirteenth review of 2026-11-30).
        Assert.EndsWith("and axClaude had not yet seen anything drawn after the interrupt. If you close now, it may be lost.", flight.AtStake());
        // The take's frame ends after the interrupt, but its output came before it (the eleventh review of 2026-11-30,
        // M1): it decides nothing; the first frame with output after the interrupt does.
        model.EndFrame();
        Assert.Null(flight.Decide());
        Feed(model, Bare());
        Assert.Equal(FlightEnd.Taken, flight.Decide());
        Assert.False(flight.Undecided);
        Assert.True(flight.SeenTaken);
        Assert.Equal(Hello, flight.Restorable);

        // A whole frame after the interrupt still shows the message: left on the row, said without "had not taken".
        var held = new SessionModel(80, 20);
        Feed(held, Bare());
        var kept = new MessageFlight(held, Hello, () => null, () => now, own: true);
        Assert.Equal(WriteCheck.Goes, kept.First());
        Feed(held, Held(Hello));
        Assert.Equal(WriteCheck.Goes, kept.Enter());
        Assert.Equal(FlightEnd.Interrupted, kept.CutShort(GivenBack.Interrupted));
        held.EndFrame();
        Assert.Null(kept.Decide());
        Feed(held, Held(Hello));
        Assert.Equal(FlightEnd.LeftOnRow, kept.Decide());
        var (said, line) = kept.DraftLeftWords(fieldEmpty: true);
        Assert.Equal("Claude's prompt row last showed your message when axClaude looked after the interrupt: Enter in the empty field sends it, the Send key menu can empty the row", said);
        Assert.Equal($"After the Enter, Claude's prompt row showed \"{MessageFlight.FirstWords(Hello)}\" when axClaude looked after the interrupt.", line);
        Assert.DoesNotContain("had not taken", said + line, StringComparison.Ordinal);
        Assert.Equal("When axClaude last looked, Claude's prompt row showed a message you sent. If you close now, it is lost.", kept.AtStake());

        // A whole frame ended between the Enter and the interrupt: that frame decides at once.
        var seen = new SessionModel(80, 20);
        Feed(seen, Bare());
        var taken = new MessageFlight(seen, Hello, () => null, () => now, own: true);
        Assert.Equal(WriteCheck.Goes, taken.First());
        Feed(seen, Held(Hello));
        Assert.Equal(WriteCheck.Goes, taken.Enter());
        Feed(seen, Bare());
        Assert.Equal(FlightEnd.Taken, taken.CutShort(GivenBack.Interrupted));

        // A frame with output after the Enter shows the message at the interrupt: said as it showed before the key (the
        // twelfth review of 2026-11-30: no frame after the key has been seen yet).
        var (before, atCut, _) = Entered(Hello, own: true);
        Feed(before, Held(Hello));
        Assert.Equal(FlightEnd.LeftOnRow, atCut.CutShort(GivenBack.Interrupted));
        Assert.Equal("Claude's prompt row last showed your message before the interrupt: Enter in the empty field sends it, the Send key menu can empty the row", atCut.DraftLeftWords(fieldEmpty: true).Said);
        Assert.Equal($"After the Enter, Claude's prompt row last showed \"{MessageFlight.FirstWords(Hello)}\" before the interrupt.", atCut.DraftLeftWords(fieldEmpty: true).Line);
    }

    /// <summary>A flight whose Enter went on a row that showed it, with the clock to move.</summary>
    private static (SessionModel Model, MessageFlight Flight, Action<long> Set) Entered(string text, bool own = false, int columns = 80)
    {
        var now = 0L;
        var model = new SessionModel(columns, 20);
        Feed(model, Bare());
        var flight = new MessageFlight(model, text, () => null, () => now, own: own);
        Assert.Equal(WriteCheck.Goes, flight.First());
        Feed(model, Held(text));
        Assert.Equal(WriteCheck.Goes, flight.Enter());
        return (model, flight, value => now = value);
    }

    /// <summary>
    /// M1 of the eleventh review (2026-11-30), the probes P8 and P9: a frame counts as after the Enter only when it
    /// holds output taken after it. The echo's burst ended its frame at the cursor's brackets, the Enter's check read
    /// it, and the quiet timer of the same burst then ended a frame with no byte after the Enter. Until that review the
    /// interrupt counted that empty frame as a whole frame after the Enter and decided from it: the message's row, as
    /// it stood before the Enter, was said as a draft left (P8), and so was it when the take was drawn but its frame not
    /// yet ended (P9). Now neither decides, and the flight stays interrupted until a frame with output after the
    /// interrupt.
    /// </summary>
    [Fact]
    public void An_empty_quiet_frame_after_the_Enter_decides_nothing()
    {
        var (model, flight, _) = Entered(Hello, own: true);
        model.EndFrame();
        Assert.Equal(FlightEnd.Interrupted, flight.CutShort(GivenBack.Interrupted));
        model.EndFrame();
        Assert.Null(flight.Decide());

        var (taken, take, _) = Entered(Hello, own: true);
        taken.EndFrame();
        taken.Feed(Encoding.UTF8.GetBytes($"{Esc}[2J{Esc}[Hclaude: Hi.\r\n\r\nyou: {Hello}\r\n\r\n${ClaudeCodeTexts.DraftSpace}"));
        Assert.Equal(FlightEnd.Interrupted, take.CutShort(GivenBack.Interrupted));
        taken.EndFrame();
        Assert.Null(take.Decide());
        Assert.True(take.Undecided);
        Feed(taken, Bare());
        Assert.Equal(FlightEnd.Taken, take.Decide());

        // The limit, with no output at all after the Enter and the row bare in the last frame (which only output in
        // front of the Enter could have drawn): unseen, never taken, until a frame with output after the Enter.
        var now = 0L;
        var quiet = new SessionModel(80, 20);
        Feed(quiet, Bare());
        var unseen = new MessageFlight(quiet, Hello, () => null, () => now);
        Assert.Equal(WriteCheck.Goes, unseen.First());
        Feed(quiet, Held(Hello));
        quiet.Feed(Encoding.UTF8.GetBytes(Bare()[..^6]));
        Assert.Equal(WriteCheck.Goes, unseen.Enter());
        quiet.EndFrame();
        now = 3000;
        Assert.Equal(WriteCheck.Skip, unseen.Taken());
        Assert.Equal(FlightEnd.Unseen, unseen.End);
        Assert.True(unseen.Undecided);
        Assert.Null(unseen.Decide());
        Feed(quiet, Bare());
        Assert.Equal(FlightEnd.Taken, unseen.Decide());
    }

    /// <summary>
    /// M3 of the eleventh review (2026-11-30), the probe P2: only a command's own screen means it was taken
    /// (<see cref="ClaudeCodeTexts.CommandScreens"/>). Until that review any screen drawn after a slash command's Enter
    /// did: /compact under the Background screen of /tasks was taken, and the draft the screen left on the row when it
    /// went was never said. Any other screen is asked, as for a plain message, and so is a screen after a command the
    /// table does not hold.
    /// </summary>
    [Theory]
    [InlineData("/tasks", "background", FlightEnd.Taken)]
    [InlineData("/compact", "background", FlightEnd.Asked)]
    [InlineData("/permissions", "permissions", FlightEnd.Taken)]
    [InlineData("/tasks", "permissions", FlightEnd.Asked)]
    [InlineData("/model", "model", FlightEnd.Taken)]
    [InlineData("/MODEL", "model", FlightEnd.Taken)]
    [InlineData("/no-such-command", "background", FlightEnd.Asked)]
    [InlineData("Show the background", "background", FlightEnd.Asked)]
    public void Only_a_commands_own_screen_means_it_was_taken(string command, string screen, FlightEnd end)
    {
        var (model, flight, set) = Entered(command);
        Feed(model, screen switch
        {
            "background" => $"{Esc}[?25l{Esc}[2J{Esc}[HBackground\r\n↑/↓ to select · Enter to view · Esc to close{Esc}[?25h",
            "permissions" => $"{Esc}[?25l{Esc}[2J{Esc}[Hyou: /permissions\r\nPermissions  Recently blocked   Allow   Ask   Deny   Auto mode   Workspace\r\nClaude Code won't ask for these.\r\n1. Add a new rule…\r\n↓ to navigate · ←/→ to switch · / to search · Esc to close{Esc}[2;1H{Esc}[?25h",
            _ => $"{Esc}[?25l{Esc}[2J{Esc}[HSelect model\r\n1. Default (recommended)\r\n2. Opus\r\nSelect with numbers [1-2]. Then Enter to submit or Escape to cancel:{Esc}[?25h",
        });
        Assert.True(model.PromptPending, "the screen waits");
        set(200);
        Assert.Equal(WriteCheck.Skip, flight.Taken());
        Assert.Equal(end, flight.End);

        // The screen goes and the row still holds the command: a command not taken is said as a draft left.
        Feed(model, Held(command));
        Assert.Equal(end == FlightEnd.Asked ? (FlightEnd?)FlightEnd.LeftOnRow : null, flight.Decide());
    }

    /// <summary>
    /// M1 of the twelfth review (2026-11-30), the probe P2: the Send key menu's Ctrl+C decides at the key, from the
    /// last frame whatever its stamp, since the key clears the row. Until that review a cut with no frame after the
    /// Enter waited for a frame with output after the key, and Claude Code's answer to the dropped Enter, written
    /// before it read the key and fed after the cut, counted as after it: the words advised Enter for a row the key
    /// then cleared. Now the row's words say what it last showed before the key, with no advice to press Enter, and a
    /// bare row is never one seen taken (a row cleared by the user's own key). The eleventh review's probe P3 holds
    /// still: no frame is ended at the key, so a frame cut inside the take's drawing ("Repl") is never read.
    /// </summary>
    [Fact]
    public void The_Ctrl_C_of_the_Send_key_menu_decides_at_the_key_from_the_last_frame()
    {
        // P2: no frame after the Enter yet; Claude Code's remark for the dropped Enter is fed after the cut.
        var (model, flight, _) = Entered(Hello, own: true);
        Assert.Equal(FlightEnd.LeftOnRow, flight.CutShort(GivenBack.Cleared));
        Assert.False(flight.Undecided);
        var (said, line) = flight.DraftLeftWords(fieldEmpty: true);
        Assert.Equal("Claude's prompt row last showed your message before your Ctrl+C.", said);
        Assert.Equal($"After the Enter, Claude's prompt row last showed \"{MessageFlight.FirstWords(Hello)}\" before your Ctrl+C.", line);
        Assert.DoesNotContain("Enter in the empty field", said, StringComparison.Ordinal);
        Feed(model, $"{Esc}[?25l{Esc}[2J{Esc}[Hclaude: Hi.\r\n\r\n${ClaudeCodeTexts.DraftSpace} {Hello}\r\nRemoved 1 invisible character from your prompt · review and press Enter to send{Esc}[3;4H{Esc}[?25h");
        Assert.Null(flight.Decide());
        Assert.Equal(FlightEnd.LeftOnRow, flight.End);

        // The take drawn in part, not yet a frame's end: the last frame still shows the message, and that is what is said.
        var (taking, cut, _) = Entered(Hello, own: true);
        taking.Feed(Encoding.UTF8.GetBytes($"{Esc}[?25l{Esc}[2J{Esc}[Hclaude: Hi.\r\n\r\n${ClaudeCodeTexts.DraftSpace} Repl"));
        Assert.Equal(FlightEnd.LeftOnRow, cut.CutShort(GivenBack.Cleared));
        Assert.Contains("your message", cut.DraftLeftWords(fieldEmpty: true).Said, StringComparison.Ordinal);
        taking.EndFrame();
        Assert.Equal("Repl", taking.PromptDraft);
        Assert.Null(cut.Decide());

        // A frame with output after the Enter shows the row bare before the key: taken, never seen taken.
        var (bare, emptied, _) = Entered(Hello, own: true);
        Feed(bare, Bare());
        Assert.Equal(FlightEnd.Taken, emptied.CutShort(GivenBack.Cleared));
        Assert.False(emptied.SeenTaken, "a row the user's Ctrl+C clears is never one seen taken");
        Assert.Null(emptied.Restorable);

        // Other text on the row: a draft, never the message.
        var (other, draft, _) = Entered(Hello, own: true);
        Feed(other, Held("something else"));
        Assert.Equal(FlightEnd.LeftOnRow, draft.CutShort(GivenBack.Cleared));
        Assert.Equal("Claude's prompt row last showed a draft before your Ctrl+C.", draft.DraftLeftWords(fieldEmpty: true).Said);
        Assert.Equal($"After the Enter of \"{MessageFlight.FirstWords(Hello)}\", Claude's prompt row last showed a draft before your Ctrl+C.", draft.DraftLeftWords(fieldEmpty: true).Line);

        // The interrupt's Escape clears nothing: it waits for a frame with output after it, which counts as seen taken.
        var (escaped, interrupted, _) = Entered(Hello, own: true);
        escaped.Feed(Encoding.UTF8.GetBytes($"{Esc}[?25l{Esc}[1;1Hyou: {Hello}{Esc}[K"));
        Assert.Equal(FlightEnd.Interrupted, interrupted.CutShort(GivenBack.Interrupted));
        escaped.Feed(Encoding.UTF8.GetBytes($"{Esc}[3;1H${ClaudeCodeTexts.DraftSpace}{Esc}[K{Esc}[3;3H{Esc}[?25h"));
        Assert.Equal(FlightEnd.Taken, interrupted.Decide());
        Assert.True(interrupted.SeenTaken);
    }

    /// <summary>
    /// M2 of the twelfth review (2026-11-30), the probe P1: an Enter of the empty field pressed while an interrupted
    /// flight's end waits on a later frame (the window's mark) never goes, once that frame decides a draft on the row:
    /// it was pressed before the draft was said, and for a text with a hidden character it would be the second Enter
    /// that is never sent. Until that review only the flights in the queue counted as ahead of it, and the mark, no
    /// longer in the queue, did not: the Enter went after the draft was said.
    /// </summary>
    [Fact]
    public void An_empty_fields_Enter_pressed_before_an_interrupted_draft_was_said_never_goes()
    {
        var now = 0L;
        var model = new SessionModel(80, 20);
        Feed(model, Bare());
        var flight = new MessageFlight(model, "hello​world", () => null, () => now, own: true);
        Assert.Equal(WriteCheck.Goes, flight.First());
        Feed(model, Held("helloworld"));
        Assert.Equal(WriteCheck.Goes, flight.Enter());
        Assert.Equal(FlightEnd.Interrupted, flight.CutShort(GivenBack.Interrupted));
        MessageFlight? mark = flight;

        // The Enter pressed now queues (the mark is undecided), with the mark ahead of it.
        Assert.True(MessageFlight.EmptyEnterQueues(model, mark));
        var ahead = MessageFlight.AheadOfEmptyEnter([], mark);
        Assert.Equal(EmptyEnterTurn.Waits, MessageFlight.EmptyEnterAt(false, null, model, null, mark, ahead, 0));

        // A frame after the interrupt shows the draft: said, and the window's watch is over.
        Feed(model, Held("helloworld"));
        Assert.Equal(FlightEnd.LeftOnRow, flight.Decide());
        mark = null;
        Assert.Equal(EmptyEnterTurn.BeforeDraft, MessageFlight.EmptyEnterAt(false, null, model, null, mark, ahead, 120));

        // An Enter pressed after the draft was said sends it.
        Assert.Equal(EmptyEnterTurn.Goes, MessageFlight.EmptyEnterAt(false, null, model, null, mark, MessageFlight.AheadOfEmptyEnter([], mark), 0));
        // With no draft, nothing to send; behind a mark that stays undecided, said as undecided at the wait's end.
        var bare = new SessionModel(80, 20);
        Feed(bare, Bare());
        Assert.False(MessageFlight.EmptyEnterQueues(bare, null));
        Assert.Equal(EmptyEnterTurn.NothingToSend, MessageFlight.EmptyEnterAt(false, null, bare, null, null, [], 0));
        var (_, waiting, _) = Entered(Hello, own: true);
        Assert.Equal(FlightEnd.Interrupted, waiting.CutShort(GivenBack.Interrupted));
        Assert.Equal(EmptyEnterTurn.Undecided, MessageFlight.EmptyEnterAt(false, null, bare, null, waiting, [waiting], MessageFlight.WaitMs));
    }

    /// <summary>
    /// M3 of the twelfth review (2026-11-30): when no output comes after the interrupt within the wait, the last frame
    /// decides, as at the limit after an Enter: the draft is said in words that say it was shown before the interrupt
    /// and that axClaude saw nothing drawn after it, closing asks while it stands, and the empty field's Enter is no
    /// longer refused for good. Until that review such an end stayed undecided: nothing was said, closing did not ask,
    /// and every Enter of the empty field waited three seconds and was said as not sent.
    /// </summary>
    [Fact]
    public void No_output_after_the_interrupt_within_the_wait_decides_from_the_last_frame()
    {
        var (model, flight, set) = Entered(Hello, own: true);
        Assert.Equal(FlightEnd.Interrupted, flight.CutShort(GivenBack.Interrupted));
        model.EndFrame();
        set(MessageFlight.WaitMs - 1);
        Assert.Null(flight.Decide());
        Assert.Equal("When axClaude last looked, Claude's prompt row showed a message you sent, and axClaude had not yet seen anything drawn after the interrupt. If you close now, it may be lost.", flight.AtStake());
        set(MessageFlight.WaitMs);
        Assert.Equal(FlightEnd.LeftOnRow, flight.Decide());
        var (said, line) = flight.DraftLeftWords(fieldEmpty: true);
        Assert.Equal("Claude's prompt row last showed your message before the interrupt, and axClaude saw nothing drawn after it: Enter in the empty field sends it, the Send key menu can empty the row", said);
        Assert.Equal($"After the Enter, Claude's prompt row last showed \"{MessageFlight.FirstWords(Hello)}\" before the interrupt, and axClaude saw nothing drawn after it.", line);
        Assert.Equal("When axClaude last looked, Claude's prompt row showed a message you sent. If you close now, it is lost.", flight.AtStake());
        Assert.Equal(EmptyEnterTurn.Goes, MessageFlight.EmptyEnterAt(false, null, model, null, null, [], 0));
        Assert.False(flight.SeenTaken);

        // A frame with output after the Enter, ended after the cut, showing the row bare: taken at the wait's end, and
        // seen taken (the interrupt's Escape clears nothing).
        var (taken, take, setTaken) = Entered(Hello, own: true);
        taken.Feed(Encoding.UTF8.GetBytes(Bare()[..^6]));
        Assert.Equal(FlightEnd.Interrupted, take.CutShort(GivenBack.Interrupted));
        taken.EndFrame();
        setTaken(MessageFlight.WaitMs);
        Assert.Equal(FlightEnd.Taken, take.Decide());
        Assert.True(take.SeenTaken);

        // A question still asked at the wait's end keeps it waiting, as asked.
        var (asked, question, setAsked) = Entered(Hello, own: true);
        asked.Feed(Encoding.UTF8.GetBytes(Question()[..^6]));
        Assert.Equal(FlightEnd.Interrupted, question.CutShort(GivenBack.Interrupted));
        asked.EndFrame();
        setAsked(MessageFlight.WaitMs);
        Assert.Null(question.Decide());
        Assert.Equal(FlightEnd.Asked, question.End);
    }

    /// <summary>
    /// L1 of the twelfth review (2026-11-30), the probe P3: the Enter sent again reads the row only from a frame with
    /// output after the Enter, as Claude Code redraws after an Enter it drops. Until that review a frame from before
    /// the Enter, which still showed the message, sent the Enter again at a second and a half, though the take and a
    /// question were already drawn, their frame not yet ended.
    /// </summary>
    [Fact]
    public void The_Enter_again_reads_only_a_frame_with_output_after_the_Enter()
    {
        var (model, flight, set) = Entered(Hello);
        set(50);
        Assert.Equal(WriteCheck.NotYet, flight.Again());
        model.Feed(Encoding.UTF8.GetBytes($"{Esc}[?25l{Esc}[2J{Esc}[Hclaude: Hi.\r\n\r\nDo you want to create alpha.txt?\r\n1. Yes\r\n2. No\r\nSelect with numbers [1-2]. Then Enter to submit or Escape to cancel:"));
        set(MessageFlight.AgainMs);
        Assert.Equal(WriteCheck.Skip, flight.Again());
        Assert.False(flight.EnteredAgain);

        // Claude Code's redraw after a dropped Enter: the Enter goes again.
        var (dropped, again, setAgain) = Entered(Hello);
        Feed(dropped, Held(Hello));
        setAgain(MessageFlight.AgainMs);
        Assert.Equal(WriteCheck.Goes, again.Again());
    }

    /// <summary>
    /// L2 of the twelfth review (2026-11-30): Escape from the Send key menu is an interrupt as Ctrl+C is (it sets the
    /// window's flag of an interrupt, and cuts a flight whose Enter went as the interrupt does), and a message's first
    /// write waits while the end of an earlier flight is undecided, three seconds at most, then asks its own check; a
    /// message sent into a question does not wait.
    /// </summary>
    [Fact]
    public void A_first_write_waits_while_an_earlier_end_is_undecided()
    {
        Assert.True(MessageFlight.KeyInterrupts(ClaudeCodeKeys.Escape));
        Assert.True(MessageFlight.KeyInterrupts(ClaudeCodeKeys.CtrlC));
        Assert.False(MessageFlight.KeyInterrupts(ClaudeCodeKeys.CtrlD));
        var (model, earlier, set) = Entered(Hello, own: true);
        Assert.Equal(GivenBack.Interrupted, MessageFlight.CutByKey(ClaudeCodeKeys.Escape, [earlier]));
        Assert.Equal(GivenBack.Cleared, MessageFlight.CutByKey(ClaudeCodeKeys.CtrlC, [earlier]));
        Assert.Null(MessageFlight.CutByKey(ClaudeCodeKeys.Tab, [earlier]));
        Assert.Null(MessageFlight.CutByKey(ClaudeCodeKeys.CtrlC, []));
        Assert.Equal(FlightEnd.Interrupted, earlier.CutShort(GivenBack.Interrupted));

        // The row is bare in a frame from before the interrupt's answer: the next message waits for the earlier end.
        Feed(model, Bare());
        var now = 0L;
        set(0);
        var next = new MessageFlight(model, "second message", () => null, () => now, own: true, mark: () => earlier);
        Assert.Equal(WriteCheck.NotYet, next.First());
        now = MessageFlight.WaitMs - 1;
        Assert.Equal(WriteCheck.NotYet, next.First());
        now = MessageFlight.WaitMs;
        Assert.Equal(WriteCheck.Goes, next.First());

        // Decided meanwhile: it goes at once.
        var (decided, cut, _) = Entered(Hello, own: true);
        Assert.Equal(FlightEnd.Interrupted, cut.CutShort(GivenBack.Interrupted));
        Feed(decided, Bare());
        Assert.Equal(FlightEnd.Taken, cut.Decide());
        Assert.Equal(WriteCheck.Goes, new MessageFlight(decided, "second message", () => null, () => 0, own: true, mark: () => cut).First());
    }

    /// <summary>
    /// L4 of the twelfth review (2026-11-30): the decisions the window asked itself are Core's: which flights are cut
    /// and which given back, what the row may hold of one given back, what the row's emptying after an interrupt waits
    /// for and empties, and the words of a message given back, the user's Ctrl+C named as such, never as an interrupt.
    /// </summary>
    [Fact]
    public void The_decisions_the_window_asks_are_Cores()
    {
        var (model, entered, _) = Entered(Hello, own: true);
        var typed = new MessageFlight(model, "typed", () => null, () => 0, own: true);
        Assert.Equal(WriteCheck.NotYet, typed.First());
        var (cut, given) = MessageFlight.ByEnter([entered, typed]);
        Assert.Equal(new[] { entered }, cut);
        Assert.Equal(new[] { typed }, given);
        Assert.Null(MessageFlight.RowMayHold(given));
        var bareModel = new SessionModel(80, 20);
        Feed(bareModel, Bare());
        var onRow = new MessageFlight(bareModel, "typed", () => null, () => 0, own: true);
        Assert.Equal(WriteCheck.Goes, onRow.First());
        Assert.Equal("typed", MessageFlight.RowMayHold([onRow]));

        // The row's emptying after an interrupt waits for the interrupted flight while it is the mark and undecided,
        // then empties the row only of a message seen taken.
        Assert.Equal(FlightEnd.Interrupted, entered.CutShort(GivenBack.Interrupted));
        Assert.Same(entered, MessageFlight.ClearWaitsOn(null, interrupted: true, entered));
        Assert.Null(MessageFlight.ClearWaitsOn("given back", interrupted: true, entered));
        Assert.Null(MessageFlight.ClearWaitsOn(null, interrupted: false, entered));
        Assert.Equal(WriteCheck.NotYet, MessageFlight.ClearCheck(null, entered, entered, 0, messageGoes: true, model));
        Assert.Equal(WriteCheck.Over, MessageFlight.ClearCheck(null, entered, entered, 0, messageGoes: false, model));
        Assert.Equal(WriteCheck.Skip, MessageFlight.ClearCheck(null, entered, null, 0, messageGoes: true, model));
        Assert.Equal(WriteCheck.Goes, MessageFlight.ClearCheck(Hello, null, null, 0, messageGoes: true, model));

        var (ctrlC, _) = MessageFlight.GivenBackWords(GivenBack.Cleared, [typed], restored: true, "asked");
        Assert.Equal("Not sent: your Ctrl+C came before the Enter of your message. The message is back in the message field.", ctrlC);
        Assert.DoesNotContain("interrupted", ctrlC, StringComparison.Ordinal);
        Assert.Equal("Not sent: you interrupted before the Enter of your message. The message is back in the message field.", MessageFlight.GivenBackWords(GivenBack.Interrupted, [typed], restored: true, "asked").Line);
        Assert.Equal(("Not sent: Claude asked something while your message was being typed to it.", "asked; the one after it was not typed either"),
            (MessageFlight.GivenBackWords(GivenBack.Asked, [typed, typed], restored: false, "asked").Line.Split(" The ")[0], MessageFlight.GivenBackWords(GivenBack.Asked, [typed, typed], restored: false, "asked").Said));
    }

    /// <summary>
    /// The class check of the twelfth review (2026-11-30), "words true by construction": every sentence about what
    /// Claude Code's prompt row held, for every way a flight's end is decided, every kind of text (the user's own, an
    /// AI's offered line, a command axClaude typed) and a row that held the message or other text, says when axClaude
    /// looked, and no word about a flight names what Claude Code did with the message. The words are read from the
    /// one table in <see cref="MessageFlight"/>, and its source holds none of those words outside comments.
    /// </summary>
    [Fact]
    public void Every_word_about_the_row_says_when_axClaude_looked()
    {
        // "clear", "clears", "cleared": what the Send key menu's Ctrl+C did to the row is Claude Code's (L1 of the
        // thirteenth review of 2026-11-30: in a turn it may put the message back).
        string[] acts = ["taken", "took", " take", "kept", "keeps", "put back", "dropped", "clear", "clears", "cleared"];
        string[] when = ["when axClaude looked", "when axClaude last looked", "before your Ctrl+C", "before the interrupt"];
        var shown = $"{AxKit.Core.AiCaution.LineNotSent("Claude")}: {AxKit.Core.Mcp.McpOffer.Shown("! echo hi")}";
        var words = new List<string>();
        // L3 of the fourteenth review of 2026-11-30: the closing question's words are read while the end still waits
        // too, not only once it is decided.
        var readWhileWaiting = 0;
        void AddAtStake(MessageFlight flight)
        {
            if (flight.AtStake() is { } atStake)
            {
                Assert.Contains("When axClaude last looked", atStake, StringComparison.Ordinal);
                words.Add(atStake);
                readWhileWaiting++;
            }
        }


        foreach (var (text, own, line) in new[] { ("first message", true, (string?)null), ("! echo hi", false, shown), ("/feedback", false, null) })
        {
            foreach (var other in new[] { false, true })
            {
                foreach (var way in new[] { "limit", "interrupt", "at the interrupt", "late", "ctrl+c", "asked" })
                {
                    var now = 0L;
                    var model = new SessionModel(240, 20);
                    Feed(model, Bare());
                    var flight = new MessageFlight(model, text, () => null, () => now, own, line);
                    Assert.Equal(WriteCheck.Goes, flight.First());
                    Feed(model, Held(text));
                    Assert.Equal(WriteCheck.Goes, flight.Enter());
                    var row = Held(other ? "something else" : text);
                    switch (way)
                    {
                        case "limit":
                            Feed(model, row);
                            now = MessageFlight.WaitMs;
                            flight.Taken();
                            break;
                        case "interrupt":
                            flight.CutShort(GivenBack.Interrupted);
                            Feed(model, row);
                            AddAtStake(flight);
                            flight.Decide();
                            break;
                        case "at the interrupt":
                            Feed(model, row);
                            flight.CutShort(GivenBack.Interrupted);
                            break;
                        case "late":
                            if (other)
                            {
                                model.Feed(Encoding.UTF8.GetBytes(row[..^6]));
                            }

                            flight.CutShort(GivenBack.Interrupted);
                            model.EndFrame();
                            AddAtStake(flight);
                            now = MessageFlight.WaitMs;
                            AddAtStake(flight);
                            flight.Decide();
                            break;
                        case "ctrl+c":
                            Feed(model, row);
                            flight.CutShort(GivenBack.Cleared);
                            break;
                        default:
                            Feed(model, Question());
                            now = MessageFlight.WaitMs;
                            flight.Taken();
                            Assert.Contains("When axClaude last looked", flight.AtStake(), StringComparison.Ordinal);
                            words.Add(flight.AtStake()!);
                            Feed(model, row);
                            flight.Decide();
                            break;
                    }

                    Assert.True(flight.End == FlightEnd.LeftOnRow, $"{text}, {way}, other {other}: {flight.End}");
                    foreach (var fieldEmpty in new[] { true, false })
                    {
                        var (said, written) = flight.DraftLeftWords(fieldEmpty);
                        Assert.True(when.Any(said.Contains), $"said without when it looked: {said}");
                        Assert.True(when.Any(written.Contains), $"written without when it looked: {written}");
                        words.Add(said);
                        words.Add(written);
                    }

                    words.Add(flight.AtStake()!);
                    Assert.Contains("When axClaude last looked", flight.AtStake(), StringComparison.Ordinal);
                    words.Add(flight.StoppedLine());
                    words.Add(flight.UndecidedLine());
                    words.Add(flight.FailedWords().Said);
                    words.Add(flight.FailedWords().Line);
                    words.Add(MessageFlight.OnItsWay(flight));
                }
            }
        }

        words.Add(MessageFlight.OnItsWay(new MessageFlight(new SessionModel(80, 20), Hello, () => null, () => 0, own: true)));
        words.Add(MessageFlight.EmptyEnterUndecidedSaid);
        words.Add(MessageFlight.EmptyEnterBeforeDraftSaid);
        Assert.True(readWhileWaiting > 0, "no closing question was read while an end waited");

        // Messages given back, one and several, of every kind (M1 of the thirteenth review): own, offered, own; offered,
        // own, own; offered, own (L2 of the fourteenth).
        var given = new SessionModel(80, 20);
        MessageFlight OwnOne(string text) => new(given, text, () => null, () => 0, own: true);
        MessageFlight OfferedOne() => new(given, "! echo hi", () => null, () => 0, shown: shown);
        var givenBack = new List<string>();
        foreach (var why in Enum.GetValues<GivenBack>())
        {
            foreach (var (dropped, restored) in new (MessageFlight[], bool)[]
            {
                ([OwnOne(Hello)], true),
                ([OwnOne(Hello)], false),
                ([OwnOne("one"), OwnOne("two"), OwnOne("three")], true),
                ([OwnOne("one"), OfferedOne(), OwnOne("three")], true),
                ([OfferedOne(), OwnOne("two"), OwnOne("three")], true),
                ([OfferedOne(), OwnOne("two")], true),
                ([OfferedOne(), OwnOne("two"), OfferedOne()], true),
                ([OwnOne("one"), OfferedOne(), OwnOne("three")], false),
                ([OfferedOne()], false),
            })
            {
                var (line, said) = GivenBackWordsOf(why, dropped, restored);
                givenBack.Add(line);
                givenBack.Add(said);
            }

            words.Add(MessageFlight.GivenBackLog(why));
        }

        words.AddRange(givenBack);
        // L4 of the fourteenth review: a word of messages given back about what Claude Code's prompt row held says when
        // axClaude looked. Exempt, with the reason: "did not show" is said only once the whole wait for the row to show
        // the message is over, about that wait; "could not check" says nothing of what the row held.
        var rowWithoutWhen = givenBack
            .SelectMany(one => one.Split(". "))
            .Where(one => one.Contains("prompt row", StringComparison.Ordinal) && !when.Any(one.Contains))
            .Where(one => !one.Contains("prompt row did not show", StringComparison.Ordinal) && !one.Contains("could not check", StringComparison.Ordinal))
            .ToList();
        Assert.True(rowWithoutWhen.Count == 0, $"words about the row without when axClaude looked: {string.Join(" | ", rowWithoutWhen)}");

        // L3 of the fourteenth review: Enter sends the field as it stands, so no sentence that names several messages
        // back or counts those after the first also says Enter sends "it again".
        var counted = new Regex(@"messages are back|\d+ (messages (sent )?)?after it", RegexOptions.CultureInvariant);
        var again = givenBack
            .SelectMany(one => one.Split(". "))
            .Where(one => counted.IsMatch(one) && one.Contains("it again", StringComparison.Ordinal))
            .ToList();
        Assert.True(again.Count == 0, $"several messages and \"it again\" in one sentence: {string.Join(" | ", again)}");

        // The caution's own words (AiCaution) are the AI's line, not axClaude's about the row.
        var named = words.Select(one => one.Replace(shown, string.Empty, StringComparison.Ordinal).Replace("A" + shown[1..], string.Empty, StringComparison.Ordinal)).ToList();
        var acting = named.Where(one => acts.Any(act => one.Contains(act, StringComparison.OrdinalIgnoreCase))).ToList();
        Assert.True(acting.Count == 0, $"words that name what Claude Code did: {string.Join(" | ", acting)}");

        // The source: no string of MessageFlight holds such a word outside comments.
        var source = File.ReadAllLines(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxClaude.Core", "Transcript", "MessageFlight.cs"))
            .Select((text, index) => (Text: text.Trim(), Number: index + 1))
            .Where(line => !line.Text.StartsWith("//", StringComparison.Ordinal) && line.Text.Contains('"'))
            .Where(line => acts.Any(act => SourceTexts.StringLiterals(line.Text).Any(literal => literal.Contains(act, StringComparison.OrdinalIgnoreCase))))
            .Select(line => line.Number)
            .ToList();
        Assert.True(source.Count == 0, $"MessageFlight.cs lines whose strings name what Claude Code did: {string.Join(", ", source)}");
    }

    /// <summary>
    /// L1 of the eleventh review (2026-11-30), the probe P4: while an end waits on a later frame, the last frame may
    /// still show the message from before the interrupt. The empty field's Enter and the row emptied after an interrupt
    /// wait for the end (<see cref="MessageFlight.UndecidedWait"/>), three seconds at most, then write nothing; they go
    /// at once when nothing waits.
    /// </summary>
    [Fact]
    public void A_write_that_reads_the_row_waits_while_an_end_is_undecided()
    {
        var (model, flight, _) = Entered(Hello, own: true);
        Assert.Equal(FlightEnd.Interrupted, flight.CutShort(GivenBack.Interrupted));
        Assert.True(model.PromptHolds(Hello), "the last frame still shows the message from before the interrupt");
        Assert.Equal(WriteCheck.NotYet, MessageFlight.UndecidedWait(flight, 0));
        Assert.Equal(WriteCheck.NotYet, MessageFlight.UndecidedWait(flight, MessageFlight.WaitMs - 1));
        Assert.Equal(WriteCheck.Skip, MessageFlight.UndecidedWait(flight, MessageFlight.WaitMs));
        Assert.Equal(WriteCheck.Goes, MessageFlight.UndecidedWait(null, 0));
        Feed(model, Bare());
        Assert.Equal(FlightEnd.Taken, flight.Decide());
        Assert.Equal(WriteCheck.Goes, MessageFlight.UndecidedWait(flight, 0));
    }

    /// <summary>
    /// M5 and L4 of the eleventh review (2026-11-30), the probe P5: a row that holds other text than the message is
    /// said as a draft, never as the message not taken (until then "Claude Code had not taken" it, which no frame
    /// showed); the closing question names whose message it is, and a line an AI offered after the line itself; the
    /// sentence of a message still on its way is Core's.
    /// </summary>
    [Fact]
    public void A_draft_of_other_text_is_said_as_a_draft()
    {
        var (model, flight, set) = Entered(Hello, own: true);
        Feed(model, Held("something else entirely"));
        set(3000);
        Assert.Equal(WriteCheck.Skip, flight.Taken());
        Assert.Equal(FlightEnd.LeftOnRow, flight.End);
        var (said, line) = flight.DraftLeftWords(fieldEmpty: true);
        Assert.Equal("Claude's prompt row last showed a draft when axClaude looked after your Enter: Enter in the empty field sends it, the Send key menu can empty the row", said);
        Assert.Equal($"Claude's prompt row last showed a draft when axClaude looked after your Enter of \"{MessageFlight.FirstWords(Hello)}\".", line);
        Assert.Equal("When axClaude last looked, Claude's prompt row showed a draft after a message you sent. If you close now, it is lost.", flight.AtStake());
        Assert.DoesNotContain("had not taken", said + line + flight.AtStake(), StringComparison.Ordinal);

        var (_, held, setHeld) = Entered(Hello, own: true);
        setHeld(3000);
        held.Taken();
        Assert.Equal("When axClaude last looked, Claude's prompt row showed a message you sent. If you close now, it is lost.", held.AtStake());

        var (_, command, setCommand) = Entered("/feedback");
        setCommand(3000);
        command.Taken();
        Assert.Equal("When axClaude last looked, Claude's prompt row showed \"/feedback\", which axClaude sent. If you close now, it is lost.", command.AtStake());
        Assert.Equal("The command \"/feedback\" axClaude sent is still on its way to Claude: axClaude has not yet seen Claude's prompt row empty after its Enter. If you close now, it may be lost.", MessageFlight.OnItsWay(command));

        var shown = $"{AxKit.Core.AiCaution.LineNotSent("Claude")}: {AxKit.Core.Mcp.McpOffer.Shown("! gcloud auth login")}";
        var offered = LeftOnTheRow("! gcloud auth login", own: false, shown);
        Assert.StartsWith("A" + shown[1..] + ". When axClaude last looked, Claude's prompt row showed it.", offered.AtStake());
        Assert.StartsWith("A" + shown[1..] + ". It is still on its way to Claude", MessageFlight.OnItsWay(offered));

        var waiting = new MessageFlight(new SessionModel(80, 20), Hello, () => null, () => 0, own: true);
        Assert.Equal("A message you sent is still on its way to Claude: its Enter has not gone yet. If you close now, it is lost.", MessageFlight.OnItsWay(waiting));
    }

    /// <summary>
    /// FR-2.3a after the eleventh review (2026-11-30): only a message seen taken, a frame with output after its Enter
    /// showing the row bare, is one an interrupt may put back and the next message empties the row of. A command taken
    /// by its own screen, a message sent into a question and a row not drawn are none.
    /// </summary>
    [Fact]
    public void Only_a_message_seen_taken_may_be_emptied_from_the_row()
    {
        var (bare, seen, _) = Entered(Hello);
        Feed(bare, Bare());
        Assert.Equal(WriteCheck.Skip, seen.Taken());
        Assert.True(seen.SeenTaken);
        Assert.Equal(Hello, seen.Restorable);

        var (gone, notDrawn, set) = Entered(Hello);
        Feed(gone, Gone());
        set(3000);
        Assert.Equal(WriteCheck.Skip, notDrawn.Taken());
        Assert.Equal(FlightEnd.Taken, notDrawn.End);
        Assert.Null(notDrawn.Restorable);

        var (screen, command, _) = Entered("/tasks");
        Feed(screen, $"{Esc}[?25l{Esc}[2J{Esc}[HBackground\r\n↑/↓ to select · Enter to view · Esc to close{Esc}[?25h");
        Assert.Equal(WriteCheck.Skip, command.Taken());
        Assert.Equal(FlightEnd.Taken, command.End);
        Assert.Null(command.Restorable);
    }

    /// <summary>
    /// M2 of the tenth review (2026-11-29): a flight Claude Code plainly took is never written out on a stop. When
    /// Claude Code ends by itself its final frame decides: a bare row in a frame with output after the Enter is taken,
    /// anything else is written out, a row not drawn among them (the eleventh review of 2026-11-30, L2: until then a
    /// final frame with no row, a crash's, counted as taken). A stop of the window's writes it out whatever the frame
    /// shows. The eleventh review, M2: the command that ends Claude Code is no longer taken at its Enter, which a frame
    /// showed nothing of: it flies as any message (below), and counts as taken in Claude Code's own end alone.
    /// </summary>
    [Fact]
    public void A_flight_Claude_Code_plainly_took_is_never_written_out_on_a_stop()
    {
        var now = 0L;
        var model = new SessionModel(80, 20);
        Feed(model, Bare());
        var exit = new MessageFlight(model, "/exit", () => null, () => now);
        Assert.Equal(WriteCheck.Goes, exit.First());
        Feed(model, Held("/exit"));
        Assert.Equal(WriteCheck.Goes, exit.Enter());
        Assert.False(exit.Done);
        Assert.Equal(FlightEnd.Taken, exit.CutShort(GivenBack.Ended));
        Assert.False(exit.SeenTaken);
        Assert.True(ClaudeCodeTexts.EndsClaudeCode(" /quit "));
        Assert.False(ClaudeCodeTexts.EndsClaudeCode("/exit now"));

        // A stop of the window's writes /exit out as any message.
        var stopped = new SessionModel(80, 20);
        Feed(stopped, Bare());
        var cut = new MessageFlight(stopped, "/exit", () => null, () => now);
        Assert.Equal(WriteCheck.Goes, cut.First());
        Feed(stopped, Held("/exit"));
        Assert.Equal(WriteCheck.Goes, cut.Enter());
        Assert.Equal(FlightEnd.Stopped, cut.CutShort(GivenBack.Stopped));

        FlightEnd Ended(string final)
        {
            var at = new SessionModel(80, 20);
            Feed(at, Bare());
            var flight = new MessageFlight(at, Hello, () => null, () => now);
            Assert.Equal(WriteCheck.Goes, flight.First());
            Feed(at, Held(Hello));
            Assert.Equal(WriteCheck.Goes, flight.Enter());
            Feed(at, final);
            return flight.CutShort(GivenBack.Ended);
        }

        Assert.Equal(FlightEnd.Taken, Ended(Bare()));
        Assert.Equal(FlightEnd.Stopped, Ended(Gone()));
        Assert.Equal(FlightEnd.Stopped, Ended(Held(Hello)));
        Assert.Equal(FlightEnd.Stopped, Ended(Question()));
        // The probe's crash (P7): a final frame of an error and no row at all is written out.
        Assert.Equal(FlightEnd.Stopped, Ended($"{Esc}[?25l{Esc}[2J{Esc}[HError: something crashed\r\n    at foo (bar.js:1:1){Esc}[?25h"));

        // The probe's case (P1): Claude Code dropped the Enter of /exit. Until the eleventh review it was taken at its
        // Enter: no second Enter went, and no word said the draft left on the row. Now the Enter goes again while the
        // row still holds it, and the draft is said at the limit.
        var dropped = new SessionModel(80, 20);
        Feed(dropped, Bare());
        var again = new MessageFlight(dropped, "/exit", () => null, () => now);
        Assert.Equal(WriteCheck.Goes, again.First());
        Feed(dropped, Held("/exit"));
        Assert.Equal(WriteCheck.Goes, again.Enter());
        now = 1500;
        Feed(dropped, Held("/exit"));
        Assert.Equal(WriteCheck.Goes, again.Again());
        Assert.True(again.EnteredAgain);
        now = 3000;
        Assert.Equal(WriteCheck.Skip, again.Taken());
        Assert.Equal(FlightEnd.LeftOnRow, again.End);
        Assert.StartsWith("Claude's prompt row last showed it when axClaude looked after the Enter axClaude sent for \"/exit\"", again.DraftLeftWords(fieldEmpty: true).Said);
    }

    /// <summary>
    /// L2 of the tenth review (2026-11-29): an end that waits on a later frame puts no message at stake while no row is
    /// drawn and nothing is asked, and the closing question says only what the frames showed.
    /// </summary>
    [Fact]
    public void An_undecided_end_with_no_row_and_nothing_asked_is_not_at_stake()
    {
        var now = 0L;
        var model = new SessionModel(80, 20);
        Feed(model, Bare());
        var flight = new MessageFlight(model, Hello, () => null, () => now, own: true);
        Assert.Equal(WriteCheck.Goes, flight.First());
        Feed(model, Held(Hello));
        Assert.Equal(WriteCheck.Goes, flight.Enter());
        Feed(model, Question());
        Assert.Equal(FlightEnd.Asked, flight.CutShort(GivenBack.Interrupted));
        Assert.Equal("When axClaude last looked, Claude Code asked something, and axClaude had not seen its prompt row empty after a message you sent. If you close now, it may be lost.", flight.AtStake());
        Feed(model, Gone());
        Assert.Null(flight.Decide());
        Assert.True(flight.Undecided);
        Assert.Null(flight.AtStake());
    }

    /// <summary>
    /// M1 of the thirteenth review (2026-11-30), the probe P4: the words of messages given back count what was given
    /// back. Until that review the said words named "the one after it" for any number after the first, "your message"
    /// when two of the user's own were back behind an offered line, and the line counted an offered line among those in
    /// the field (own, offered, own: "the 2 messages ... are in the field after it").
    /// </summary>
    /// <remarks>
    /// The fourteenth review of 2026-11-30 (M1, L2, L3, L5), over a row that held other text, one that did not show
    /// the message and the interrupt: "Enter sends it again" only when one message is back and it is the first; several
    /// of the user's messages stand in the field one after another and Enter sends the field as one message; a line an
    /// AI offered first, the user's message after it is named once ("your message after the line"), never again as "the
    /// one after it"; with the field holding other text the user's own texts are "here" and an AI's line only "not put
    /// into the field".
    /// </remarks>
    [Theory]
    [InlineData(GivenBack.NotBare)]
    [InlineData(GivenBack.NotShown)]
    [InlineData(GivenBack.Interrupted)]
    public void Given_back_words_count_what_was_given_back(GivenBack why)
    {
        var model = new SessionModel(80, 20);
        MessageFlight Own(string text) => new(model, text, () => null, () => 0, own: true);
        MessageFlight Offered() => new(model, "! echo hi", () => null, () => 0, shown: "Offered line");
        (string Line, string Said) Words(MessageFlight[] dropped, bool restored) => GivenBackWordsOf(why, dropped, restored);
        string Cause(string what) => why switch
        {
            GivenBack.NotBare => $"Not sent: Claude's prompt row held other text when axClaude looked before typing {what}, so it was not typed. The Send key menu can empty the row.",
            GivenBack.NotShown => $"Not sent yet: Claude's prompt row did not show {what}, so its Enter was not sent.",
            _ => $"Not sent: you interrupted before the Enter of {what}.",
        };
        var head = why switch
        {
            GivenBack.NotBare => "Not sent: Claude's prompt row held other text when axClaude looked",
            GivenBack.NotShown => "Not sent yet",
            _ => "Not sent",
        };
        var notBack = why switch
        {
            GivenBack.NotShown => "Not sent yet: Claude's prompt row did not show it",
            _ => head,
        };
        string Advice(string words) => why == GivenBack.NotShown ? $" {words}." : string.Empty;
        string Said(string words) => why == GivenBack.NotShown ? $"; {words}" : string.Empty;
        string Back(string words) => why == GivenBack.NotBare ? $"{head}; {words}" : $"{head}: {words}";
        const string AsOne = "Enter sends the field as one message, or edit it first";

        var one = Words([Own("one")], restored: true);
        Assert.Equal(Cause("your message") + " The message is back in the message field." + Advice("Enter sends it again"), one.Line);
        Assert.Equal(Back("the message is back in the message field") + Said("Enter sends it again"), one.Said);

        var three = Words([Own("one"), Own("two"), Own("three")], restored: true);
        Assert.Equal(Cause("your message") + " The message is back in the message field. The 2 messages sent after it were not typed either and are in the field after it." + Advice(AsOne), three.Line);
        Assert.Equal(Back("your 3 messages are back in the message field, one after another") + Said(AsOne), three.Said);

        var mixed = Words([Own("one"), Offered(), Own("three")], restored: true);
        Assert.Equal(Cause("your message") + " The message is back in the message field. The 2 messages sent after it were not typed either; 1 of them is in the field after it." + Advice(AsOne) + " Not put into the field: Offered line.", mixed.Line);
        Assert.Equal(Back("your 2 messages are back in the message field, one after another") + Said(AsOne) + "; one more was not typed either", mixed.Said);

        var offeredFirst = Words([Offered(), Own("two"), Own("three")], restored: true);
        Assert.Equal(Cause("the line") + " Your 2 messages sent after it were not typed either and are back in the message field, one after another." + Advice(AsOne) + " Not put into the field: Offered line.", offeredFirst.Line);
        Assert.Equal(Back("your 2 messages after the line were not typed and are back in the message field, one after another") + Said(AsOne), offeredFirst.Said);

        // Two (scripts 71 and 75): the one after it, in the field only when it is the user's own, and named once.
        var two = Words([Own("one"), Offered()], restored: true);
        Assert.Equal(Cause("your message") + " The message is back in the message field." + Advice("Enter sends it again") + " The message sent after it was not typed either. Not put into the field: Offered line.", two.Line);
        Assert.Equal(Back("the message is back in the message field") + Said("Enter sends it again") + "; the one after it was not typed either", two.Said);
        var lineFirst = Words([Offered(), Own("two")], restored: true);
        Assert.Equal(Cause("the line") + " Your message sent after it was not typed either and is back in the message field." + Advice("Enter sends it") + " Not put into the field: Offered line.", lineFirst.Line);
        Assert.Equal(Back("your message after the line was not typed and is back in the message field") + Said("Enter sends it"), lineFirst.Said);
        var lineOwnLine = Words([Offered(), Own("two"), Offered()], restored: true);
        Assert.Equal(Cause("the line") + " The 2 messages sent after it were not typed either; 1 of them is back in the message field." + Advice("Enter sends it") + " Not put into the field: Offered line / Offered line.", lineOwnLine.Line);
        Assert.Equal(Back("your message after the line was not typed and is back in the message field") + Said("Enter sends it") + "; one more was not typed either", lineOwnLine.Said);

        // None back in the field: every text is written out, and none is said to be in the field; the user's own are
        // "here", an AI's line only "not put into the field" (L5).
        var none = Words([Own("one"), Own("two"), Own("three")], restored: false);
        Assert.Equal(Cause("your message") + " The 2 messages sent after it were not typed either. The message field held other text, so they are here: one / two / three.", none.Line);
        Assert.Equal($"{notBack}; the 2 after it were not typed either", none.Said);
        var noneMixed = Words([Own("one"), Offered(), Own("three")], restored: false);
        Assert.Equal(["one", "Offered line", "three"], MessageFlight.NotIntoField([Own("one"), Offered(), Own("three")], restored: false));
        Assert.Equal(["Offered line"], MessageFlight.NotIntoField([Own("one"), Offered(), Own("three")], restored: true));
        Assert.Equal(Cause("your message") + " The 2 messages sent after it were not typed either. The message field held other text, so they are here: one / three. Not put into the field: Offered line.", noneMixed.Line);
        var noneLineFirst = Words([Offered(), Own("two")], restored: false);
        Assert.Equal(Cause("the line") + " The message sent after it was not typed either. The message field held other text, so it is here: two. Not put into the field: Offered line.", noneLineFirst.Line);
        Assert.Equal($"{notBack}; the one after it was not typed either", noneLineFirst.Said);
    }

    /// <summary>
    /// M1 of the fourteenth review of 2026-11-30, the probe's two outputs: Enter in the field sends what the field
    /// holds. Until that review three messages back were followed by "Enter sends it again", which sent the three as one
    /// message, and a message back behind a line an AI offered (never sent, so not "again") was counted twice.
    /// </summary>
    [Fact]
    public void The_Enter_advice_says_what_Enter_will_do()
    {
        var model = new SessionModel(80, 20);
        MessageFlight Own(string text) => new(model, text, () => null, () => 0, own: true);
        var three = GivenBackWordsOf(GivenBack.NotShown, [Own("one"), Own("two"), Own("three")], restored: true);
        Assert.Equal("Not sent yet: Claude's prompt row did not show your message, so its Enter was not sent. The message is back in the message field. The 2 messages sent after it were not typed either and are in the field after it. Enter sends the field as one message, or edit it first.", three.Line);
        Assert.Equal("Not sent yet: your 3 messages are back in the message field, one after another; Enter sends the field as one message, or edit it first", three.Said);

        var lineFirst = GivenBackWordsOf(GivenBack.NotShown, [new(model, "! echo hi", () => null, () => 0, shown: "Offered line"), Own("two")], restored: true);
        Assert.Equal("Not sent yet: Claude's prompt row did not show the line, so its Enter was not sent. Your message sent after it was not typed either and is back in the message field. Enter sends it. Not put into the field: Offered line.", lineFirst.Line);
        Assert.Equal("Not sent yet: your message after the line was not typed and is back in the message field; Enter sends it", lineFirst.Said);
    }

    /// <summary>The words of messages given back, with "asked" for what the window says when Claude asked meanwhile.</summary>
    private static (string Line, string Said) GivenBackWordsOf(GivenBack why, MessageFlight[] dropped, bool restored) =>
        MessageFlight.GivenBackWords(why, dropped, restored, "asked");

    /// <summary>
    /// L1 of the thirteenth review (2026-11-30), the probe P1: the words at the Send key menu's Ctrl+C say only what the
    /// row last showed before the key. In a turn Claude Code answers Ctrl+C as an interrupt and may put the message
    /// back on the row; until that review the words said the key "clears the row", which the next frame then belied.
    /// </summary>
    [Fact]
    public void The_Ctrl_C_words_say_only_what_the_row_last_showed()
    {
        var (model, flight, _) = Entered(Hello, own: true);
        Assert.Equal(FlightEnd.LeftOnRow, flight.CutShort(GivenBack.Cleared));
        var (said, line) = flight.DraftLeftWords(fieldEmpty: true);
        Assert.Equal("Claude's prompt row last showed your message before your Ctrl+C.", said);
        Assert.Equal($"After the Enter, Claude's prompt row last showed \"{MessageFlight.FirstWords(Hello)}\" before your Ctrl+C.", line);
        Assert.DoesNotContain("clear", said + line, StringComparison.OrdinalIgnoreCase);

        // The message put back on the row after the key: nothing said is belied, and nothing more is decided.
        Feed(model, Held(Hello));
        Assert.Null(flight.Decide());
        Assert.True(model.PromptHolds(Hello));
    }

    /// <summary>
    /// L2 of the thirteenth review (2026-11-30), the probe P3: the conversation's line for a draft found by a frame
    /// after the interrupt names the Enter first, as the other rows of the table do. Until that review it ended "when
    /// axClaude looked after the interrupt of \"…\"", as if the interrupt were the message's.
    /// </summary>
    [Fact]
    public void The_line_after_an_interrupt_names_the_Enter_first()
    {
        var (model, flight, _) = Entered(Hello, own: true);
        Assert.Equal(FlightEnd.Interrupted, flight.CutShort(GivenBack.Interrupted));
        Feed(model, Held("something else"));
        Assert.Equal(FlightEnd.LeftOnRow, flight.Decide());
        Assert.Equal($"After the Enter of \"{MessageFlight.FirstWords(Hello)}\", Claude's prompt row showed a draft when axClaude looked after the interrupt.", flight.DraftLeftWords(fieldEmpty: true).Line);

        var shown = $"{AxKit.Core.AiCaution.LineNotSent("Claude")}: {AxKit.Core.Mcp.McpOffer.Shown("! echo hi")}";
        var now = 0L;
        var offeredModel = new SessionModel(240, 20);
        Feed(offeredModel, Bare());
        var offered = new MessageFlight(offeredModel, "! echo hi", () => null, () => now, shown: shown);
        Assert.Equal(WriteCheck.Goes, offered.First());
        Feed(offeredModel, Held("! echo hi"));
        Assert.Equal(WriteCheck.Goes, offered.Enter());
        Assert.Equal(FlightEnd.Interrupted, offered.CutShort(GivenBack.Interrupted));
        Feed(offeredModel, Held("something else"));
        Assert.Equal(FlightEnd.LeftOnRow, offered.Decide());
        Assert.Equal($"A{shown[1..]}. After the Enter of the line, Claude's prompt row showed a draft when axClaude looked after the interrupt.", offered.DraftLeftWords(fieldEmpty: true).Line);
    }

    /// <summary>
    /// L4 of the thirteenth review (2026-11-30), the probe P5: a message sent into a question, which it answers, is
    /// taken when the interrupt cuts it, whatever frame came after its Enter. Until that review, cut before a frame with
    /// output after its Enter, it was interrupted: it became the window's mark in place of an earlier flight still
    /// undecided, and a later frame said a draft from before the question, not its own, as left after it.
    /// </summary>
    [Fact]
    public void A_message_into_a_question_is_taken_at_the_interrupt()
    {
        var now = 0L;
        var model = new SessionModel(240, 20);
        Feed(model, Question());
        Assert.True(model.PromptPending);
        var flight = new MessageFlight(model, "2", () => "q", () => now, own: true);
        Assert.Equal(WriteCheck.Goes, flight.First());
        Assert.Equal(WriteCheck.Goes, flight.Enter());
        Assert.Equal(FlightEnd.Taken, flight.CutShort(GivenBack.Interrupted));
        Assert.False(flight.Undecided);
        Assert.False(flight.SeenTaken);
        Assert.Null(flight.Restorable);
        Feed(model, Held("an earlier draft"));
        Assert.Null(flight.Decide());
        Assert.Null(flight.AtStake());
    }

    /// <summary>
    /// L5 of the thirteenth review (2026-11-30): an interrupted end still undecided, the last frame from before
    /// anything drawn after the interrupt showing a draft, puts the message at stake: closing says it may be lost.
    /// Until that review the closing question said nothing of it.
    /// </summary>
    [Fact]
    public void An_undecided_interrupted_end_over_a_draft_may_be_lost()
    {
        var (model, flight, _) = Entered(Hello, own: true);
        Assert.Equal(FlightEnd.Interrupted, flight.CutShort(GivenBack.Interrupted));
        Assert.True(flight.Undecided);
        Assert.Equal("When axClaude last looked, Claude's prompt row showed a message you sent, and axClaude had not yet seen anything drawn after the interrupt. If you close now, it may be lost.", flight.AtStake());

        var (other, draft, _) = Entered(Hello, own: true);
        other.Feed(Encoding.UTF8.GetBytes(Held("something else")[..^6]));
        Assert.Equal(FlightEnd.Interrupted, draft.CutShort(GivenBack.Interrupted));
        other.EndFrame();
        Assert.Null(draft.Decide());
        Assert.Equal("When axClaude last looked, Claude's prompt row showed a draft after a message you sent, and axClaude had not yet seen anything drawn after the interrupt. If you close now, it may be lost.", draft.AtStake());

        // No draft on the row: nothing at stake, as before.
        var (bare, gone, _) = Entered(Hello, own: true);
        bare.Feed(Encoding.UTF8.GetBytes(Bare()[..^6]));
        Assert.Equal(FlightEnd.Interrupted, gone.CutShort(GivenBack.Interrupted));
        bare.EndFrame();
        Assert.Null(gone.Decide());
        Assert.Null(gone.AtStake());
    }

    /// <summary>
    /// L1 of the tenth review (2026-11-29), the probe's case: an Enter of the empty field pressed while the message's
    /// draft stood on the row (the window's own check let it queue) is dropped once that flight ends with the draft left
    /// on the row: for a text with a hidden character it would be the second Enter K4 never sends.
    /// </summary>
    [Fact]
    public void An_empty_fields_Enter_behind_a_draft_left_on_the_row_is_dropped()
    {
        var now = 0L;
        var model = new SessionModel(80, 20);
        Feed(model, Bare());
        var flight = new MessageFlight(model, "hello​world", () => null, () => now, own: true);
        Assert.Equal(WriteCheck.Goes, flight.First());
        Feed(model, Held("helloworld"));
        var ahead = new[] { flight };
        Assert.False(MessageFlight.DropsEmptyEnter(ahead));
        Assert.Equal(WriteCheck.Goes, flight.Enter());
        now += 50;
        Assert.Equal(WriteCheck.Skip, flight.Again());
        now += 3000;
        Assert.Equal(WriteCheck.Skip, flight.Taken());
        Assert.Equal(FlightEnd.LeftOnRow, flight.End);
        Assert.True(MessageFlight.DropsEmptyEnter(ahead));
        Assert.Equal("Your Enter in the empty field was not sent", MessageFlight.EmptyEntersLost(1));
        Assert.Equal("Your 2 Enters in the empty field were not sent", MessageFlight.EmptyEntersLost(2));
    }

    /// <summary>
    /// M2 (the ninth review of 2026-11-29): after a flight that ended because Claude Code asked, the first whole frame
    /// that asks nothing and draws the row decides: a bare row ends the watch silently (/permissions, /tasks), a draft
    /// is left on the row and said once; while it still asks, or draws no row, the window looks again. Until then a
    /// draft under a question was never said.
    /// </summary>
    [Theory]
    [InlineData(true, "", null)]
    [InlineData(true, "draft", null)]
    [InlineData(false, null, null)]
    [InlineData(false, "", FlightEnd.Taken)]
    [InlineData(false, "draft", FlightEnd.LeftOnRow)]
    public void After_a_question_the_first_frame_that_asks_nothing_decides(bool asks, string? draft, FlightEnd? end)
    {
        Assert.Equal(end, MessageFlight.AfterAsked(asks, draft));
    }

    /// <summary>
    /// H1 (the ninth review of 2026-11-29): a flight whose Enter went and that the queue dropped before Claude Code was
    /// seen taking it is decided at once from the last whole frame, never given back: the interrupt and a check that
    /// failed read the row (a draft left on it, a question, or a bare row, taken); a stop writes it out whatever the
    /// row shows. Until then the flight was only removed, and a draft on the row was cleared by the next message after
    /// an interrupt, or lost on a restart, silently.
    /// </summary>
    [Theory]
    [InlineData(GivenBack.Interrupted, "draft", FlightEnd.LeftOnRow)]
    [InlineData(GivenBack.Interrupted, "bare", FlightEnd.Taken)]
    [InlineData(GivenBack.Interrupted, "question", FlightEnd.Asked)]
    [InlineData(GivenBack.Cleared, "draft", FlightEnd.LeftOnRow)]
    [InlineData(GivenBack.Cleared, "bare", FlightEnd.Taken)]
    [InlineData(GivenBack.Cleared, "question", FlightEnd.Asked)]
    [InlineData(GivenBack.Failed, "draft", FlightEnd.LeftOnRow)]
    [InlineData(GivenBack.Failed, "bare", FlightEnd.Taken)]
    [InlineData(GivenBack.Failed, "question", FlightEnd.Asked)]
    [InlineData(GivenBack.Stopped, "draft", FlightEnd.Stopped)]
    [InlineData(GivenBack.Stopped, "bare", FlightEnd.Stopped)]
    [InlineData(GivenBack.Stopped, "question", FlightEnd.Stopped)]
    [InlineData(GivenBack.Ended, "draft", FlightEnd.Stopped)]
    [InlineData(GivenBack.Ended, "bare", FlightEnd.Taken)]
    [InlineData(GivenBack.Ended, "question", FlightEnd.Stopped)]
    public void A_flight_cut_short_after_its_Enter_is_decided_from_the_last_frame(GivenBack why, string frame, FlightEnd end)
    {
        var now = 0L;
        var model = new SessionModel(80, 20);
        Feed(model, Bare());
        var flight = new MessageFlight(model, Hello, () => null, () => now);
        Assert.Equal(WriteCheck.Goes, flight.First());
        Feed(model, Held(Hello));
        Assert.Equal(WriteCheck.Goes, flight.Enter());
        Feed(model, frame switch { "draft" => Held(Hello), "bare" => Bare(), _ => Held(Hello) });
        if (frame == "question")
        {
            Feed(model, Question());
        }

        Assert.False(flight.Done);
        Assert.Equal(end, flight.CutShort(why));
        Assert.True(flight.Done);
        Assert.Equal(end == FlightEnd.Asked, flight.Undecided);
        // A flight already over keeps its end.
        Assert.Equal(end, flight.CutShort(GivenBack.Stopped));
    }

    /// <summary>
    /// H2 and L3 (the ninth review of 2026-11-29): a draft left after the Enter of a line an AI offered is said and
    /// written as that line, the AI caution's words first and the line as the question showed it, for both offered
    /// paths (an offered command's ! line, the /feedback line of a concern; their <c>shown</c> is pinned by
    /// <c>WindowLastResortTests</c>); the advice that Enter in the empty field sends it never comes first. The user's
    /// own message is named in the conversation by its first words. A stop writes the message out whole, never as not
    /// sent. The tenth review of 2026-11-29: a check that failed after the Enter names an offered line as it was shown,
    /// the caution first (H1); whose Enter it was comes from one table (L6: "your Enter" only for the user's own
    /// message, never for the window's /feedback or a menu's command); the advice to press Enter in the empty field
    /// only while the field is empty (L6).
    /// </summary>
    [Theory]
    [InlineData("! gcloud auth login")]
    [InlineData("/feedback Concern about a command Claude offered me to run myself")]
    public void A_draft_left_of_a_line_an_AI_offered_is_said_as_that_line(string line)
    {
        var shown = $"{AxKit.Core.AiCaution.LineNotSent("Claude")}: {AxKit.Core.Mcp.McpOffer.Shown(line)}";
        var offered = LeftOnTheRow(line, own: false, shown);
        var (said, written) = offered.DraftLeftWords(fieldEmpty: true);
        var caution = "A" + shown[1..];
        Assert.StartsWith(caution + ".", said);
        Assert.StartsWith(caution + ".", written);
        Assert.Contains("Enter in the empty field sends it", said);
        Assert.Contains(AxKit.Core.Mcp.McpOffer.Shown(line), written);
        Assert.StartsWith(caution, offered.StoppedLine()[(offered.StoppedLine().IndexOf(": ", StringComparison.Ordinal) + 2)..]);
        var (failedSaid, failedLine) = offered.FailedWords();
        Assert.StartsWith(caution + ".", failedLine);
        Assert.DoesNotContain("your Enter", failedSaid + failedLine, StringComparison.Ordinal);
        Assert.Contains(caution, offered.UndecidedLine());

        var own = LeftOnTheRow("Please reply with the single word hello, nothing else", own: true, shown: null);
        var (ownSaid, ownWritten) = own.DraftLeftWords(fieldEmpty: true);
        Assert.Equal("Claude's prompt row last showed your message when axClaude looked after your Enter: Enter in the empty field sends it, the Send key menu can empty the row", ownSaid);
        Assert.Equal("Claude's prompt row last showed \"Please reply with the single word...\" when axClaude looked after its Enter.", ownWritten);
        Assert.Equal("Claude's prompt row last showed your message when axClaude looked after your Enter: the Send key menu can empty the row, and Enter sends it once the message field is empty", own.DraftLeftWords(fieldEmpty: false).Said);
        Assert.Equal(("An error in axClaude after your Enter, in its log", "axClaude could not check Claude's prompt row after your Enter of \"Please reply with the single word...\", an error that is in its log."), own.FailedWords());

        var window = LeftOnTheRow("/feedback", own: false, shown: null);
        Assert.StartsWith("Claude's prompt row last showed it when axClaude looked after the Enter axClaude sent for \"/feedback\":", window.DraftLeftWords(fieldEmpty: true).Said);
        Assert.DoesNotContain("your Enter", window.FailedWords().Said + window.FailedWords().Line, StringComparison.Ordinal);

        var lines = LeftOnTheRow("first\nsecond", own: true, shown: null);
        Assert.DoesNotContain("not sent", lines.StoppedLine(), StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith("first / second.", lines.StoppedLine());
        Assert.EndsWith("first / second.", lines.UndecidedLine());
        Assert.Equal("Two lines...", MessageFlight.FirstWords("Two lines\nhere"));
        Assert.Equal("a‹U+200B›b", MessageFlight.FirstWords("a​b"));
    }

    /// <summary>A flight whose Enter went and that ended at the limit with its text still on the row.</summary>
    private static MessageFlight LeftOnTheRow(string text, bool own, string? shown)
    {
        var now = 0L;
        var model = new SessionModel(240, 20);
        Feed(model, Bare());
        var flight = new MessageFlight(model, text, () => null, () => now, own, shown);
        Assert.Equal(WriteCheck.Goes, flight.First());
        Feed(model, Held(text));
        Assert.Equal(WriteCheck.Goes, flight.Enter());
        now = 3000;
        Assert.Equal(WriteCheck.Skip, flight.Taken());
        Assert.Equal(FlightEnd.LeftOnRow, flight.End);
        return flight;
    }

    /// <summary>
    /// M-A: a draft left on the row carries Claude Code's own line about it when one stands on the screen, in either
    /// of its recorded forms ("Removed 1 invisible character · review and press Enter to send" above the row, Claude
    /// Code 2.1.309, the trust-banner-fast recording; "Removed 1 invisible character from your prompt" under the mode
    /// line, 2.1.330), which the window says with its own words.
    /// </summary>
    [Theory]
    [InlineData("Removed 1 invisible character · review and press Enter to send", true)]
    [InlineData("Removed 2 invisible characters from your prompt", false)]
    public void A_draft_left_on_the_row_carries_Claude_Codes_line_about_it(string remark, bool above)
    {
        var now = 0L;
        var model = new SessionModel(80, 20);
        Feed(model, Bare());
        var flight = new MessageFlight(model, Hello, () => null, () => now);
        Assert.Equal(WriteCheck.Goes, flight.First());
        Feed(model, Held(Hello));
        Assert.Equal(WriteCheck.Goes, flight.Enter());
        var row = $"${ClaudeCodeTexts.DraftSpace} {Hello}";
        Feed(model, above
            ? $"{Esc}[?25l{Esc}[2J{Esc}[Hclaude: Hi.\r\n{remark}\r\n{row}{Esc}[?25h"
            : $"{Esc}[?25l{Esc}[2J{Esc}[Hclaude: Hi.\r\n\r\n{row}\r\nauto mode on (shift+tab to cycle)\r\n{remark}{Esc}[2A{Esc}[{row.Length + 1}G{Esc}[?25h");
        now = 3000;
        flight.Again();
        Assert.Equal(WriteCheck.Skip, flight.Taken());
        Assert.Equal(FlightEnd.LeftOnRow, flight.End);
        Assert.Equal(remark, flight.Remark);
        Assert.EndsWith($". Claude Code says: {remark}", flight.DraftLeftWords(fieldEmpty: true).Said);
    }

    /// <summary>
    /// M1 for the user's own message: its Enter's check compares the row without hidden characters (the user wrote
    /// them, and Claude Code taking one out of its prompt harms nothing), and it never gets a second Enter. Any other
    /// text (an offered line, a menu's command) is compared with them (K4).
    /// </summary>
    [Fact]
    public void The_users_own_message_is_compared_without_its_hidden_characters()
    {
        var now = 0L;
        var model = new SessionModel(80, 6);
        Feed(model, Bare());
        var flight = new MessageFlight(model, "Reply with the​ single word hello.", () => null, () => now, own: true);
        Assert.True(flight.Hides);
        Assert.Equal(WriteCheck.Goes, flight.First());
        Feed(model, Held(Hello));
        Assert.Equal(WriteCheck.Goes, flight.Enter());
        now = 1500;
        Assert.Equal(WriteCheck.Skip, flight.Again());
        Assert.False(flight.EnteredAgain);
    }

    /// <summary>
    /// M1 (the eighth review of 2026-11-28): a line end or a tab is no hidden character. Until that review a message
    /// of two lines counted as one that holds a hidden character, and Claude Code's dropped Enter was never sent again
    /// for it (FR-2.1).
    /// </summary>
    [Fact]
    public void A_message_of_two_lines_gets_the_Enter_again()
    {
        var now = 0L;
        var model = new SessionModel(80, 8);
        Feed(model, Bare());
        var flight = new MessageFlight(model, "first line\nsecond line", () => null, () => now);
        Assert.Equal(WriteCheck.Goes, flight.First());
        Feed(model, Held("first line\nsecond line"));
        Assert.Equal(WriteCheck.Goes, flight.Enter());
        // Claude Code's redraw after the Enter it dropped (L1 of the twelfth review: only such a frame is read).
        Feed(model, Held("first line\nsecond line"));
        now = 1500;
        Assert.Equal(WriteCheck.Goes, flight.Again());
        Assert.True(flight.EnteredAgain);
        Assert.False(new MessageFlight(model, "first\tcolumn\r\nsecond line", () => null, () => now).Hides);
    }

    /// <summary>
    /// M3 (the eighth review of 2026-11-28): a message that waits for a bare row that is not drawn comes back with a
    /// reason of its own, so that the window gives no advice to empty a row that is not there.
    /// </summary>
    [Fact]
    public void A_message_whose_row_is_not_drawn_comes_back_as_not_drawn()
    {
        var now = 0L;
        var model = new SessionModel(80, 8);
        Feed(model, Gone());
        var flight = new MessageFlight(model, Hello, () => null, () => now);
        Assert.Equal(WriteCheck.NotYet, flight.First());
        now = 3000;
        Assert.Equal(WriteCheck.Over, flight.First());
        Assert.Equal(GivenBack.NotDrawn, flight.Why);

        var other = new SessionModel(80, 8);
        Feed(other, Held("something else"));
        var held = new MessageFlight(other, Hello, () => null, () => now);
        Assert.Equal(WriteCheck.NotYet, held.First());
        now = 6000;
        Assert.Equal(WriteCheck.Over, held.First());
        Assert.Equal(GivenBack.NotBare, held.Why);
    }

    /// <summary>
    /// K3 at the flight's outcome: a check asked inside a frame reads the last frame's end, never the live screen. The
    /// frame showed the message on the row; the next frame has cleared the screen and not yet drawn the row again.
    /// Read live, the row would not show the message, and the Enter would wait; read as the frame showed it, it goes.
    /// </summary>
    [Fact]
    public void A_check_inside_a_frame_reads_the_last_frames_end()
    {
        var now = 0L;
        var model = new SessionModel(80, 8);
        Feed(model, Bare());
        var flight = new MessageFlight(model, Hello, () => null, () => now);
        Assert.Equal(WriteCheck.Goes, flight.First());
        Feed(model, Held(Hello));
        model.Feed(Encoding.UTF8.GetBytes($"{Esc}[?25l{Esc}[2J{Esc}[Hclaude: Hi.\r\n"));
        Assert.Equal(WriteCheck.Goes, flight.Enter());
        model.EndFrame();
        var late = new MessageFlight(model, Hello, () => null, () => now);
        Assert.Equal(WriteCheck.NotYet, late.First());
    }

    /// <summary>K4: a text with a hidden character gets no Enter for a row that shows it without one, and never a second Enter.</summary>
    [Fact]
    public void A_text_with_a_hidden_character_gets_no_Enter_it_was_not_seen_with()
    {
        var now = 0L;
        var model = new SessionModel(80, 6);
        Feed(model, $"{Esc}[?25lclaude: Hi.\r\n\r\n${ClaudeCodeTexts.DraftSpace}{Esc}[?25h");
        var flight = new MessageFlight(model, "Reply with the​ single word hello.", () => null, () => now);
        Assert.Equal(WriteCheck.Goes, flight.First());
        // Claude Code drew it without the character (it takes such characters out of its prompt).
        Feed(model, Held(Hello));
        Assert.Equal(WriteCheck.NotYet, flight.Enter());
        now = 3000;
        Assert.Equal(WriteCheck.Over, flight.Enter());
        Assert.Equal(GivenBack.NotShown, flight.Why);

        var drawn = new SessionModel(80, 6);
        Feed(drawn, $"{Esc}[?25lclaude: Hi.\r\n\r\n${ClaudeCodeTexts.DraftSpace}{Esc}[?25h");
        var shown = new MessageFlight(drawn, "Reply with the‍ single word hello.", () => null, () => now);
        Assert.Equal(WriteCheck.Goes, shown.First());
        Feed(drawn, Held("Reply with the‍ single word hello."));
        Assert.Equal(WriteCheck.Goes, shown.Enter());
        now += 1500;
        Assert.Equal(WriteCheck.Skip, shown.Again());
    }

    /// <summary>The messages a recording's script sends, in order: a line sent after a lone newline write belongs to the message before it (Ctrl+J); the slash commands with them; the answers of one key left out.</summary>
    private static List<string> Messages(string script)
    {
        var lines = File.ReadAllLines(Path.Combine(SourceTexts.RepositoryRoot(), "tests", "fixtures", script));
        var messages = new List<string>();
        for (var i = 0; i < lines.Length; i++)
        {
            var text = lines[i].StartsWith("send ", StringComparison.Ordinal) ? lines[i]["send ".Length..] : null;
            if (text is null || text.StartsWith('\\') || text.Length < 2)
            {
                continue;
            }

            if (i >= 2 && lines[i - 2] == @"send \n")
            {
                messages[^1] += "\n" + text;
            }
            else
            {
                messages.Add(text);
            }
        }

        return messages;
    }

    private static string Shown(string text) => text.Length > 40 ? text[..40] + "..." : text;

    /// <summary>One message's flight in the replay: its text, its checks once it is queued, its own queue of the window's writes, when the queue is asked next, and what became of it.</summary>
    private sealed class Flown(string text, long queuedAt)
    {
        public string Text { get; } = text;

        public MessageFlight? Flight { get; set; }

        public WriteQueue Queue { get; } = new();

        public long NextAsk { get; set; } = queuedAt;

        public string Outcome { get; set; } = $"in flight since {queuedAt} ms";

        public List<string> Readings { get; } = [];
    }

    /// <summary>
    /// Plays the recording as the window meets it and flies each message through a queue of the window's writes with
    /// the window's checks, queued just before the chunk that first holds the start of its text, when the recording
    /// typed it; each queue is asked whenever its pump would come round, between the pieces of a chunk too, up to the
    /// recording's end, Claude Code's exit, where the stop cuts what is still in flight (L1 of the ninth review). Each message has a queue of its own: the window holds the next message
    /// behind one in flight, but the recordings typed each when they did, and a message held back would meet a row
    /// the recording had already moved past. A frame ends as the window ends one: at the cursor shown again, inside
    /// the model, or after 100 ms of quiet (until the eighth review of 2026-11-28 the test could also end one in front
    /// of every frame's start, which no window does).
    /// </summary>
    private static List<(MessageFlight Flight, string Outcome)> Fly(string name, IReadOnlyList<string> messages, int seed)
    {
        var (columns, rows) = FixtureSize(name);
        var bytes = Fixture(name);
        var chunks = Chunks(name);
        var model = new SessionModel(columns, rows);
        var random = new Random(seed);
        var now = 0L;

        // When each message is queued: just before the first chunk, after the one the message before was found in,
        // that holds the start of its text.
        var flights = new List<Flown>();
        var from = 0;
        foreach (var message in messages)
        {
            var start = Encoding.UTF8.GetBytes(message.Split('\n')[0][..Math.Min(12, message.Length)]);
            var found = chunks.FindIndex(from, chunk => bytes.AsSpan(chunk.Offset, Math.Min(chunk.Length + start.Length, bytes.Length - chunk.Offset)).IndexOf(start) >= 0);
            Assert.True(found >= 0, $"{Shown(message)} is in the recording");
            flights.Add(new Flown(message, chunks[found].Ms - 1));
            from = found + 1;
        }

        // The window's watch of an end that waits on a later frame, at every frame's end (WatchDraftAfterEnter; the
        // tenth review of 2026-11-29, L5).
        model.Changed += () =>
        {
            foreach (var flown in flights)
            {
                flown.Flight?.Decide();
            }
        };

        void Pump(long until)
        {
            while (flights.Where(one => one.NextAsk <= until).MinBy(one => one.NextAsk) is { } flown)
            {
                now = flown.NextAsk;
                if (flown.Flight is null)
                {
                    // Queued now: the flight takes what Claude Code waits on as of this moment.
                    flown.Flight = new MessageFlight(model, flown.Text, () => null, () => now);
                    Queue(flown, flown.Flight);
                }

                var step = flown.Queue.Next();
                flown.NextAsk = step.Kind switch
                {
                    WriteStepKind.Write or WriteStepKind.Wait => now + step.WaitMs,
                    _ => long.MaxValue,
                };
                if (step.Kind is WriteStepKind.Dropped or WriteStepKind.Failed)
                {
                    flown.Outcome = $"given back at {now} ms, {flown.Outcome}: {flown.Flight.Why}, typed {flown.Flight.Typed}, "
                        + $"its Enter's readings {string.Join("; ", flown.Readings.Select(Shown))}";
                }
            }
        }

        // The window's own writes of the message (MessageFlight.Writes), each check read as the window's wrapper reads it.
        void Queue(Flown flown, MessageFlight flight)
        {
            foreach (var (text, delay, check) in flight.Writes())
            {
                flown.Queue.Add(text, delay, () =>
                {
                    if (!flight.Entered)
                    {
                        var reading = model.PromptDraft ?? "not drawn";
                        if (flown.Readings.Count == 0 || !flown.Readings[^1].EndsWith(": " + reading, StringComparison.Ordinal))
                        {
                            flown.Readings.Add($"{now}: {reading}");
                        }
                    }

                    var answer = check();
                    flown.Outcome = flight.Done ? "taken" : flown.Outcome;
                    return answer;
                });
            }
        }

        long previous = -1;
        foreach (var (offset, length, ms) in chunks)
        {
            if (previous >= 0 && ms - previous >= 100)
            {
                Pump(previous + 99);
                model.EndFrame();
            }

            Pump(ms - 1);
            var at = offset;
            while (at < offset + length)
            {
                var piece = Math.Min(random.Next(1, Math.Max(2, length / 2 + 1)), offset + length - at);
                model.Feed(bytes.AsSpan(at, piece));
                at += piece;
                Pump(ms);
            }

            previous = ms;
        }

        // The recording's end is Claude Code's exit: the window's queue is pumped no further, and Claude Code's own end
        // cuts what is still in flight, decided from the final frame (StopProcess, MessageFlight.CutShort; the ninth
        // review of 2026-11-29, L1: until then the replay pumped ten seconds past the exit, which no window does; the
        // tenth, M2: until then the exit cut it as a stop of the window's, written out whatever the frame showed).
        model.EndFrame();
        Pump(previous);
        foreach (var flown in flights.Where(one => one.Flight is { Entered: true, Done: false }))
        {
            var end = flown.Flight!.CutShort(GivenBack.Ended);
            flown.Outcome = end == FlightEnd.Taken ? "taken" : $"stopped: {end}";
        }

        Assert.True(flights.All(one => one.Flight is not null), "every message was queued");
        return [.. flights.Select(one => (one.Flight!, one.Outcome))];
    }
}
