using AxChatCloud.Core.Streaming;
using AxChatCloud.Core.Transcript;
using AxKit.Core.Audio;
using AxKit.Core.Transcript;

namespace AxChatCloud.Tests;

/// <summary>
/// The stream's model against the recordings of Claude Code's real stream (tests/fixtures/streams, whose page says
/// what a file holds and what the recordings showed; docs/axChatCloud/stream-mode.md SM-4, SM-10.1). Each case replayed
/// must give its expected file, line for line: what the model was handed, what it raised, how its facts changed, and
/// the conversation it holds. Set AXCHATCLOUD_UPDATE_EXPECTED=1 to write the files again after a deliberate change, and
/// read the difference through. The tests under it say in words what the recordings showed that the model must
/// follow, so that the rule is not only a line in a file.
/// </summary>
public sealed class StreamModelTests
{
    public static IEnumerable<object[]> Cases() => StreamReplay.Cases().Select(name => new object[] { name });

    [Theory]
    [MemberData(nameof(Cases))]
    public void A_recorded_case_gives_its_expected_conversation_and_facts(string name)
    {
        var actual = string.Join("\n", StreamReplay.Run(name, out _)) + "\n";
        var path = Path.Combine(StreamReplay.FixturesFolder(), name + ".expected.txt");
        if (Environment.GetEnvironmentVariable("AXCHATCLOUD_UPDATE_EXPECTED") == "1")
        {
            Fixtures.WriteExpected(path, actual);
            return;
        }

        Assert.True(File.Exists(path), $"Missing {path}. Run this test once with AXCHATCLOUD_UPDATE_EXPECTED=1 and read the result through.");
        Assert.Equal(File.ReadAllText(path).Replace("\r\n", "\n"), actual);
    }

    [Fact]
    public void Every_recorded_case_is_there()
    {
        // A fixture taken away by mistake would make the theory above pass with fewer cases. Three of them (their names
        // end in -plain) are recordings of messages written without an id: no state line, and a start line that names
        // no capability, as an older Claude Code gives; they hold the way without the states.
        Assert.Equal(36, StreamReplay.Cases().Count());
        Assert.Equal(["interrupt-waiting-plain", "two-mid-turn-plain", "while-writing-plain"], StreamReplay.Cases().Where(name => name.EndsWith("-plain", StringComparison.Ordinal)));
    }

    [Fact]
    public void The_first_requests_answer_names_the_mode_before_any_message()
    {
        // What the window's rule for Ready waits for: the answer to the request the window sends first, some 650 ms
        // after the start. It is the first mode known, and not said.
        var log = StreamReplay.Run("start", out var model);

        var answered = log.FindIndex(entry => entry.StartsWith("< Control, done", StringComparison.Ordinal));
        var firstMessage = log.FindIndex(entry => entry.StartsWith("> message", StringComparison.Ordinal));
        Assert.True(answered >= 0 && answered < firstMessage);
        Assert.StartsWith("    now: idle, mode ", log[answered + 1]);
        Assert.DoesNotContain("not known", log[answered + 1]);
        Assert.DoesNotContain(log, entry => entry.StartsWith("    announced:", StringComparison.Ordinal));
        Assert.NotNull(model.Mode);
        Assert.NotEqual(string.Empty, model.Version);
        Assert.Equal("claude: ok", model.Lines[^1].Text);
    }

    [Fact]
    public void A_turn_shows_the_message_in_its_block_and_the_reply_under_its_label()
    {
        var log = StreamReplay.Run("turn", out var model);

        Assert.Equal(
            ["# Input 1", "Reply with exactly: ok", "", "# Output 1 Reply from Claude", "", "claude: ok"],
            model.Lines.Select(line => line.Text));
        Assert.Equal(
            [LineKind.InputMarker, LineKind.UserMessage, LineKind.UserMessage, LineKind.OutputMarker, LineKind.UserMessage, LineKind.ClaudeReply],
            model.Lines.Select(line => line.Kind));
        Assert.All(model.Lines, line => Assert.True(line.Committed));
        Assert.False(model.Working);
        Assert.Equal("manual mode on", model.Mode);
        Assert.Equal(1, log.Count(entry => entry == "    the bell"));
        Assert.Equal(1, log.Count(entry => entry == "    the response started"));
    }

    /// <summary>The time in both markers when switched on, the markers level 1 headings and the message none.</summary>
    [Fact]
    public void Time_stamps_go_into_both_markers_when_switched_on()
    {
        var model = new StreamModel { TimeStamps = true, Clock = () => new DateTime(2026, 9, 19, 14, 5, 0) };
        model.Send("hi");
        Assert.Equal(["# Input 1 (14:05)", "hi", "", "# Output 1 Reply from Claude (14:05)", ""], model.Lines.Where(l => !l.Hidden).Select(l => l.Text));
        Assert.All(model.Lines.Where(l => l.Kind is LineKind.InputMarker or LineKind.OutputMarker), l => Assert.Equal(1, l.HeadingLevel));
        Assert.All(model.Lines.Where(l => l.Kind == LineKind.UserMessage), l => Assert.Equal(0, l.HeadingLevel));
    }

    [Theory]
    [InlineData("while-writing")]
    [InlineData("while-writing-plain")]
    public void A_message_written_while_a_reply_is_written_keeps_Claude_working_past_the_first_end(string name)
    {
        // The second message's turn starts some milliseconds after the first turn's end: with the states the model
        // knows the message is not answered yet (the end names only the first), without them from its own count that
        // it has not come back yet (the plain recording's end line said that nothing waits).
        var log = StreamReplay.Run(name, out var model);

        var firstEnd = log.FindIndex(entry => entry.StartsWith("< Ended", StringComparison.Ordinal));
        var afterFirstEnd = log.Skip(firstEnd).TakeWhile((entry, index) => index == 0 || !entry.StartsWith("< ", StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(afterFirstEnd, entry => entry.Contains("now: idle", StringComparison.Ordinal));

        // Its block went in when it was taken up, after the first reply: the conversation is in the order it was held.
        var texts = model.Lines.Select(line => line.Text).ToList();
        Assert.True(texts.IndexOf("# Input 2") > texts.FindIndex(text => text.StartsWith("claude: ", StringComparison.Ordinal)));
        Assert.Equal("claude: second", texts[^1]);
        Assert.False(model.Working);
        Assert.Equal(0, model.QueuedMessages);
    }

    [Theory]
    [InlineData("while-writing")]
    [InlineData("interrupt-waiting")]
    public void Done_rings_only_at_the_end_that_leaves_no_message_of_the_users_awaited(string name)
    {
        // SPEC.md FR-7.2: Done was said at every end that was not interrupted, also when a message waited
        // and Claude went on with it at once. With the states the end line that rings is the one after which no
        // message the window wrote is still awaited: the end names those it answered (user_message_uuids), and one it
        // does not name waits for its own turn. The final end still rings.
        var log = StreamReplay.Run(name, out var model);

        var ends = log.Select((entry, index) => (entry, index)).Where(pair => pair.entry.StartsWith("< Ended", StringComparison.Ordinal)).Select(pair => pair.index).ToList();
        Assert.Equal(2, ends.Count);
        var firstEnd = log.Skip(ends[0]).Take(ends[1] - ends[0]).ToList();
        Assert.DoesNotContain("    the bell", firstEnd);
        Assert.Single(log, entry => entry == "    the bell");
        Assert.True(log.IndexOf("    the bell") > ends[1]);
        Assert.False(model.Working);
    }

    [Fact]
    public void Without_the_states_every_end_that_was_not_interrupted_rings()
    {
        // An older Claude Code, which tells no states (the recording from before the ids): the first end rings
        // though the message written while the reply was being written still waits.
        var log = StreamReplay.Run("while-writing-plain", out _);
        Assert.Equal(2, log.Count(entry => entry == "    the bell"));
        Assert.DoesNotContain(log, entry => entry.StartsWith("< Lifecycle", StringComparison.Ordinal));
    }

    [Fact]
    public void A_message_written_while_a_tool_runs_gets_its_block_inside_the_turn_and_one_end_ends_both()
    {
        var log = StreamReplay.Run("mid-turn", out var model);

        var texts = model.Lines.Select(line => line.Text).ToList();
        var tool = texts.FindIndex(text => text.StartsWith("tool: Bash (ping -n 5 127.0.0.1)", StringComparison.Ordinal));
        Assert.True(tool > 0);
        Assert.True(texts.IndexOf("# Input 2") > tool);
        Assert.Equal("claude: second answer", texts[^1]);
        Assert.Equal(1, log.Count(entry => entry.StartsWith("< Ended", StringComparison.Ordinal)));
        Assert.Equal(1, log.Count(entry => entry == "    the bell"));
        // While it waited, it was counted.
        Assert.Contains(log, entry => entry.Contains("1 waiting", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("mid-turn")]
    [InlineData("while-writing")]
    [InlineData("while-writing-plain")]
    public void A_message_that_waited_is_taken_once_and_the_response_to_it_starts_again(string name)
    {
        // A message sent while Claude works is placed when Claude takes it up, inside the running turn (mid-turn) or
        // at the start of the next (while-writing): the window says it was taken, and Responding again when the
        // response to it starts (SPEC.md FR-7.7). With the states it is taken at its state line Started; without
        // them (the plain recording) when its line comes back.
        var log = StreamReplay.Run(name, out _);

        Assert.Equal(1, log.Count(entry => entry == "    a message taken"));
        Assert.DoesNotContain(log, entry => entry.EndsWith(" messages taken", StringComparison.Ordinal));
        Assert.Equal(2, log.Count(entry => entry == "    the response started"));
        var taken = log.IndexOf("    a message taken");
        // Said at the first line after the taking that is no message come back and no state line, before anything of
        // that line: in mid-turn the reply, in while-writing the next turn's start line.
        var takenAt = name.EndsWith("-plain", StringComparison.Ordinal)
            ? log.FindIndex(entry => entry.StartsWith("< Message: Reply with exactly: second", StringComparison.Ordinal))
            : log.IndexOf("< Lifecycle message-2 Started");
        var said = log.FindIndex(takenAt + 1, entry => entry.StartsWith("< ", StringComparison.Ordinal)
            && !entry.StartsWith("< Lifecycle", StringComparison.Ordinal) && !entry.StartsWith("< Message", StringComparison.Ordinal));
        Assert.True(takenAt > 0 && taken == said + 1);
        Assert.True(log.LastIndexOf("    the response started") > taken);
    }

    [Theory]
    [InlineData("two-mid-turn")]
    [InlineData("two-mid-turn-plain")]
    public void Two_messages_taken_one_after_the_other_are_said_once_with_their_count(string name)
    {
        // The fixture two-mid-turn: two messages written while one tool runs come back as two lines, one after the
        // other, after the tool's result, then are told started on two lines, and Claude answers in one response. The
        // window says "2 messages taken" once, at the line after the second Started (a note of Claude Code's), and one
        // Responding; each message keeps its own block. Without the states (the plain recording) the same, at the
        // line after the second message's own.
        var log = StreamReplay.Run(name, out var model);

        Assert.Equal(1, log.Count(entry => entry == "    2 messages taken"));
        Assert.DoesNotContain("    a message taken", log);
        Assert.Equal("2 messages taken", AxKit.Core.ConversationWords.Taken(2));
        Assert.Equal("Message taken", AxKit.Core.ConversationWords.Taken(1));
        var taken = log.IndexOf("    2 messages taken");
        Assert.Equal(1, log.Skip(taken).Count(entry => entry == "    the response started"));
        Assert.Equal(2, log.Count(entry => entry == "    the response started"));
        var texts = model.Lines.Select(line => line.Text).ToList();
        Assert.Equal(1, texts.Count(text => text == "Reply with exactly: third answer"));
        Assert.Equal(1, texts.Count(text => text == "Reply with exactly: second answer"));
        Assert.True(texts.IndexOf("# Input 3") > texts.IndexOf("# Input 2"));
        Assert.False(model.Working);
    }

    [Fact]
    public void A_task_notice_inside_a_turn_is_no_message_and_takes_none()
    {
        // The fixture background-mid-turn: the notice of a background task that ended comes back in the user's place
        // after the next tool result. It is a note: no block, no "Message taken", one reply.
        var log = StreamReplay.Run("background-mid-turn", out var model);

        Assert.Contains("< Note " + ClaudeCodeStream.TaskNoticeText, log);
        Assert.DoesNotContain(log, entry => entry.EndsWith("taken", StringComparison.Ordinal));
        Assert.DoesNotContain(model.Lines, line => line.Text.StartsWith("# Input 2", StringComparison.Ordinal) || line.Text.Contains("task-notification", StringComparison.Ordinal));
        Assert.Equal(1, model.Lines.Count(line => line.Kind == LineKind.ClaudeReply));
        Assert.Equal(1, log.Count(entry => entry == "    the response started"));
        Assert.Equal(1, log.Count(entry => entry == "    the bell"));
        Assert.False(model.Working);
    }

    [Fact]
    public void A_message_that_waits_when_a_task_notice_comes_back_stays_awaited_and_is_placed_once()
    {
        // Hand-made after the fixture background-mid-turn: a message of the user's waits while the notice comes back.
        // The notice must not take the waiting message off the list under its own text: the message, when it comes
        // back, would get a second block.
        var model = new StreamModel();
        var taken = new List<int>();
        model.MessageTaken += count => taken.Add(count);
        model.Send("first");
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"first"}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"tool_use","id":"c1","name":"Bash","input":{"command":"ping"}}]}}"""));
        model.Send("second");
        model.Take(ClaudeCodeStream.Read("""{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"c1","is_error":false}]}}"""));

        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"<task-notification>\n<task-id>task-1</task-id>\n<status>completed</status>\n</task-notification>"}}"""));
        Assert.Equal(1, model.QueuedMessages);
        Assert.Empty(taken);
        Assert.DoesNotContain(model.Lines, line => line.Text == "# Input 2");

        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"second"}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"done"}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":2,"result":"done"}"""));
        Assert.Equal([1], taken);
        Assert.Equal(1, model.Lines.Count(line => line.Text == "second"));
        Assert.Equal(1, model.Lines.Count(line => line.Text == "# Input 2"));
        Assert.Equal(0, model.QueuedMessages);
        Assert.False(model.Working);
    }

    [Fact]
    public void A_message_that_never_comes_back_is_not_awaited_past_the_end_of_its_turn()
    {
        // Hand-made, not seen in a recording: a message placed when it was sent starts a turn and its line never
        // comes back. When that turn ends, it is no longer awaited, and Claude is idle; when it comes back after all,
        // its block is not placed twice.
        var model = new StreamModel();
        model.Send("never back");
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"ok"}]}}"""));
        Assert.True(model.Working);

        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":1,"result":"ok"}"""));
        Assert.False(model.Working);
        Assert.Equal(0, model.QueuedMessages);

        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"never back"}}"""));
        Assert.Equal(1, model.Lines.Count(line => line.Text == "never back"));
        Assert.Equal(1, model.Lines.Count(line => line.Text.StartsWith("# Input", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("interrupt-waiting")]
    [InlineData("interrupt-waiting-plain")]
    public void A_message_that_waited_through_an_interrupt_comes_back_in_the_next_turn_and_is_answered(string name)
    {
        // The fixture interrupt-waiting: an interrupt while a message waits ends the turn; Claude Code then starts a
        // turn of its own with the waiting message. Interrupted is said, then the message taken, the response, the bell.
        var log = StreamReplay.Run(name, out var model);

        var interrupted = log.IndexOf("    announced: " + StreamModel.InterruptedWords);
        var taken = log.IndexOf("    a message taken");
        var responded = log.LastIndexOf("    the response started");
        var bell = log.LastIndexOf("    the bell");
        Assert.True(interrupted > 0 && interrupted < taken && taken < responded && responded < bell);
        Assert.Equal(1, log.Count(entry => entry == "    the bell"));
        Assert.DoesNotContain("    a turn Claude Code started by itself", log);
        Assert.Equal("claude: waiting one", model.Lines[^1].Text);
        Assert.False(model.Working);
    }

    [Fact]
    public void A_message_placed_when_it_was_sent_raises_nothing_when_it_comes_back()
    {
        var log = StreamReplay.Run("turn", out _);

        Assert.DoesNotContain("    a message taken", log);
        Assert.Equal(1, log.Count(entry => entry == "    the response started"));
    }

    [Fact]
    public void A_thinking_block_with_text_is_shown_under_its_label_and_one_without_adds_nothing()
    {
        // Claude Code gives some answers as a thinking block with text: shown as the thinking: row and plain rows under
        // it, never a reply. Most thinking blocks have an empty text with a signature: they add no line, and the
        // response starts with them. A subagent's thinking stays out, as its text does.
        var model = new StreamModel();
        var started = 0;
        model.ResponseStarted += () => started++;
        model.Send("hello");
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"hello"}}"""));
        var before = model.Lines.Count;

        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"thinking","thinking":"","signature":"c2ln"}]}}"""));
        Assert.Equal(before, model.Lines.Count);
        Assert.Equal(1, started);

        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","parent_tool_use_id":"call-9","message":{"content":[{"type":"thinking","thinking":"A worker thinks.","signature":"c2ln"}]}}"""));
        Assert.Equal(before, model.Lines.Count);

        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"thinking","thinking":"The answer is **four**.\nI say so plainly.","signature":"c2ln"}]}}"""));
        Assert.Equal(["thinking: The answer is four.", "I say so plainly."], model.Lines.Skip(before).Select(line => line.Text));
        Assert.Equal([LineKind.Thinking, LineKind.Plain], model.Lines.Skip(before).Select(line => line.Kind));
        Assert.All(model.Lines.Skip(before), line => Assert.True(line.Committed));
        Assert.Equal(1, started);
    }

    [Theory]
    [InlineData("worker")]
    [InlineData("background")]
    public void A_turn_Claude_Code_starts_by_itself_is_told_once(string name)
    {
        var log = StreamReplay.Run(name, out var model);

        Assert.Equal(1, log.Count(entry => entry == "    a turn Claude Code started by itself"));
        // Two turns ended well: the one the message started, and the one Claude Code started.
        Assert.Equal(2, log.Count(entry => entry == "    the bell"));
        Assert.Null(model.Background);
        Assert.Contains(log, entry => entry.Contains("in the background 1 " + (name == "worker" ? "agent" : "shell"), StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("worker")]
    [InlineData("background")]
    [InlineData("worker-background")]
    public void A_turn_Claude_Code_starts_by_itself_responds_to_background_work_until_it_ends(string name)
    {
        // The fact is set where the turn is told, holds through its response, and is gone with its end: the user's turn
        // before it says Responding, the turn Claude Code began says that it responds to work in the background.
        var said = new List<string>();
        var held = new List<bool>();
        StreamReplay.Run(name, out var model, watch: watched =>
        {
            watched.ResponseStarted += () => said.Add(watched.ResponseWords);
            watched.TurnSelfStarted += () => held.Add(watched.SelfStartedTurn);
            watched.Bell += () => held.Add(watched.SelfStartedTurn);
        });

        Assert.Equal([StreamModel.RespondingWords, StreamModel.RespondingToBackgroundWords], said);
        // The user's turn ends without it; the turn Claude Code began has it at its start and not at its end.
        Assert.Equal([false, true, false], held);
        Assert.False(model.SelfStartedTurn);
        Assert.Equal(StreamModel.RespondingWords, model.ResponseWords);
    }

    [Theory]
    [InlineData("worker")]
    [InlineData("background")]
    [InlineData("worker-background")]
    public void A_turn_Claude_Code_starts_by_itself_works_and_ends_with_words_of_background_work(string name)
    {
        // The status bar's state while each response starts, and the word of each bell as it rings: the user's turn
        // first, then the turn Claude Code began.
        var working = new List<string>();
        var bells = new List<string>();
        StreamReplay.Run(name, out var model, watch: watched =>
        {
            watched.ResponseStarted += () => working.Add(watched.WorkStateWords);
            watched.Bell += () => bells.Add(watched.BellWords);
        });

        Assert.Equal([StreamModel.WorkingWords, StreamModel.WorkingOnBackgroundWords], working);
        Assert.Equal([StreamModel.DoneWords, StreamModel.DoneWithBackgroundWords], bells);
        Assert.Equal(StreamModel.WorkingWords, model.WorkStateWords);
    }

    [Fact]
    public void A_new_run_and_a_message_taken_into_a_turn_Claude_Code_began_end_its_background_response()
    {
        // A new run forgets a turn Claude Code began by itself.
        var model = new StreamModel();
        model.Take(StartWithStates());
        Assert.True(model.SelfStartedTurn);
        Assert.Equal(StreamModel.RespondingToBackgroundWords, model.ResponseWords);
        Assert.Equal(StreamModel.WorkingOnBackgroundWords, model.WorkStateWords);
        model.Take(EndAnswering());
        Assert.Equal(StreamModel.DoneWithBackgroundWords, model.BellWords);
        model.Take(StartWithStates());
        model.NewRun();
        Assert.False(model.SelfStartedTurn);
        Assert.Equal(StreamModel.DoneWords, model.BellWords);

        // A question of Claude's asked in such a turn is asked while the fact holds: the window's word before it says
        // background (MainForm.Area.cs).
        model.Take(StartWithStates());
        model.Ask(new Question("Permission: Bash", [], [new QuestionOption("1", "No"), new QuestionOption("2", "Yes")]));
        Assert.True(model.PromptPending && model.SelfStartedTurn);
        model.NewRun();

        // No recording holds a message of the user's taken into such a turn: the lines are made in the test, in the
        // recordings' shapes. The response after "Message taken" is to the user's message, and says Responding; the
        // turn is the user's to its end, whose word is Done.
        var said = new List<string>();
        var bells = new List<string>();
        model = new StreamModel();
        model.ResponseStarted += () => said.Add(model.ResponseWords);
        model.Bell += () => bells.Add(model.BellWords);
        model.Take(StartWithStates());
        model.Take(Reply("the shell ended"));
        Assert.True(model.Send("second", id: IdB));
        model.Take(State(IdB, "queued"));
        Assert.True(model.SelfStartedTurn);
        model.Take(State(IdB, "started"));
        Assert.False(model.SelfStartedTurn);
        model.Take(CameBack(IdB, "second"));
        model.Take(Reply("second answer"));
        model.Take(EndAnswering(IdB));
        Assert.Equal([StreamModel.RespondingToBackgroundWords, StreamModel.RespondingWords], said);
        Assert.Equal([StreamModel.DoneWords], bells);
        Assert.False(model.SelfStartedTurn);
    }

    [Fact]
    public void A_subagents_own_lines_are_not_the_conversations()
    {
        StreamReplay.Run("worker", out var model);

        Assert.DoesNotContain(model.Lines, line => line.Text == "claude: from the worker");
        Assert.Contains(model.Lines, line => line.Kind == LineKind.Tool && line.Text.StartsWith("tool: Agent (", StringComparison.Ordinal));
    }

    [Fact]
    public void A_slash_commands_print_is_no_reply_and_its_end_says_Done()
    {
        // FR-16.7: what a command printed is its output, no reply of Claude's, spoken as a reply's head is; its end,
        // which counts no turn, rings the bell, so that Done speaks it.
        var log = StreamReplay.Run("model", out var model);

        var texts = model.Lines.Select(line => line.Text).ToList();
        Assert.Equal("you: /model haiku", texts[0]);
        Assert.Equal(LineKind.UserEcho, model.Lines[0].Kind);
        Assert.Equal(LineKind.CommandOutput, model.Lines[1].Kind);
        Assert.StartsWith("Set model to", texts[1]);
        Assert.DoesNotContain(model.Lines, line => line.Kind == LineKind.ClaudeReply && line.Text.Contains("Set model to", StringComparison.Ordinal));
        // Two bells: the command's, for its print, and the message's after it. No response starts for the print.
        Assert.Equal(2, log.Count(entry => entry == "    the bell"));
        Assert.Equal(1, log.Count(entry => entry == "    the response started"));
    }

    [Fact]
    public void A_command_that_prints_nothing_says_Done_but_one_with_words_of_its_own()
    {
        // A command that prints nothing ends with Done (the bell), never in silence.
        var model = new StreamModel();
        var bells = 0;
        model.Bell += () => bells++;
        Assert.False(model.Send("/config"));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":0}"""));
        Assert.Equal(1, bells);
        Assert.False(model.Working);

        // /clear keeps its own words, "Conversation cleared": no Done is added to it.
        Assert.False(model.Send("/clear"));
        model.Take(ClaudeCodeStream.Read("""{"type":"conversation_reset","trigger":"clear","session_id":"s","new_conversation_id":"t"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":0}"""));
        Assert.Equal(1, bells);
        Assert.False(model.Working);
    }

    [Fact]
    public void What_a_command_printed_is_spoken_as_a_reply_is()
    {
        // Arrivals speaks a command's output by the reply speech setting, also with no exchange before it.
        var model = new StreamModel();
        Assert.False(model.Send("/goal"));
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"No goal set.\nUsage: /goal <condition>"}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":0}"""));

        var all = new Arrivals().Update(model.Lines, working: false, ReplySpeechMode.All, toolCalls: false);
        Assert.Equal(["No goal set.", "Usage: /goal <condition>"], all.SpokenLines.Select(line => line.Text));
        var first = new Arrivals().Update(model.Lines, working: false, ReplySpeechMode.FirstLines, toolCalls: false);
        Assert.Equal(["No goal set."], first.SpokenLines.Select(line => line.Text));
        Assert.Empty(new Arrivals().Update(model.Lines, working: false, ReplySpeechMode.None, toolCalls: false).SpokenLines);
    }

    [Fact]
    public void A_commands_print_is_spoken_without_its_backticks_and_shown_with_them()
    {
        var model = new StreamModel();
        Assert.False(model.Send("/goal"));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"No goal set. Usage: `/goal <condition>`"}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":0}"""));

        var line = Assert.Single(model.Lines, line => line.Kind == LineKind.CommandOutput);
        Assert.Equal("No goal set. Usage: `/goal <condition>`", line.Text);
        Assert.Equal("No goal set. Usage: /goal <condition>", Arrivals.SpokenText(line));
    }

    [Fact]
    public void A_cleared_conversation_is_emptied_and_says_so_as_the_screens_model_does()
    {
        var log = StreamReplay.Run("clear", out var model);

        var texts = model.Lines.Select(line => line.Text).ToList();
        Assert.Equal("System: Conversation cleared by /clear; the previous one stays on disk, and /resume brings it back", texts[0]);
        Assert.DoesNotContain("claude: before", texts);
        // The blocks count from 1 again.
        Assert.Equal("# Input 1", texts[1]);
        Assert.Equal("claude: after", texts[^1]);
        Assert.Contains("    announced: " + StreamModel.ClearedWords, log);
    }

    [Fact]
    public void A_compaction_is_announced_and_marked_and_its_summary_is_no_message()
    {
        var log = StreamReplay.Run("compact", out var model);

        Assert.Contains("    announced: " + StreamModel.CompactingWords, log);
        Assert.Contains("    announced: " + StreamModel.CompactedWords, log);
        Assert.Contains(model.Lines, line => line.Kind == LineKind.System && line.Text == "System: " + StreamModel.CompactedWords);
        Assert.DoesNotContain(model.Lines, line => line.Text.Contains("This session is being continued", StringComparison.Ordinal));
        Assert.Equal(2, model.ExchangeCount);
        Assert.Equal(2, log.Count(entry => entry == "    the bell"));
    }

    [Fact]
    public void A_refused_call_and_an_interrupted_one_become_error_lines_without_the_words_meant_for_the_model()
    {
        StreamReplay.Run("denied", out var denied);
        var call = Assert.Single(denied.Lines, line => line.Kind == LineKind.ToolError);
        Assert.Equal("tool error: Write (probe-denied.txt)", call.Text);
        Assert.DoesNotContain(denied.Lines, line => line.Text == ClaudeCodeStream.RefusedWords);

        var log = StreamReplay.Run("interrupt", out var interrupted);
        Assert.Contains(interrupted.Lines, line => line.Text == "tool error: Bash (ping -n 20 127.0.0.1)");
        Assert.DoesNotContain(interrupted.Lines, line => line.Text.Contains("doesn't want to proceed", StringComparison.Ordinal));
        // The interrupted turn says no Done; the message after it is answered and does.
        Assert.Equal(1, log.Count(entry => entry == "    the bell"));
        Assert.Equal("claude: still here", interrupted.Lines[^1].Text);
    }

    [Fact]
    public void A_question_of_Claudes_is_no_tool_line_and_is_recorded_once()
    {
        StreamReplay.Run("question", out var model);

        Assert.DoesNotContain(model.Lines, line => line.Kind is LineKind.Tool or LineKind.ToolError);
        Assert.Single(model.Lines, line => line.Kind == LineKind.Question);
        Assert.False(model.PromptPending);
    }

    [Fact]
    public void A_turn_that_failed_is_an_error_line_and_is_heard_as_any_turn_is()
    {
        // The error is the turn's answer: the response starts with it and the turn's end rings the bell, as with
        // a reply. Otherwise a failed turn would say nothing at all.
        var log = StreamReplay.Run("failure", out var model);

        Assert.Equal(LineKind.Error, model.Lines[^1].Kind);
        Assert.StartsWith("error: There's an issue with the selected model", model.Lines[^1].Text);
        Assert.Contains("    the response started", log);
        Assert.Single(log, entry => entry == "    the bell");
        Assert.False(model.Working);
    }

    [Fact]
    public void The_music_option_stops_and_starts_the_music_during_a_reply_over_the_stream()
    {
        // The window's music over the stream (SPEC.md FR-7.9): the switch asked as the window asks it, with the
        // stream's model for Working and its question for PromptPending.
        var model = new StreamModel();
        var music = new MusicSwitch();
        var option = true;
        bool Follow() => music.Follow(option, model.Working && !model.PromptPending);

        Assert.True(model.Send("hello"));
        Assert.True(Follow());
        Assert.True(music.On);
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"hello"}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"Once upon a time"}]}}"""));
        Assert.False(Follow());

        option = false;
        Assert.True(Follow());
        Assert.False(music.On);
        option = true;
        Assert.True(Follow());
        Assert.True(music.On);

        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":1}"""));
        Assert.True(Follow());
        Assert.False(music.On);
    }

    [Fact]
    public void A_slash_command_that_runs_the_model_ends_with_its_turn_and_leaves_Claude_idle()
    {
        // A skill or a custom command is a turn of the model's: its end line counts turns, where a command Claude
        // Code runs by itself counts none. The command is no longer awaited either way; the lines here are the
        // stream's shapes with a text of the test's own (the fixture custom-command records one such command).
        var model = new StreamModel();
        var bells = 0;
        model.Bell += () => bells++;

        Assert.False(model.Send("/review"));
        Assert.True(model.Working);
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"tool_use","id":"c1","name":"Read","input":{"file_path":"a.txt"}}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":3}"""));

        Assert.False(model.Working);
        Assert.Equal(1, bells);

        // And the next message is a turn like any other: placed at once, working until its end, one more bell.
        Assert.True(model.Send("hello"));
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"hello"}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"hi"}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":1}"""));
        Assert.False(model.Working);
        Assert.Equal(2, bells);
        Assert.Equal("claude: hi", model.Lines[^1].Text);
    }

    [Fact]
    public void A_custom_commands_own_line_is_its_echo_and_its_texts_are_replies()
    {
        // The fixture custom-command (Claude Code 2.1.332): the command's own line comes back as a replay of Claude
        // Code's tags just before the turn's texts. The tags are never shown; the command keeps the echo it got when it
        // was sent, as the screen shows one; and what Claude writes is a reply, labelled, spoken and found with c.
        var log = StreamReplay.Run("custom-command", out var model);

        Assert.DoesNotContain(model.Lines, line => line.Text.Contains("<command", StringComparison.Ordinal));
        Assert.Single(model.Lines, line => line.Kind == LineKind.UserEcho && line.Text == "you: /probe-greet");
        Assert.Equal(LineKind.ClaudeReply, model.Lines[1].Kind);
        Assert.Equal("claude: greeted", model.Lines[1].Text);
        // Its replies start a response, and its turn's end is Done; so does the message's after it.
        Assert.Equal(2, log.Count(entry => entry == "    the response started"));
        Assert.Equal(2, log.Count(entry => entry == "    the bell"));
        Assert.False(model.Working);
        Assert.Equal("claude: ok", model.Lines[^1].Text);
    }

    [Fact]
    public void A_command_the_window_never_sent_gets_the_echo_the_screen_shows()
    {
        var model = new StreamModel();
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"<command-message>review</command-message>\n<command-name>/review</command-name>\n<command-args>main</command-args>"}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"Looks fine"}]}}"""));

        Assert.Equal(["you: /review main", "claude: Looks fine"], model.Lines.Select(line => line.Text));
        Assert.Equal([LineKind.UserEcho, LineKind.ClaudeReply], model.Lines.Select(line => line.Kind));
    }

    [Fact]
    public void The_first_requests_answer_lists_the_models_and_a_value_is_set_by_its_command()
    {
        // The fixture choices: the models with their efforts, before any message; /model and /effort with a value are
        // taken mid-run as messages, each printing one line, its output, and ringing the bell that says Done.
        var log = StreamReplay.Run("choices", out var model);

        Assert.Equal(14, model.Models.Count);
        var haiku = Assert.Single(model.Models, choice => choice.Value == "haiku");
        Assert.Equal("Haiku 5.5", haiku.Name);
        Assert.Equal(["low", "medium", "high", "xhigh", "max"], haiku.Efforts);
        Assert.Empty(Assert.Single(model.Models, choice => choice.Value == "claude-haiku-4-5-20251001").Efforts);
        Assert.Equal("claude-haiku-5-5", model.ModelInUse);
        Assert.Contains(model.Lines, line => line.Kind == LineKind.CommandOutput && line.Text.StartsWith("Set effort level to low", StringComparison.Ordinal));
        Assert.Equal(3, log.Count(entry => entry == "    the bell"));
    }

    [Fact]
    public void A_Claude_Code_that_does_not_answer_the_first_request_is_up_when_its_limit_has_passed()
    {
        // SM-4.10: Ready waits for the source to be up. Without an answer to the first request no mode is named until
        // the first turn; the window's limit then says it is up all the same.
        var model = new StreamModel();
        var changes = 0;
        model.Changed += () => changes++;
        Assert.False(model.Up);

        model.FirstRequestUnanswered();
        Assert.True(model.Up);
        Assert.Null(model.Mode);
        Assert.Equal(1, changes);
        model.FirstRequestUnanswered();
        Assert.Equal(1, changes);

        // A new run asks again.
        model.NewRun();
        Assert.False(model.Up);

        // A mode named is up by itself, and the limit then changes nothing.
        StreamReplay.Run("start", out var answered);
        Assert.True(answered.Up);
    }

    [Fact]
    public void The_record_of_an_answer_is_Claude_Codes_own_rows_and_no_reply()
    {
        var model = new StreamModel();
        model.AddAnswerRecord([ClaudeCodeTexts.AnsweredLabelText, "· Which colour? → Red"]);
        model.AddAnswerRecord([]);

        Assert.Equal([LineKind.AnswerRecord, LineKind.AnswerRecord], model.Lines.Select(line => line.Kind));
        Assert.All(model.Lines, line => Assert.True(line.Committed));
    }

    [Fact]
    public void A_command_sent_while_a_turn_runs_is_awaited_until_its_own_end()
    {
        // /model sent while Claude works: the running turn's end is the message's, with its bell, and the command's
        // own end, which counts no turn, comes after and rings once more for what it printed.
        var model = new StreamModel();
        var bells = 0;
        model.Bell += () => bells++;

        Assert.True(model.Send("hello"));
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"hello"}}"""));
        Assert.False(model.Send("/model haiku"));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":1}"""));
        Assert.Equal(1, bells);
        Assert.True(model.Working);

        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"Set model to haiku"}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":0}"""));
        Assert.Equal(2, bells);
        Assert.False(model.Working);
    }

    [Fact]
    public void A_line_with_a_value_of_another_kind_is_passed_over_and_never_thrown_on()
    {
        // A window reads the stream on a thread where an exception would end it with the conversation.
        foreach (var line in new[]
        {
            """{"type":"result","is_error":false,"num_turns":"three"}""",
            """{"type":"result","is_error":false,"queued_turn_count":null,"num_turns":null}""",
            """{"type":"stream_event","event":"text"}""",
            """{"type":"assistant","message":{"content":[{"type":"text","text":"cut \ud83d"}]}}""",
            """{"type":"assistant","message":"no object"}""",
            """{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":7}]}}""",
        })
        {
            var read = ClaudeCodeStream.Read(line);
            new StreamModel().Take(read);
        }
    }

    [Fact]
    public void A_turns_end_with_a_count_that_is_no_number_still_ends_the_turn()
    {
        // The reader's own TryGetInt32 throws on a null or a text: were such an end line passed over whole, Claude
        // would stay working for good. The count is 0; the end is an end.
        foreach (var end in new[]
        {
            """{"type":"result","subtype":"success","is_error":false,"queued_turn_count":null,"num_turns":null}""",
            """{"type":"result","subtype":"success","is_error":false,"num_turns":"three"}""",
        })
        {
            var read = ClaudeCodeStream.Read(end);
            Assert.True(read.Has(StreamKind.Ended));
            Assert.Equal(0, read.Turns);
            Assert.Equal(0, read.Queued);

            var model = new StreamModel();
            Assert.True(model.Send("hello"));
            model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
            model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"hello"}}"""));
            model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"hi"}]}}"""));
            Assert.True(model.Working);
            model.Take(read);
            Assert.False(model.Working);
        }
    }

    [Fact]
    public void A_message_written_after_a_command_that_runs_the_model_leaves_Claude_idle_when_both_have_ended()
    {
        // A skill, then a message before the skill's start line came: that start line sees a message waiting, so the
        // turn is no command's by its start; left so, its end would leave the command awaited, and Claude would work
        // for good. The command's own line, come back in the turn, makes the turn the command's.
        var model = new StreamModel();
        Assert.False(model.Send("/review"));
        Assert.True(model.Send("and then say hello"));
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"<command-message>review</command-message>\n<command-name>/review</command-name>"}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"Looks fine"}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":2}"""));
        // The message has not come back: its turn follows.
        Assert.True(model.Working);

        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"and then say hello"}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"hello"}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":1}"""));
        Assert.False(model.Working);
        Assert.Equal(0, model.QueuedMessages);
    }

    [Fact]
    public void A_message_that_comes_back_with_another_text_is_the_oldest_one_awaited()
    {
        // Claude Code may give a message back changed (it takes characters that are not seen out of a prompt). Found
        // by its text alone, it would stand twice in the conversation and stay awaited, Claude working for good.
        var model = new StreamModel();
        Assert.True(model.Send("first​ message"));
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"first message"}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"ok"}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":1}"""));

        Assert.False(model.Working);
        Assert.Single(model.Lines, line => line.Kind == LineKind.InputMarker);
        Assert.Equal("claude: ok", model.Lines[^1].Text);
    }

    [Fact]
    public void What_a_slash_command_printed_in_a_line_of_its_own_stands_under_its_echo()
    {
        // The fixture compact: /compact's own output comes back in the user's place, in Claude Code's tag. Under the
        // command's echo it is kept: a plain row, as a command's print that comes as a text.
        StreamReplay.Run("compact", out var model);
        var lines = model.Lines.Select(line => line.Text).ToList();
        var echo = lines.IndexOf("you: /compact");
        Assert.True(echo >= 0);
        var printed = lines.IndexOf("Compacted");
        Assert.True(printed > echo);
        Assert.Equal(LineKind.Plain, model.Lines[printed].Kind);

        // Outside a command of the window's it is nothing of the conversation's.
        var idle = new StreamModel();
        idle.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"<local-command-stdout>stray</local-command-stdout>"}}"""));
        Assert.DoesNotContain(idle.Lines, line => line.Text == "stray");
    }

    [Fact]
    public void Each_thing_asked_has_its_own_number_and_only_the_one_asked_now_still_waits()
    {
        // What a control of the window was shown for must still wait when its answer comes: the next request is the
        // model's at once, while the list of the one before stays in the window for a moment, and two requests can
        // read the same.
        var model = new StreamModel();
        var question = new Question("Claude asks to use Edit: notes.txt", [], [new QuestionOption("1", "No"), new QuestionOption("3", "Yes, once")]);
        Assert.False(model.StillAsks(model.Asked));

        model.Ask(question);
        var first = model.Asked;
        Assert.True(model.StillAsks(first));

        // Answered: nothing waits, and the number no longer answers anything.
        model.Answered();
        Assert.False(model.StillAsks(first));

        // The same question asked again is another request.
        model.Ask(question);
        var second = model.Asked;
        Assert.NotEqual(first, second);
        Assert.False(model.StillAsks(first));
        Assert.True(model.StillAsks(second));

        // The user's own words, and the way back to the list, are each their own.
        model.AskWords("Enter text for option 2 (Other), or Escape for the list:");
        var words = model.Asked;
        Assert.False(model.StillAsks(second));
        Assert.True(model.StillAsks(words));
        model.Ask(question);
        Assert.False(model.StillAsks(words));

        // Another request in place of a list of the window's own, with no answer between.
        var list = model.Asked;
        model.Ask(new Question("Choose the model", [], [new QuestionOption("1", "Default"), new QuestionOption("3", "Haiku")]));
        Assert.False(model.StillAsks(list));

        // A new run forgets what waited.
        var last = model.Asked;
        model.NewRun();
        Assert.False(model.StillAsks(last));
    }

    [Fact]
    public void A_reply_written_in_Markdown_keeps_its_headings_as_headings()
    {
        StreamReplay.Run("headings", out var model);

        // What the model wrote is its own; that it began with a heading and wrote a second one is what was asked of it.
        var reply = model.Lines.First(line => line.Kind == LineKind.ClaudeReply);
        // The first line is a heading: on the labelled row without its marks, a level under the exchange markers'.
        Assert.StartsWith("claude: ", reply.Text);
        Assert.DoesNotContain("#", reply.Text);
        Assert.InRange(reply.HeadingLevel, 2, 6);

        // A later heading keeps its marks, which the view hides when its option says so, and is one level deeper than its marks.
        var second = model.Lines.First(line => line.Kind == LineKind.Plain && line.HeadingLevel > 0);
        var marks = second.Text.TakeWhile(c => c == '#').Count();
        Assert.InRange(marks, 1, 5);
        Assert.Equal(marks + 1, second.HeadingLevel);
        Assert.Equal(second.Text[(marks + 1)..], second.BareText);

        // A line of the reply that is no heading is none, whatever it starts with.
        Assert.All(model.Lines.Where(line => line.Text.StartsWith("- ", StringComparison.Ordinal) || line.Text.StartsWith("```", StringComparison.Ordinal)), line => Assert.Equal(0, line.HeadingLevel));
    }

    [Theory]
    [InlineData("# One", 2)]
    [InlineData("## Two", 3)]
    [InlineData("###### Six", 6)]
    [InlineData("####### Seven marks are no heading", 0)]
    [InlineData("#NoSpace", 0)]
    [InlineData("#", 0)]
    [InlineData("Plain # text", 0)]
    public void A_line_is_a_heading_by_one_to_six_marks_and_a_space(string text, int level)
    {
        var model = new StreamModel();
        model.Take(ClaudeCodeStream.Read("{\"type\":\"assistant\",\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"first\\n" + text + "\"}]}}"));
        Assert.Equal(level, model.Lines[^1].HeadingLevel);
    }

    [Fact]
    public void The_mode_is_said_in_the_screens_words_and_a_change_is_announced()
    {
        var log = StreamReplay.Run("mode", out var model);
        Assert.Equal("accept edits on", model.Mode);
        // Set before any start line: the first mode known is no change.
        Assert.DoesNotContain(log, entry => entry.StartsWith("    announced:", StringComparison.Ordinal));

        var announced = new List<string>();
        var later = new StreamModel();
        later.Announcement += announced.Add;
        later.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        later.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"status","permissionMode":"plan"}"""));
        Assert.Equal("plan mode on", later.Mode);
        Assert.Equal(["plan mode on"], announced);
    }

    [Fact]
    public void The_model_keeps_Claude_Codes_own_name_of_the_mode_and_every_mode_the_run_was_in()
    {
        // What the window's mode key counts on from (ClaudeCodeStream.NextMode): the name in force, and the modes seen.
        var model = new StreamModel();
        Assert.Equal(string.Empty, model.ModeName);
        Assert.Empty(model.ModesSeen);

        model.Take(ClaudeCodeStream.Read("""{"type":"control_response","response":{"subtype":"success","request_id":"r","response":{"current_permission_mode":"auto"}}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"status","permissionMode":"default"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"status","permissionMode":"auto"}"""));
        Assert.Equal("auto", model.ModeName);
        Assert.Equal("auto mode on", model.Mode);
        Assert.Equal(["auto", "default"], model.ModesSeen);

        // A new run knows none of it.
        model.NewRun();
        Assert.Equal(string.Empty, model.ModeName);
        Assert.Empty(model.ModesSeen);
    }

    [Fact]
    public void A_turn_the_user_interrupted_says_so_in_a_word_and_rings_no_bell()
    {
        var log = StreamReplay.Run("interrupt", out var model);
        Assert.Contains("    announced: " + StreamModel.InterruptedWords, log);
        Assert.Contains(model.Lines, line => line.Kind == LineKind.System && line.Text == "System: Interrupted");
        // One bell in the recording: the second turn's, which ended well.
        Assert.Single(log, entry => entry == "    the bell");
        // A failure of the service is no interrupt.
        Assert.DoesNotContain(StreamReplay.Run("failure", out _), entry => entry.Contains(StreamModel.InterruptedWords, StringComparison.Ordinal));
    }

    // The states Claude Code tells of a message by its id (docs/axChatCloud/stream-mode.md SM-5.10), hand-made in the
    // order the recordings of 2026-12-05 show, for each rule the model follows with them.

    private const string IdA = "3f2a9c1e-5b7d-4e8f-9a0b-1c2d3e4f5a6b";
    private const string IdB = "7e6d5c4b-3a29-4180-8f7e-6d5c4b3a2918";

    private static StreamLine State(string id, string state, bool idle = false) => ClaudeCodeStream.Read(
        "{\"type\":\"command_lifecycle\",\"command_uuid\":\"" + id + "\",\"state\":\"" + state + "\"" + (idle ? ",\"idle\":true" : string.Empty) + "}");

    private static StreamLine StartWithStates() =>
        ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s","capabilities":["msg_lifecycle_v1"]}""");

    private static StreamLine CameBack(string id, string text, string origin = "human") => ClaudeCodeStream.Read(
        "{\"type\":\"user\",\"isReplay\":true,\"uuid\":\"" + id + "\",\"origin\":{\"kind\":\"" + origin + "\"},\"message\":{\"content\":\"" + text + "\"}}");

    private static StreamLine EndAnswering(params string[] ids) => ClaudeCodeStream.Read(
        "{\"type\":\"result\",\"subtype\":\"success\",\"is_error\":false,\"num_turns\":1,\"result\":\"ok\",\"user_message_uuids\":[" + string.Join(",", ids.Select(id => "\"" + id + "\"")) + "]}");

    private static StreamLine Reply(string text) => ClaudeCodeStream.Read("{\"type\":\"assistant\",\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"" + text + "\"}]}}");

    /// <summary>A model in a turn of the message <see cref="IdA"/>, with the states, a tool running; its events in <paramref name="log"/>.</summary>
    private static StreamModel InATurnWithStates(List<string> log)
    {
        var model = new StreamModel();
        model.Bell += () => log.Add("bell");
        model.ResponseStarted += () => log.Add("responding");
        model.MessageTaken += count => log.Add("taken " + count);
        model.MessageCancelled += () => log.Add("cancelled");
        Assert.True(model.Send("first", id: IdA));
        model.Take(State(IdA, "queued"));
        model.Take(State(IdA, "started"));
        model.Take(StartWithStates());
        model.Take(CameBack(IdA, "first"));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"tool_use","id":"c1","name":"Bash","input":{"command":"ping"}}]}}"""));
        return model;
    }

    [Fact]
    public void With_the_states_a_message_that_waited_is_taken_at_its_Started_and_said_at_the_next_line()
    {
        // The order of the recording mid-turn: the message's line comes back, then it is told started. Its block goes in
        // at Started, not when its line comes back; "Message taken" is said at the next line that is no state, before
        // the response to it starts.
        var log = new List<string>();
        var model = InATurnWithStates(log);
        Assert.True(model.Send("second", id: IdB));
        model.Take(State(IdB, "queued"));
        Assert.Equal(1, model.QueuedMessages);
        model.Take(ClaudeCodeStream.Read("""{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"c1","is_error":false}]}}"""));

        model.Take(CameBack(IdB, "second"));
        Assert.Equal(1, model.QueuedMessages);
        Assert.DoesNotContain(model.Lines, line => line.Text == "# Input 2");

        model.Take(State(IdB, "started"));
        Assert.Equal(0, model.QueuedMessages);
        Assert.Contains(model.Lines, line => line.Text == "# Input 2");
        Assert.DoesNotContain("taken 1", log);

        model.Take(Reply("second answer"));
        Assert.Equal(["responding", "taken 1", "responding"], log);
        model.Take(State(IdB, "completed"));
        model.Take(EndAnswering(IdA, IdB));
        model.Take(State(IdA, "completed"));
        Assert.Equal("bell", log[^1]);
        Assert.False(model.Working);
        Assert.Equal(1, model.Lines.Count(line => line.Text == "second"));
    }

    [Fact]
    public void With_the_states_Done_waits_for_the_end_that_leaves_no_message_awaited()
    {
        // The order of the recording while-writing: a message written while the reply is being written is told started
        // only after the first end, which names the first message alone. That end rings no bell and Claude works on;
        // the second turn's end rings it.
        var log = new List<string>();
        var model = InATurnWithStates(log);
        Assert.True(model.Send("second", id: IdB));
        model.Take(State(IdB, "queued"));
        model.Take(Reply("first answer"));

        model.Take(EndAnswering(IdA));
        Assert.DoesNotContain("bell", log);
        Assert.True(model.Working);
        Assert.Equal(1, model.QueuedMessages);

        model.Take(State(IdA, "completed"));
        model.Take(State(IdB, "started"));
        model.Take(StartWithStates());
        Assert.Equal("taken 1", log[^1]);
        model.Take(CameBack(IdB, "second"));
        model.Take(Reply("second answer"));
        model.Take(EndAnswering(IdB));
        Assert.Equal("bell", log[^1]);
        Assert.Single(log, entry => entry == "bell");
        Assert.False(model.Working);
    }

    [Fact]
    public void With_the_states_an_end_that_names_no_message_still_ends_the_wait_of_those_taken_up()
    {
        // A message told started belongs to the turn that runs: its end ends its wait whether or not the end line
        // names it (user_message_uuids), so that Done is said and Claude is idle.
        var log = new List<string>();
        var model = InATurnWithStates(log);
        model.Take(Reply("ok"));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":1,"result":"ok"}"""));
        Assert.Equal("bell", log[^1]);
        Assert.False(model.Working);
    }

    [Fact]
    public void A_message_cancelled_before_Claude_read_it_is_placed_with_a_line_that_says_so_and_is_no_longer_awaited()
    {
        // The recording cancel-waiting: the interrupt that cancels the waiting messages. The waiting message is told
        // cancelled before it was ever started: its block goes in with the line, "Message cancelled" is said, and at
        // the interrupted end Claude is idle (before the states it stayed working for good).
        var log = StreamReplay.Run("cancel-waiting", out var model);

        Assert.Single(log, entry => entry == "    a message cancelled");
        var texts = model.Lines.Select(line => line.Text).ToList();
        Assert.True(texts.IndexOf("System: " + StreamModel.CancelledLine) > texts.IndexOf("Reply with exactly: waiting one"));
        Assert.True(texts.IndexOf("Reply with exactly: waiting one") > texts.IndexOf("# Input 2"));
        Assert.Equal(LineKind.System, model.Lines.Single(line => line.Text == "System: " + StreamModel.CancelledLine).Kind);
        Assert.DoesNotContain("    the bell", log);
        Assert.False(model.Working);
        Assert.Equal(0, model.QueuedMessages);
        Assert.Equal("Message cancelled", StreamModel.CancelledWords);
    }

    [Fact]
    public void A_message_that_a_hook_blocked_is_said_and_written_with_the_hooks_reason_and_no_Done_follows()
    {
        // The recording prompt-blocked: the folder's UserPromptSubmit hook blocks the second of three messages. Claude
        // Code ends it well with no turn, and only the end's text says that Claude never read it: were that text not
        // read, the window would say Done and show nothing.
        var log = StreamReplay.Run("prompt-blocked", out var model);

        Assert.Single(log, entry => entry == "    announced: " + StreamModel.BlockedWords);
        Assert.Equal(2, log.Count(entry => entry == "    the bell"));
        var texts = model.Lines.Select(line => line.Text).ToList();
        var blocked = texts.IndexOf("System: Message blocked by a hook: The folder of the probe blocks this message.");
        Assert.True(blocked > texts.IndexOf("Reply with exactly: probe-blocked-word"));
        Assert.True(blocked < texts.IndexOf("# Input 3"));
        Assert.Equal(LineKind.System, model.Lines[blocked].Kind);
        Assert.False(model.Working);

        // The reason alone, on one line; the message written out again is left out. No reason: the words alone.
        Assert.Equal("first second", ClaudeCodeStream.BlockedReason("UserPromptSubmit operation blocked by hook:\nfirst\nsecond\n\nOriginal prompt: the message"));
        Assert.Equal(string.Empty, ClaudeCodeStream.BlockedReason("UserPromptSubmit operation blocked by hook:\n\nOriginal prompt: the message"));
        Assert.Null(ClaudeCodeStream.BlockedReason("ok"));
    }

    [Theory]
    [InlineData("discarded")]
    [InlineData("refused")]
    public void A_message_that_Claude_Code_will_not_run_is_no_longer_awaited_and_says_so(string word)
    {
        // Claude Code's two other ends of a message, by its own description of the state line (never recorded): the
        // session ended with it waiting, or declined it. Were the word not known, the message would stay awaited, the
        // window working for good.
        var log = new List<string>();
        var model = InATurnWithStates(log);
        model.Announcement += text => log.Add("announced: " + text);
        Assert.True(model.Send("second", id: IdB));
        model.Take(State(IdB, word));

        Assert.Equal(0, model.QueuedMessages);
        Assert.Contains("announced: Message not taken", log);
        var texts = model.Lines.Select(line => line.Text).ToList();
        Assert.True(texts.IndexOf("System: Message not taken, Claude did not read it") > texts.IndexOf("second"));
        model.Take(EndAnswering(IdA));
        Assert.Equal("bell", log[^1]);
        Assert.False(model.Working);

        // A word that is none of Claude Code's leaves the message awaited.
        var other = InATurnWithStates([]);
        Assert.True(other.Send("second", id: IdB));
        other.Take(State(IdB, "some-word-of-later"));
        Assert.Equal(1, other.QueuedMessages);
    }

    [Fact]
    public void A_message_cancelled_after_Claude_took_it_up_says_nothing_of_its_own()
    {
        // The recording interrupt: the interrupted message itself is told cancelled after its end; it was read, so no
        // line and no words but the interrupt's. A message told cancelled after its Started, before the end, the same.
        var log = StreamReplay.Run("interrupt", out var model);
        Assert.DoesNotContain("    a message cancelled", log);
        Assert.DoesNotContain(model.Lines, line => line.Text.Contains(StreamModel.CancelledLine, StringComparison.Ordinal));

        var events = new List<string>();
        var running = InATurnWithStates(events);
        running.Take(State(IdA, "cancelled"));
        Assert.DoesNotContain("cancelled", events);
        Assert.True(running.Working);
    }

    [Fact]
    public void With_the_states_a_message_come_back_is_the_users_only_by_an_id_the_window_wrote()
    {
        var log = new List<string>();
        var model = InATurnWithStates(log);

        // Another host's message, or a prompt Claude Code was given by something else: on record with its block, as a
        // message the model was never told of.
        model.Take(CameBack("0c1d2e3f-4a5b-4c6d-8e7f-9a0b1c2d3e4f", "from elsewhere", origin: "peer"));
        Assert.Equal(1, model.Lines.Count(line => line.Text == "from elsewhere"));
        Assert.Contains(model.Lines, line => line.Text == "# Input 2");

        // The window's own message, come back again after it was answered: nothing of it is placed twice.
        model.Take(Reply("ok"));
        model.Take(EndAnswering(IdA));
        model.Take(State(IdA, "completed"));
        var before = model.Lines.Count;
        model.Take(CameBack(IdA, "first"));
        Assert.Equal(before, model.Lines.Count);

        // Claude Code's notice of a task is a note whatever its text.
        model.Take(CameBack("0d1e2f3a-4b5c-4d6e-8f7a-9b0c1d2e3f4a", "a task ended", origin: "task-notification"));
        Assert.Equal(before, model.Lines.Count);
    }

    [Fact]
    public void A_state_word_not_known_leaves_the_message_awaited()
    {
        // A word that is none of Claude Code's today: nothing is known of what it means, so the message stays awaited.
        var log = new List<string>();
        var model = InATurnWithStates(log);
        Assert.True(model.Send("second", id: IdB));
        model.Take(State(IdB, "some-word-of-later"));
        Assert.Equal(1, model.QueuedMessages);
        Assert.True(model.Working);
    }

    [Theory]
    [InlineData("compact")]
    [InlineData("clear")]
    [InlineData("model")]
    [InlineData("choices")]
    [InlineData("custom-command")]
    public void A_slash_commands_states_never_leave_it_awaited(string name)
    {
        // A slash command is written with an id too, and Claude Code tells its states (queued, started, completed) as a
        // message's; the model waits on a command by its own end line alone, so its states change nothing.
        var log = StreamReplay.Run(name, out var model);
        var sent = log.Where(entry => entry.StartsWith("> message: ", StringComparison.Ordinal)).ToList();
        var command = sent.FindIndex(entry => entry.StartsWith("> message: /", StringComparison.Ordinal)) + 1;
        Assert.True(command > 0);
        Assert.Contains($"< Lifecycle message-{command} Started", log);
        Assert.Contains($"< Lifecycle message-{command} Completed", log);
        Assert.False(model.Working);
        Assert.Equal(0, model.QueuedMessages);
        Assert.Equal("    the bell", log.Last(entry => entry.StartsWith("    ", StringComparison.Ordinal) && !entry.StartsWith("    now:", StringComparison.Ordinal)));
    }

    [Fact]
    public void A_new_run_puts_a_message_never_taken_on_record_and_forgets_the_old_run()
    {
        var model = new StreamModel();
        Assert.True(model.Send("first"));
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        Assert.True(model.Send("second, while Claude works"));
        Assert.Equal(1, model.QueuedMessages);
        Assert.DoesNotContain(model.Lines, line => line.Text == "second, while Claude works");

        model.NewRun();

        // Its block, with the line that says why no reply follows; the message placed when it was sent gets none.
        var texts = model.Lines.Select(line => line.Text).ToList();
        Assert.Equal("System: " + StreamModel.NotRunLine, texts[texts.IndexOf("second, while Claude works") + 4]);
        Assert.Single(texts, text => text == "System: " + StreamModel.NotRunLine);
        Assert.False(model.Working);
        Assert.Null(model.Mode);
        Assert.Equal(0, model.QueuedMessages);
        Assert.Equal(string.Empty, model.Session);

        model.Clear();
        Assert.Empty(model.Lines);
        Assert.Equal(0, model.ExchangeCount);
    }

    [Fact]
    public void A_run_that_ended_leaves_nothing_awaited_for_the_next_start()
    {
        // Claude Code ended by itself while a message waited, and the next start does not go through a restart (the one
        // after a sign-in): the window ends the run in the model when the process ends (MainForm.StreamEnded), so the
        // next run's first message is placed at once, its end rings, and Claude is idle after it.
        var log = new List<string>();
        var model = InATurnWithStates(log);
        Assert.True(model.Send("second", id: IdB));
        model.Take(State(IdB, "queued"));
        model.NewRun();
        Assert.False(model.Working);
        Assert.Equal(0, model.QueuedMessages);

        Assert.True(model.Send("third", id: IdC));
        Assert.Contains(model.Lines, line => line.Text == "third");
        model.Take(State(IdC, "queued"));
        model.Take(State(IdC, "started"));
        model.Take(StartWithStates());
        model.Take(CameBack(IdC, "third"));
        model.Take(Reply("third answer"));
        model.Take(EndCounting(0, IdC));
        Assert.Equal("bell", log[^1]);
        Assert.False(model.Working);
        // The old run's id is no id of this run: its state changes nothing.
        model.Take(State(IdB, "started"));
        Assert.False(model.Working);
    }

    // Claude Code holds nothing of the window's (docs/axChatCloud/stream-mode.md SM-5.10): an end whose count of queued
    // turns is 0, a state line that says the session is idle, the answer to the window's interrupt. No recording holds
    // a message told queued at such a moment: the lines here are made in the test, in the recordings' shapes.

    private const string IdC = "5a4b3c2d-1e0f-4a9b-8c7d-6e5f4a3b2c1d";

    private static StreamLine EndCounting(int? queued, params string[] ids) => ClaudeCodeStream.Read(
        "{\"type\":\"result\",\"subtype\":\"success\",\"is_error\":false,\"num_turns\":1,\"result\":\"ok\""
        + (queued is { } count ? ",\"queued_turn_count\":" + count : ",\"queued_turn_count\":null")
        + ",\"user_message_uuids\":[" + string.Join(",", ids.Select(id => "\"" + id + "\"")) + "]}");

    private static StreamLine InterruptAnswer(params string[] stillQueued) => ClaudeCodeStream.Read(
        "{\"type\":\"control_response\",\"response\":{\"subtype\":\"success\",\"request_id\":\"r1\",\"response\":{\"still_queued\":["
        + string.Join(",", stillQueued.Select(id => "\"" + id + "\"")) + "]}}}");

    /// <summary>A model in the turn of <see cref="IdA"/> with <see cref="IdB"/> sent while it works and told queued; its events, the words too, in <paramref name="log"/>.</summary>
    private static StreamModel WithOneQueued(List<string> log)
    {
        var model = InATurnWithStates(log);
        model.Announcement += text => log.Add("announced: " + text);
        model.TurnSelfStarted += () => log.Add("self-started");
        Assert.True(model.Send("second", id: IdB));
        model.Take(State(IdB, "queued"));
        model.Take(Reply("first answer"));
        Assert.Equal(1, model.QueuedMessages);
        return model;
    }

    [Fact]
    public void An_end_that_counts_no_queued_turn_ends_a_message_told_queued_as_not_taken()
    {
        // Claude Code wrote an end whose count of queued turns is 0 while the window still awaits a message it told
        // queued and never started: Claude Code holds it no more. Without this the window would stay working for good.
        var log = new List<string>();
        var model = WithOneQueued(log);
        model.Take(EndCounting(0, IdA));

        Assert.False(model.Working);
        Assert.Equal(0, model.QueuedMessages);
        // The bell first, so that Done and the reply are heard before the words, then the words once.
        Assert.Equal(["bell", "announced: " + StreamModel.NotRunWords], log.TakeLast(2));
        var texts = model.Lines.Select(line => line.Text).ToList();
        Assert.Equal("System: " + StreamModel.NotRunLine, texts[texts.IndexOf("second") + 4]);
        Assert.True(texts.IndexOf("second") > texts.IndexOf("claude: first answer"));
        Assert.Equal(LineKind.System, model.Lines[^1].Kind);
    }

    [Fact]
    public void An_end_whose_count_says_nothing_or_counts_the_message_leaves_it_awaited()
    {
        // The count missing or null says nothing (SM-4.6 reads it as 0): the message waits on, as in the recording
        // while-writing, whose end counts the message as 1.
        foreach (var queued in new int?[] { null, 1 })
        {
            var log = new List<string>();
            var model = WithOneQueued(log);
            model.Take(EndCounting(queued, IdA));
            Assert.True(model.Working);
            Assert.Equal(1, model.QueuedMessages);
            Assert.DoesNotContain("bell", log);
            Assert.DoesNotContain("announced: " + StreamModel.NotRunWords, log);
        }

        // A message whose line Claude Code had not read when it wrote the end (no queued yet) is left alone.
        var unread = InATurnWithStates([]);
        Assert.True(unread.Send("second", id: IdB));
        unread.Take(Reply("first answer"));
        unread.Take(EndCounting(0, IdA));
        Assert.True(unread.Working);
        Assert.Equal(1, unread.QueuedMessages);

        // Without the states the count is never gone by: the recording while-writing-plain counts 0 with a message waiting.
        var plain = new StreamModel();
        Assert.True(plain.Send("first"));
        plain.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        Assert.True(plain.Send("second"));
        plain.Take(EndCounting(0));
        Assert.True(plain.Working);
        Assert.Equal(1, plain.QueuedMessages);
    }

    [Fact]
    public void A_line_that_says_the_session_is_idle_ends_a_message_told_queued_as_not_taken()
    {
        // An end that said nothing of its count leaves the message awaited; the state line after it that says the
        // session is idle ends it, rings the bell that end held back, and says the words. The idle line has the
        // recorded shape (interrupt, cancel-waiting, failure): a "cancelled" state line with idle.
        var log = new List<string>();
        var model = WithOneQueued(log);
        model.Take(EndCounting(null, IdA));
        Assert.DoesNotContain("bell", log);

        model.Take(State(IdA, "cancelled", idle: true));
        Assert.False(model.Working);
        Assert.Equal(0, model.QueuedMessages);
        Assert.Equal(["bell", "announced: " + StreamModel.NotRunWords], log.TakeLast(2));
        Assert.Single(model.Lines, line => line.Text == "System: " + StreamModel.NotRunLine);

        // An idle line with nothing told queued, as in the recordings interrupt, cancel-waiting and failure: nothing.
        var quiet = new List<string>();
        var idle = InATurnWithStates(quiet);
        idle.Take(Reply("ok"));
        idle.Take(EndCounting(0, IdA));
        var lines = idle.Lines.Count;
        idle.Take(State(IdA, "cancelled", idle: true));
        Assert.Equal(lines, idle.Lines.Count);
        Assert.Single(quiet, entry => entry == "bell");
    }

    [Fact]
    public void The_interrupts_answer_ends_a_message_told_queued_that_it_does_not_list_as_still_waiting()
    {
        // The recording interrupt-waiting lists the waiting message, which then runs: it stays awaited.
        var log = new List<string>();
        var listed = WithOneQueued(log);
        listed.Take(InterruptAnswer(IdB));
        Assert.Equal(1, listed.QueuedMessages);
        Assert.DoesNotContain("announced: " + StreamModel.NotRunWords, log);

        // An answer that lists none, while the turn runs: the message is not taken, and the turn's end says the rest.
        var running = new List<string>();
        var model = WithOneQueued(running);
        model.Take(InterruptAnswer());
        Assert.Equal(0, model.QueuedMessages);
        Assert.True(model.Working);
        Assert.Equal("announced: " + StreamModel.NotRunWords, running[^1]);
        Assert.DoesNotContain("bell", running);

        // The same between turns (Claude Code idle, the window still waiting): the bell rings, as at an end.
        var between = new List<string>();
        var idle = WithOneQueued(between);
        idle.Take(EndCounting(null, IdA));
        idle.Take(InterruptAnswer());
        Assert.False(idle.Working);
        Assert.Equal(["bell", "announced: " + StreamModel.NotRunWords], between.TakeLast(2));

        // An answer with no list (the first request's, a mode request's) changes nothing.
        var other = WithOneQueued([]);
        other.Take(ClaudeCodeStream.Read("""{"type":"control_response","response":{"subtype":"success","request_id":"r2","response":{}}}"""));
        Assert.Equal(1, other.QueuedMessages);
    }

    [Fact]
    public void A_message_ended_as_not_taken_that_Claude_Code_starts_after_all_is_taken_once()
    {
        // Should Claude Code tell started a message it said it held no more, the message is taken as any started one:
        // "Message taken", one block with no line that says it was not taken, its reply a reply, and the end that
        // answers it rings and leaves Claude idle. "Message not taken" was said and stays said.
        var log = new List<string>();
        var model = WithOneQueued(log);
        model.Take(EndCounting(0, IdA));
        Assert.False(model.Working);
        Assert.Single(model.Lines, line => line.Text == "System: " + StreamModel.NotRunLine);

        model.Take(State(IdB, "started"));
        Assert.DoesNotContain(model.Lines, line => line.Text == "System: " + StreamModel.NotRunLine);
        Assert.True(model.Working);
        model.Take(StartWithStates());
        Assert.Equal("taken 1", log[^1]);
        Assert.DoesNotContain("self-started", log);
        model.Take(CameBack(IdB, "second"));
        model.Take(Reply("second answer"));
        Assert.Equal("responding", log[^1]);
        model.Take(EndCounting(0, IdB));
        model.Take(State(IdB, "completed"));

        Assert.Equal("bell", log[^1]);
        Assert.False(model.Working);
        Assert.Equal(1, model.Lines.Count(line => line.Text == "second"));
        Assert.Contains(model.Lines, line => line.Text == "claude: second answer");
        Assert.Single(log, entry => entry == "announced: " + StreamModel.NotRunWords);
        Assert.DoesNotContain(model.Lines, line => line.Text == "System: " + StreamModel.NotRunLine);
        var texts = model.Lines.Select(line => line.Text).ToList();
        Assert.Equal("claude: second answer", texts[texts.IndexOf("second") + 4]);
    }

    [Fact]
    public void A_message_whose_line_came_back_is_never_ended_as_not_taken()
    {
        // The order of the recording mid-turn: the message told queued, its line come back, and its start 3 ms after.
        // An interrupt's answer that lists none still queued, come in that gap, finds Claude Code holding the message
        // in the running turn: it is not ended, and its start takes it up as any message.
        var log = new List<string>();
        var model = WithOneQueued(log);
        model.Take(ClaudeCodeStream.Read("""{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"c1","is_error":false}]}}"""));
        model.Take(CameBack(IdB, "second"));
        model.Take(InterruptAnswer());
        Assert.Equal(1, model.QueuedMessages);
        model.Take(State(IdB, "started"));
        model.Take(Reply("second answer"));
        Assert.Contains("taken 1", log);
        Assert.DoesNotContain("announced: " + StreamModel.NotRunWords, log);
        Assert.DoesNotContain(model.Lines, line => line.Text == "System: " + StreamModel.NotRunLine);

        // The same up to the answer, and then the run ends: Claude Code had the message, so its block goes in alone.
        var ended = WithOneQueued([]);
        ended.Take(CameBack(IdB, "second"));
        ended.Take(InterruptAnswer());
        ended.NewRun();
        Assert.Single(ended.Lines, line => line.Text == "second");
        Assert.DoesNotContain(ended.Lines, line => line.Text == "System: " + StreamModel.NotRunLine);
    }

    /// <summary>An end line with a count of queued turns of 0, by its kind (<paramref name="subtype"/>, whether it failed, how it ended, its turns, its text).</summary>
    private static StreamLine EndOfKind(string subtype, bool failed, string terminal, int turns, string result, params string[] ids) => ClaudeCodeStream.Read(
        "{\"type\":\"result\",\"subtype\":\"" + subtype + "\",\"is_error\":" + (failed ? "true" : "false") + ",\"terminal_reason\":\"" + terminal
        + "\",\"num_turns\":" + turns + ",\"result\":\"" + result + "\",\"queued_turn_count\":0,\"user_message_uuids\":["
        + string.Join(",", ids.Select(id => "\"" + id + "\"")) + "]}");

    [Fact]
    public void Only_the_end_of_a_models_turn_ends_a_message_by_its_count()
    {
        // A command's end, a failed end and a blocked end count 0 with a message told queued and never started: no
        // recording shows a message waiting through such an end, so its count ends nothing and the message waits on.
        // An interrupted end is a model's turn (the recording interrupt-waiting counts the message that waits).
        void StaysAwaited(StreamModel model, List<string> log)
        {
            Assert.True(model.Working);
            Assert.Equal(1, model.QueuedMessages);
            Assert.DoesNotContain("announced: " + StreamModel.NotRunWords, log);
            Assert.DoesNotContain(model.Lines, line => line.Text == "System: " + StreamModel.NotRunLine);
        }

        // The end of /compact (the recording compact: no turns, the command's id answered).
        var commandLog = new List<string>();
        var command = new StreamModel();
        command.Announcement += text => commandLog.Add("announced: " + text);
        Assert.False(command.Send("/compact", id: IdA));
        command.Take(State(IdA, "queued"));
        command.Take(State(IdA, "started"));
        Assert.True(command.Send("second", id: IdB));
        command.Take(State(IdB, "queued"));
        command.Take(EndOfKind("success", false, "completed", 0, string.Empty, IdA));
        StaysAwaited(command, commandLog);

        // A turn that failed (the recording failure's end).
        var failedLog = new List<string>();
        var failed = WithOneQueued(failedLog);
        failed.Take(EndOfKind("success", true, "api_error", 1, "There's an issue with the selected model.", IdA));
        StaysAwaited(failed, failedLog);

        // A message a hook blocked (the recording prompt-blocked: no turns, the hook's words).
        var blockedLog = new List<string>();
        var blocked = WithOneQueued(blockedLog);
        blocked.Take(EndOfKind("success", false, "completed", 0, "UserPromptSubmit operation blocked by hook:\\nThe folder blocks this message.\\n\\nOriginal prompt: first", IdA));
        Assert.Contains("announced: " + StreamModel.BlockedWords, blockedLog);
        StaysAwaited(blocked, blockedLog);

        // An interrupted end that counts 0 ends it.
        var interruptedLog = new List<string>();
        var interrupted = WithOneQueued(interruptedLog);
        interrupted.Take(EndOfKind("error_during_execution", true, "aborted_tools", 1, string.Empty, IdA));
        Assert.Equal(0, interrupted.QueuedMessages);
        Assert.Equal("announced: " + StreamModel.NotRunWords, interruptedLog[^1]);
    }

    [Fact]
    public void After_an_interrupted_end_a_message_ended_as_not_taken_rings_no_bell()
    {
        // An interrupted end rings no bell; the idle line after it that ends a message told queued rings none either,
        // and the words are said.
        var log = new List<string>();
        var model = WithOneQueued(log);
        model.Take(ClaudeCodeStream.Read(
            "{\"type\":\"result\",\"subtype\":\"error_during_execution\",\"is_error\":true,\"terminal_reason\":\"aborted_tools\",\"num_turns\":1,\"queued_turn_count\":null,\"user_message_uuids\":[\"" + IdA + "\"]}"));
        Assert.Equal("announced: " + StreamModel.InterruptedWords, log[^1]);
        Assert.True(model.Working);

        model.Take(State(IdA, "cancelled", idle: true));
        Assert.False(model.Working);
        Assert.Equal(0, model.QueuedMessages);
        Assert.Equal("announced: " + StreamModel.NotRunWords, log[^1]);
        Assert.DoesNotContain("bell", log);
    }

    [Fact]
    public void Without_the_states_a_message_given_back_as_a_list_of_texts_is_taken()
    {
        // Not recorded (the window writes one text): read as one message, the way by the texts finds it and places it
        // once, so that it is not awaited for good.
        var model = new StreamModel();
        Assert.True(model.Send("first"));
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        Assert.True(model.Send("second"));
        Assert.Equal(1, model.QueuedMessages);
        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":[{"type":"text","text":"second"}]}}"""));
        Assert.Equal(0, model.QueuedMessages);
        Assert.Single(model.Lines, line => line.Text == "second");
        model.Take(Reply("both"));
        model.Take(EndCounting(0));
        Assert.False(model.Working);
    }

    [Fact]
    public void Every_recording_agrees_with_the_rule_of_a_Claude_Code_that_holds_nothing()
    {
        // The rule rests on these: at every end line whose count of queued turns is a number, the count is the number of
        // messages the window awaits that Claude Code told queued and never started; at every state line that says the
        // session is idle, and every answer to an interrupt, none such is left but those the answer lists. Read off each
        // recording's own lines, apart from the model; a recording that disagreed would fail here before the rule is
        // trusted again. And no recording makes the model end a message as not taken.
        foreach (var name in StreamReplay.Cases())
        {
            var queued = new HashSet<string>(StringComparer.Ordinal);
            var started = new HashSet<string>(StringComparer.Ordinal);
            var over = new HashSet<string>(StringComparer.Ordinal);
            int Held(IEnumerable<string> listed) => queued.Count(id => !started.Contains(id) && !over.Contains(id) && !listed.Contains(id));

            foreach (var record in File.ReadLines(Path.Combine(StreamReplay.FixturesFolder(), name + ".jsonl")))
            {
                using var document = System.Text.Json.JsonDocument.Parse(record);
                var root = document.RootElement;
                if (root.GetProperty("k").GetString() != "out")
                {
                    continue;
                }

                var line = ClaudeCodeStream.Read(root.GetProperty("line").GetRawText());
                foreach (var part in line.Parts.Where(part => part.Kind == StreamKind.Lifecycle))
                {
                    switch (part.State)
                    {
                        case MessageState.Queued: queued.Add(part.MessageId); break;
                        case MessageState.Started: started.Add(part.MessageId); break;
                        case MessageState.Completed or MessageState.Cancelled or MessageState.NotRun: over.Add(part.MessageId); break;
                    }

                    if (part.Idle)
                    {
                        Assert.True(Held([]) == 0, $"{name}: a message told queued is still held at a line that says the session is idle");
                    }
                }

                if (line.StillQueuedListed)
                {
                    Assert.True(Held(line.StillQueued) == 0, $"{name}: a message told queued is held that the interrupt's answer does not list");
                }

                if (line.Has(StreamKind.Ended))
                {
                    if (line.QueuedCounted)
                    {
                        Assert.True(line.Queued == Held([]), $"{name}: an end counts {line.Queued} queued turns where {Held([])} messages told queued are held");
                    }

                    over.UnionWith(started);
                    over.UnionWith(line.Answered);
                }
            }

            Assert.DoesNotContain("    announced: " + StreamModel.NotRunWords, StreamReplay.Run(name, out _));
        }
    }

    [Fact]
    public void A_file_a_call_names_is_shortened_by_the_folder_the_model_was_last_told()
    {
        // A window keeps its model while its folder changes (SM-9.2): the folder is said with every start.
        static string Call(string id, string file) =>
            "{\"type\":\"assistant\",\"message\":{\"content\":[{\"type\":\"tool_use\",\"id\":\"" + id + "\",\"name\":\"Read\",\"input\":{\"file_path\":\"" + file.Replace("\\", "\\\\") + "\"}}]}}";

        var model = new StreamModel();
        model.Take(ClaudeCodeStream.Read(Call("1", @"C:\one\src\a.txt")));
        Assert.Equal(@"tool: Read (C:\one\src\a.txt)", model.Lines[^1].Text);

        model.WorksIn(@"C:\one");
        model.Take(ClaudeCodeStream.Read(Call("2", @"C:\one\src\a.txt")));
        Assert.Equal(@"tool: Read (src\a.txt)", model.Lines[^1].Text);

        // Another folder, given with its separator: the first is no longer cut off, the new one is.
        model.WorksIn(@"D:\two\");
        model.Take(ClaudeCodeStream.Read(Call("3", @"C:\one\src\a.txt")));
        Assert.Equal(@"tool: Read (C:\one\src\a.txt)", model.Lines[^1].Text);
        model.Take(ClaudeCodeStream.Read(Call("4", @"D:\two\b.txt")));
        Assert.Equal(@"tool: Read (b.txt)", model.Lines[^1].Text);

        model.WorksIn(null);
        model.Take(ClaudeCodeStream.Read(Call("5", @"D:\two\b.txt")));
        Assert.Equal(@"tool: Read (D:\two\b.txt)", model.Lines[^1].Text);
    }

    [Fact]
    public void A_reply_line_of_the_stream_is_final_when_it_is_there_and_is_spoken_while_Claude_works()
    {
        // The pass behind the spoken replies (Arrivals) holds a last line that is not final back while Claude works,
        // since such a line can still grow. A line of the stream cannot: it is spoken with the frame that brings it.
        var model = new StreamModel();
        var arrivals = new Arrivals();
        Assert.True(model.Send("hello"));
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"hello"}}"""));
        arrivals.Update(model.Lines, model.Working, ReplySpeechMode.All, toolCalls: false);

        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"First line.\nSecond line."}]}}"""));
        Assert.True(model.Working);
        var arrival = arrivals.Update(model.Lines, model.Working, ReplySpeechMode.All, toolCalls: false);

        Assert.True(arrival.NewLine);
        Assert.Equal(["claude: First line.", "Second line."], arrival.SpokenLines.Select(line => line.Text));

        // And not again with the turn's end.
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":1}"""));
        Assert.Null(arrivals.Update(model.Lines, model.Working, ReplySpeechMode.All, toolCalls: false).Speech);
    }

    [Fact]
    public void The_users_own_words_are_awaited_until_the_next_question_or_the_answer()
    {
        // After Other on a question of Claude's (stream-mode.md SM-7.5): no question is pending, Claude still waits,
        // and the row that asks for the words is the model's, which is what makes the window show its field.
        var model = new StreamModel();
        var changes = 0;
        model.Changed += () => changes++;
        var question = new Question("Which?", [], [new QuestionOption("1", "This"), new QuestionOption("2", "Other")]);

        model.Ask(question);
        Assert.False(model.AwaitsText);
        Assert.Null(model.TextPrompt);

        model.AskWords("Enter text for option 2 (Other), or Escape for the list:");
        Assert.True(model.AwaitsText);
        Assert.True(model.PromptPending);
        Assert.Null(model.PendingQuestion);
        Assert.Equal("Enter text for option 2 (Other), or Escape for the list:", model.TextPrompt);

        // Back to the list: the question is pending again, and no words are awaited.
        model.Ask(question);
        Assert.False(model.AwaitsText);
        Assert.Same(question, model.PendingQuestion);

        model.AskWords("Enter text for option 2 (Other), or Escape for the list:");
        model.Answered();
        Assert.False(model.AwaitsText);
        Assert.False(model.PromptPending);
        Assert.Null(model.TextPrompt);
        Assert.Equal(5, changes);

        // A new run forgets words that were awaited.
        model.AskWords("Enter text for option 2 (Other), or Escape for the list:");
        model.NewRun();
        Assert.False(model.AwaitsText);
        Assert.False(model.PromptPending);
    }

    [Fact]
    public void Nothing_sent_while_a_question_waits_gets_a_block()
    {
        var model = new StreamModel();
        model.Ask(new AxChatCloud.Core.Transcript.Question("Which?", [], []));
        Assert.False(model.Send("an answer"));
        Assert.False(model.Send("   "));
        // Once nothing waits, a message gets its block again.
        model.Answered();
        Assert.True(model.Send("a message"));
    }

    /// <summary>The answer to the first request, listing the commands the run takes (SM-5.8; measured 2026-11-26).</summary>
    private static StreamLine FirstAnswer(params string[] commands) =>
        ClaudeCodeStream.Read("{\"type\":\"control_response\",\"response\":{\"subtype\":\"success\",\"request_id\":\"r-1\",\"response\":{\"current_permission_mode\":\"default\",\"commands\":["
            + string.Join(",", commands.Select(name => "{\"name\":\"" + name + "\"}")) + "]}}}");

    /// <summary>
    /// A typed text, by the commands the run named (SM-5.8, SM-5.9; measured 2026-11-26 with the probe's cases
    /// command-lists and screen-commands): a command of Claude Code's own the run does not list is one of its screen
    /// alone, which the run would answer "isn't available in this environment"; a name it does not know at all goes
    /// to Claude as a message; a path is a message; a ! line is a shell line. Before the run has named its commands,
    /// every command counts as taken.
    /// </summary>
    [Fact]
    public void A_typed_text_is_told_by_the_commands_the_run_named()
    {
        var model = new StreamModel();
        Assert.Equal(TypedText.Command, model.TypedTextOf("/help"));

        model.Take(FirstAnswer("compact", "clear", "model", "context", "config"));
        Assert.Equal(["compact", "clear", "model", "context", "config"], model.Commands);
        Assert.Equal(TypedText.Command, model.TypedTextOf("/compact"));
        Assert.Equal(TypedText.Command, model.TypedTextOf("/model haiku"));
        Assert.Equal(TypedText.Command, model.TypedTextOf("/MODEL haiku"));
        // An alias of a listed command is taken by its name: /settings is /config.
        Assert.Equal(TypedText.Command, model.TypedTextOf("/settings"));
        Assert.Equal(TypedText.ScreenCommand, model.TypedTextOf("/help"));
        Assert.Equal(TypedText.ScreenCommand, model.TypedTextOf("  /rewind now"));
        Assert.Equal(TypedText.ScreenCommand, model.TypedTextOf("/login"));
        Assert.Equal(TypedText.UnknownCommand, model.TypedTextOf("/probe-no-such-command"));
        Assert.Equal(TypedText.Message, model.TypedTextOf("/tmp/notes.txt is empty"));
        Assert.Equal(TypedText.Message, model.TypedTextOf("/"));
        Assert.Equal(TypedText.Message, model.TypedTextOf("Run /help for me"));
        Assert.Equal(TypedText.ShellLine, model.TypedTextOf("!git status"));
        Assert.Equal("/rewind", StreamModel.CommandWord("  /rewind now"));
        // A typed /login opens the sign-in notice; /logout and a word are no sign-in.
        Assert.True(StreamModel.IsSignIn("/login"));
        Assert.True(StreamModel.IsSignIn("  /LOGIN "));
        Assert.False(StreamModel.IsSignIn("/logout"));
        Assert.False(StreamModel.IsSignIn("login"));

        // A new run forgets them.
        model.NewRun();
        Assert.Empty(model.Commands);
    }

    // The table of slash commands the typed text is read by.

    [Fact]
    public void Commands_are_found_by_name_with_or_without_arguments()
    {
        Assert.Equal("model", SlashCommands.Find("/model")?.Name);
        Assert.Equal("model", SlashCommands.Find("  /Model sonnet")?.Name);
        Assert.Null(SlashCommands.Find("model"));
        Assert.Null(SlashCommands.Find("/no-such-command"));
        Assert.Null(SlashCommands.Find("/"));
    }

    [Fact]
    public void Every_command_name_and_alias_is_listed_once()
    {
        var names = SlashCommands.All.SelectMany(c => c.Aliases.Prepend(c.Name)).ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        Assert.All(names, name => Assert.Matches("^[a-z][a-z-]*$", name));
        Assert.Equal("config", SlashCommands.Find("/settings")?.Name);
    }

    [Fact]
    public void Every_way_of_the_window_over_the_stream_is_given_to_a_command()
    {
        // SPEC.md FR-16.7: a typed /tasks runs F8's words, /help the keyboard shortcuts; /hooks is not yet supported.
        Assert.Equal(StreamWay.BackgroundWork, SlashCommands.Find("/tasks")?.Way);
        Assert.Equal(StreamWay.Shortcuts, SlashCommands.Find("/help")?.Way);
        Assert.Equal(StreamWay.None, SlashCommands.Find("/hooks")?.Way);
        var given = SlashCommands.All.Select(c => c.Way).ToHashSet();
        Assert.All(Enum.GetValues<StreamWay>(), way => Assert.Contains(way, given));
    }

    /// <summary>A name the run does not take, sent all the same, goes to Claude as a message (measured): it gets a message's block, and a command the run takes gets its echo.</summary>
    [Fact]
    public void A_name_the_run_does_not_take_is_sent_as_a_message()
    {
        var model = new StreamModel();
        model.Take(FirstAnswer("compact"));
        Assert.True(model.Send("/probe-no-such-command"));
        Assert.Equal(LineKind.InputMarker, model.Lines[0].Kind);

        var other = new StreamModel();
        other.Take(FirstAnswer("compact"));
        Assert.False(other.Send("/compact"));
        Assert.Equal("you: /compact", Assert.Single(other.Lines).Text);
    }

    /// <summary>
    /// What a tool printed (SM-4.11; the fixture tool-output, Claude Code 2.1.332): under its call, the first three lines
    /// and how many more, as the screen's preview rows, plain lines; a command that printed nothing shows what Claude
    /// Code gave back for it. The whole output is not kept: the lines shown and the count are all.
    /// </summary>
    [Fact]
    public void What_a_tool_printed_stands_under_its_call_with_the_count_of_the_rest()
    {
        StreamReplay.Run("tool-output", out var model);
        var lines = model.Lines.Select(line => line.Text).ToList();
        var seq = lines.IndexOf("tool: Bash (seq 1 12)");
        Assert.True(seq >= 0);
        Assert.Equal(["1", "2", "3", "… +9 lines", "tool: Bash (true)", "(Bash completed with no output)", "claude: listed"], lines.Skip(seq + 1));
        Assert.All(model.Lines.Skip(seq + 1).Take(4), line => Assert.Equal(LineKind.Plain, line.Kind));
        Assert.All(model.Lines.Skip(seq + 1).Take(4), line => Assert.Equal(0, line.HeadingLevel));
        // Nothing of the nine lines not shown is in the conversation.
        Assert.DoesNotContain("12", lines);
    }

    /// <summary>What a tool printed is never spoken, as the screen's preview rows are not: a reply ends at a tool's line, and the rows under it are no reply's (SPEC.md FR-7.4).</summary>
    [Fact]
    public void What_a_tool_printed_is_never_spoken_and_the_reply_after_it_is()
    {
        var model = new StreamModel();
        var arrivals = new Arrivals();
        model.Send("go");
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"go"}}"""));
        arrivals.Update(model.Lines, model.Working, ReplySpeechMode.All, toolCalls: true);

        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"Running it."},{"type":"tool_use","id":"c1","name":"Bash","input":{"command":"seq 1 5"}}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"c1","is_error":false,"content":"1\n2\n3\n4\n5"}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"Five lines."}]}}"""));
        var arrival = arrivals.Update(model.Lines, model.Working, ReplySpeechMode.All, toolCalls: true);

        Assert.Equal(["claude: Running it.", "tool: Bash (seq 1 5)", "claude: Five lines."], arrival.SpokenLines.Select(line => line.Text));
        Assert.Contains(model.Lines, line => line.Text == "… +2 lines");
    }

    /// <summary>Calls made together get their results in any order: each output goes under its own call, ahead of the next call's line.</summary>
    [Fact]
    public void Each_output_goes_under_its_own_call_when_calls_were_made_together()
    {
        var model = new StreamModel();
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"tool_use","id":"a","name":"Bash","input":{"command":"echo a"}},{"type":"tool_use","id":"b","name":"Bash","input":{"command":"echo b"}}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"b","is_error":false,"content":[{"type":"text","text":"bee"}]}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"a","is_error":false,"content":"ay\r\n"}]}}"""));

        Assert.Equal(["tool: Bash (echo a)", "ay", "tool: Bash (echo b)", "bee"], model.Lines.Select(line => line.Text));
    }

    /// <summary>A failed call keeps its first line under it; a refusal's words for the model alone are not shown.</summary>
    [Fact]
    public void A_failed_call_shows_its_first_line_and_a_refusals_words_are_not_shown()
    {
        var model = new StreamModel();
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"tool_use","id":"a","name":"Bash","input":{"command":"make"}},{"type":"tool_use","id":"b","name":"Write","input":{"file_path":"x.txt"}}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"a","is_error":true,"content":"Exit code 2\nmake: *** No rule\nstop"}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"b","is_error":true,"content":"The user refused this tool call. The user says: no"}]}}"""));

        Assert.Equal(["tool error: Bash (make)", "Exit code 2", "tool error: Write (x.txt)"], model.Lines.Select(line => line.Text));
    }

    /// <summary>
    /// A result whose call's line the conversation's cap has let go changes nothing: otherwise its rows would go in at
    /// the top of the conversation (a line not found is place -1, and the rows would go in after it).
    /// </summary>
    [Theory]
    [InlineData("""{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"a","is_error":false,"content":"late output"}]}}""")]
    [InlineData("""{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"a","is_error":true,"content":"late failure"}]}}""")]
    public void A_result_whose_calls_line_has_left_the_conversation_adds_nothing(string result)
    {
        var model = new StreamModel { MaxLines = 20 };
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"tool_use","id":"a","name":"Bash","input":{"command":"sleep 60"}}]}}"""));
        var call = model.Lines[0];
        for (var i = 0; i < 30; i++)
        {
            model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"more"}]}}"""));
        }

        Assert.DoesNotContain(call, model.Lines);
        var before = model.Lines.Select(line => line.Text).ToList();
        model.Take(ClaudeCodeStream.Read(result));
        Assert.Equal(before, model.Lines.Select(line => line.Text));
    }

    /// <summary>An error of the service's that names the sign-in command asks for the sign-in once for a turn (SM-6.2); another error does not.</summary>
    [Fact]
    public void An_error_that_asks_for_the_sign_in_is_raised_once_for_a_turn()
    {
        var model = new StreamModel();
        var asked = 0;
        model.SignInAsked += () => asked++;
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","claude_code_version":"2.1.332","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","is_api_error_message":true,"error":"authentication_failed","message":{"content":[{"type":"text","text":"Invalid API key · Please run /login"}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":true,"num_turns":1,"terminal_reason":"api_error","result":"Invalid API key · Please run /login"}"""));
        Assert.Equal(1, asked);
        Assert.Contains(model.Lines, line => line.Kind == LineKind.Error);

        // A failed end alone names it too; an error that names no sign-in raises nothing.
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","claude_code_version":"2.1.332","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":true,"num_turns":1,"terminal_reason":"api_error","result":"Not logged in · Please run /login"}"""));
        Assert.Equal(2, asked);
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","claude_code_version":"2.1.332","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","is_api_error_message":true,"error":"model_not_found","message":{"content":[{"type":"text","text":"Run --model to pick a different model."}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":true,"num_turns":1,"terminal_reason":"api_error","result":"Run --model to pick a different model."}"""));
        Assert.Equal(2, asked);
    }
}
