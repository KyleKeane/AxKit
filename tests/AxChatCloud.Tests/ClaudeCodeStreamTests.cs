using System.Text;
using System.Text.Json;
using AxChatCloud.Core.Streaming;

namespace AxChatCloud.Tests;

/// <summary>
/// Claude Code's non-interactive stream read down to neutral lines (<see cref="ClaudeCodeStream"/>), on lines of the
/// shapes measured with Claude Code 2.1.326 on 2026-11-17 (<c>tools/ClaudeProbe stream</c>), written here by hand with
/// neutral values; and the lines a host writes.
/// </summary>
public class ClaudeCodeStreamTests
{
    [Fact]
    public void The_first_line_says_the_process_is_up_with_its_version_and_mode()
    {
        var line = ClaudeCodeStream.Read("""{"type":"system","subtype":"init","claude_code_version":"2.1.326","permissionMode":"default","tools":["Bash"],"session_id":"s"}""");
        Assert.Equal([new StreamPart(StreamKind.Started, "", "", false)], line.Parts);
        Assert.Equal("2.1.326", line.Version);
        Assert.Equal("default", line.Mode);
    }

    [Fact]
    public void A_message_gives_its_blocks_in_order()
    {
        var line = ClaudeCodeStream.Read("""{"type":"assistant","message":{"role":"assistant","content":[{"type":"thinking","thinking":"hm"},{"type":"text","text":"I will look."},{"type":"tool_use","id":"t1","name":"Bash","input":{"command":"dir"}}]},"parent_tool_use_id":null}""");
        // A thinking block carries its text. A call carries its id, which pairs it with its result, and what it is about: here the command.
        Assert.Equal(
            [new StreamPart(StreamKind.Thinking, "hm", "", false), new StreamPart(StreamKind.Text, "I will look.", "", false), new StreamPart(StreamKind.ToolCall, "", "Bash", false) { Call = "t1", About = "dir" }],
            line.Parts);
        Assert.False(line.FromWorker);
        Assert.True(line.Has(StreamKind.ToolCall));
        Assert.False(line.Has(StreamKind.Ended));
    }

    [Theory]
    [InlineData("""{"command":"git status","description":"Show the state"}""", "git status")]
    [InlineData("""{"file_path":"C:\\work\\a.txt","content":"hi"}""", "C:\\work\\a.txt")]
    [InlineData("""{"pattern":"TODO","path":"src"}""", "TODO")]
    [InlineData("""{"description":"Find the tests","prompt":"Look for them","subagent_type":"Explore"}""", "Find the tests")]
    [InlineData("""{"command":"first line\nsecond line"}""", "first line")]
    [InlineData("""{"questions":[]}""", "")]
    public void A_call_says_what_it_is_about(string input, string about)
    {
        var line = ClaudeCodeStream.Read("{\"type\":\"assistant\",\"message\":{\"content\":[{\"type\":\"tool_use\",\"id\":\"c\",\"name\":\"X\",\"input\":" + input + "}]}}");
        Assert.Equal(about, Assert.Single(line.Parts).About);
    }

    [Fact]
    public void A_message_come_back_a_commands_print_and_a_line_in_the_users_place_are_told_apart()
    {
        // With the option that sends each message back: the host's own message, with its text.
        var back = ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"Reply with exactly: ok"}}""");
        Assert.Equal([new StreamPart(StreamKind.Message, "Reply with exactly: ok", "", false)], back.Parts);

        // What a slash command printed comes back the same way, inside Claude Code's tag.
        var printed = ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"<local-command-stdout>Compacted </local-command-stdout>"}}""");
        Assert.Equal([new StreamPart(StreamKind.CommandOutput, "Compacted", "", false)], printed.Parts);

        // The summary a compaction leaves is written in the user's place and is no message of theirs.
        var summary = ClaudeCodeStream.Read("""{"type":"user","isReplay":false,"isSynthetic":true,"message":{"content":"This session is being continued"}}""");
        Assert.Equal([new StreamPart(StreamKind.Note, ClaudeCodeStream.UserText, "", false)], summary.Parts);

        // The notice of a background task, replayed in the user's place inside a turn (2.1.334, the fixture
        // background-mid-turn), is a note and never a message; a message that only mentions the tag is a message.
        var notice = ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"<task-notification>\n<task-id>task-1</task-id>\n<status>completed</status>\n</task-notification>"}}""");
        Assert.Equal([new StreamPart(StreamKind.Note, ClaudeCodeStream.TaskNoticeText, "", false)], notice.Parts);
        var mention = ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"What is <task-notification>?"}}""");
        Assert.Equal(StreamKind.Message, Assert.Single(mention.Parts).Kind);
    }

    [Fact]
    public void A_failed_result_gives_its_first_line_but_not_the_words_meant_for_the_model()
    {
        var failed = ClaudeCodeStream.Read("""{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"c1","is_error":true,"content":"Exit code 1\nfatal: not a git repository"}]}}""");
        Assert.Equal([new StreamPart(StreamKind.ToolResult, "Exit code 1", "", true) { Call = "c1", Output = "Exit code 1\nfatal: not a git repository" }], failed.Parts);

        var blocks = ClaudeCodeStream.Read("""{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"c2","is_error":true,"content":[{"type":"text","text":"No such file"}]}]}}""");
        Assert.Equal("No such file", Assert.Single(blocks.Parts).Text);

        // The user refused or interrupted: Claude Code's own words to the model, and the relay's, are not shown again.
        var interrupted = ClaudeCodeStream.Read("""{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"c3","is_error":true,"content":"The user doesn't want to proceed with this tool use. The tool use was rejected. STOP what you are doing."}]}}""");
        Assert.Equal(string.Empty, Assert.Single(interrupted.Parts).Text);
        var refused = ClaudeCodeStream.Read("{\"type\":\"user\",\"message\":{\"content\":[{\"type\":\"tool_result\",\"tool_use_id\":\"c4\",\"is_error\":true,\"content\":\"" + ClaudeCodeStream.RefusedWords + "\"}]}}");
        Assert.Equal(string.Empty, Assert.Single(refused.Parts).Text);
        Assert.Equal(string.Empty, Assert.Single(refused.Parts).Output);
        Assert.Equal(string.Empty, Assert.Single(interrupted.Parts).Output);
        Assert.True(Assert.Single(refused.Parts).Error);

        // A result that did not fail gives no first line of an error, and all of what came back as its output
        // (SM-4.11), as a text or as the texts of its blocks.
        var fine = ClaudeCodeStream.Read("""{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"c5","content":"a whole file\nof two lines"}]}}""");
        Assert.Equal([new StreamPart(StreamKind.ToolResult, "", "", false) { Call = "c5", Output = "a whole file\nof two lines" }], fine.Parts);
        var fineBlocks = ClaudeCodeStream.Read("""{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"c6","content":[{"type":"text","text":"one"},{"type":"image"},{"type":"text","text":"two"}]}]}}""");
        Assert.Equal("one\ntwo", Assert.Single(fineBlocks.Parts).Output);
    }

    [Fact]
    public void The_work_in_the_background_is_listed_whole_and_only_by_its_own_note()
    {
        var two = ClaudeCodeStream.Read("""{"type":"system","subtype":"background_tasks_changed","tasks":[{"id":"t1","task_type":"local_bash","description":"Run the build"},{"id":"t2","task_type":"local_agent","description":"Find the tests","subagent_type":"Explore"},{"id":"t3"}]}""");
        Assert.Equal(
            [new StreamTask("t1", StreamTask.Shell, "Run the build", ""), new StreamTask("t2", StreamTask.AgentKind, "Find the tests", "Explore")],
            two.Tasks);

        var none = ClaudeCodeStream.Read("""{"type":"system","subtype":"background_tasks_changed","tasks":[]}""");
        Assert.NotNull(none.Tasks);
        Assert.Empty(none.Tasks);

        // Any other line says nothing of it, which is not the same as saying that nothing runs.
        Assert.Null(ClaudeCodeStream.Read("""{"type":"system","subtype":"task_started","task_id":"t1"}""").Tasks);
    }

    [Fact]
    public void An_end_line_counts_its_turns_and_the_services_error_is_no_reply()
    {
        Assert.Equal(2, ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":2}""").Turns);
        // A slash command Claude Code ran by itself: an end line that counts no turn.
        Assert.Equal(0, ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":0,"result":""}""").Turns);

        var error = ClaudeCodeStream.Read("""{"type":"assistant","is_api_error_message":true,"error":"model_not_found","message":{"content":[{"type":"text","text":"There's an issue with the selected model."}]}}""");
        Assert.True(Assert.Single(error.Parts).Error);
    }

    [Fact]
    public void A_window_starts_the_stream_with_its_options_its_questions_on_the_stream_and_then_the_users_own_arguments()
    {
        // docs/axChatCloud/stream-mode.md SM-4.2, SM-7.3: the stream's options, each message sent back, the permission
        // tool on the stream itself; the user's own arguments last, as they were given.
        var arguments = ClaudeCodeStream.StartArguments(null, ["--continue"]);
        Assert.Equal(
            ["-p", "--input-format", "stream-json", "--output-format", "stream-json", "--verbose", "--replay-user-messages",
                "--permission-prompt-tool", "stdio", "--continue"],
            arguments);
        Assert.Equal(ClaudeCodeStream.PermissionToolStdio, ClaudeCodeStream.StartArguments(null, ["words"])[8]);

        // The window's own model, in front of the user's arguments, and only when they name none.
        Assert.Equal(["--model", "haiku", "--resume", "id"], ClaudeCodeStream.StartArguments("haiku", ["--resume", "id"]).Skip(9));
        Assert.Equal(["--model", "opus"], ClaudeCodeStream.StartArguments("haiku", ["--model", "opus"]).Skip(9));
        Assert.Equal(["--continue"], ClaudeCodeStream.StartArguments(string.Empty, ["--continue"]).Skip(9));

        // axKit Tools (SPEC.md FR-9.7, every window while they are on): their file, under the option that takes every
        // word up to the next option, so an option follows it, whatever the user gave.
        var withTools = ClaudeCodeStream.StartArguments(null, ["words"], @"C:\data\claude-mcp.json");
        Assert.Equal(["--mcp-config", @"C:\data\claude-mcp.json", "--permission-prompt-tool", "stdio", "words"], withTools.Skip(7));
        Assert.Equal(ClaudeCodeStream.StartArguments(null, []), ClaudeCodeStream.StartArguments(null, [], string.Empty));
    }

    [Fact]
    public void A_command_that_runs_the_model_comes_back_as_its_tags_read_down_to_the_command()
    {
        // The fixture custom-command (2.1.332): the tags are read, never kept as a message's text.
        var back = ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"<command-message>probe-greet</command-message>\n<command-name>/probe-greet</command-name>"}}""");
        Assert.Equal([new StreamPart(StreamKind.Command, "/probe-greet", "", false)], back.Parts);

        var withArguments = ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"<command-message>review</command-message>\n<command-name>/review</command-name>\n<command-args> main </command-args>"}}""");
        Assert.Equal("/review main", Assert.Single(withArguments.Parts).Text);

        // A message of the user's that only mentions a tag is a message.
        var mention = ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"What does <command-name> mean?"}}""");
        Assert.Equal(StreamKind.Message, Assert.Single(mention.Parts).Kind);
    }

    [Fact]
    public void The_first_requests_answer_gives_the_models_and_a_start_line_the_model_in_use()
    {
        var answer = ClaudeCodeStream.Read("""{"type":"control_response","response":{"subtype":"success","request_id":"a-1","response":{"current_permission_mode":"default","models":[{"value":"haiku","displayName":"Haiku 5.5","description":"Fastest","supportedEffortLevels":["low","high"]},{"value":"old","displayName":"Old"},{"value":"two words"},{"displayName":"no value"},{"value":"x","supportedEffortLevels":["low","bad level"]}]}}}""");
        Assert.Equal(["haiku", "old", "x"], answer.Models.Select(model => model.Value));
        Assert.Equal(["low", "high"], answer.Models[0].Efforts);
        Assert.Empty(answer.Models[1].Efforts);
        // A level of more than one word is passed over: it is sent after its command as one word.
        Assert.Equal(["low"], answer.Models[2].Efforts);

        var start = ClaudeCodeStream.Read("""{"type":"system","subtype":"init","model":"claude-haiku-5-5","permissionMode":"default","session_id":"s"}""");
        Assert.Equal("claude-haiku-5-5", start.Model);
        Assert.Empty(ClaudeCodeStream.Read("""{"type":"result","subtype":"success"}""").Models);
    }

    [Theory]
    [InlineData("default", "acceptEdits")]
    [InlineData("acceptEdits", "plan")]
    [InlineData("plan", "default")]
    [InlineData("", "default")]
    [InlineData("a mode not known", "default")]
    public void The_mode_key_goes_round_the_three_modes_every_run_has(string current, string next)
    {
        Assert.Equal(next, ClaudeCodeStream.NextMode(current, []));
        // Seeing only those three changes nothing.
        Assert.Equal(next, ClaudeCodeStream.NextMode(current, ["default", "plan", "acceptEdits", ""]));
    }

    [Fact]
    public void The_mode_key_comes_back_to_a_mode_the_run_was_itself_in_and_to_no_other()
    {
        // stream-mode.md SM-5.4: the user's own settings put the run in auto mode, so the round holds it, after the
        // three every run has; the mode that asks nothing is in no round the run was never in.
        string[] seen = ["auto", "default"];
        Assert.Equal("acceptEdits", ClaudeCodeStream.NextMode("default", seen));
        Assert.Equal("auto", ClaudeCodeStream.NextMode("plan", seen));
        Assert.Equal("default", ClaudeCodeStream.NextMode("auto", seen));

        foreach (var current in new[] { "default", "acceptEdits", "plan", "auto" })
        {
            Assert.NotEqual("bypassPermissions", ClaudeCodeStream.NextMode(current, seen));
        }

        // A run the user started in the mode that asks nothing may come back to it.
        Assert.Equal("bypassPermissions", ClaudeCodeStream.NextMode("plan", ["bypassPermissions"]));
        Assert.Equal("default", ClaudeCodeStream.NextMode("bypassPermissions", ["bypassPermissions"]));
    }

    [Fact]
    public void An_end_line_of_a_turn_the_user_interrupted_is_told_from_a_failure()
    {
        var interrupted = ClaudeCodeStream.Read("""{"type":"result","subtype":"error_during_execution","is_error":true,"terminal_reason":"aborted_tools","num_turns":3}""");
        Assert.True(ClaudeCodeStream.Interrupted(interrupted));

        var failed = ClaudeCodeStream.Read("""{"type":"result","subtype":"error_during_execution","is_error":true,"terminal_reason":"api_error","num_turns":1}""");
        Assert.False(ClaudeCodeStream.Interrupted(failed));

        var well = ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"terminal_reason":"completed","num_turns":1}""");
        Assert.False(ClaudeCodeStream.Interrupted(well));
    }

    [Fact]
    public void A_windows_start_asks_no_less_than_the_users_own_Claude_Code()
    {
        // SM-7.2: axChatCloud names no permission mode and nothing that lets a tool run unasked; and the session is the
        // user's conversation, kept in Claude Code's store.
        var arguments = ClaudeCodeStream.StartArguments("haiku", [], "f.json");
        Assert.DoesNotContain("--permission-mode", arguments);
        Assert.DoesNotContain("--dangerously-skip-permissions", arguments);
        Assert.DoesNotContain("--allowedTools", arguments);
        Assert.DoesNotContain("--allowed-tools", arguments);
        Assert.DoesNotContain(ClaudeCodeStream.NoSessionOption, arguments);
        // Nor the option that keeps the user's own MCP servers out: this is the user's Claude Code.
        Assert.DoesNotContain(AxKit.Core.ClaudeCodeProgram.StrictMcpConfigOption, arguments);
    }

    [Fact]
    public void The_answer_to_the_first_request_names_the_mode_and_the_version_and_nothing_else_is_read()
    {
        Assert.Equal("""{"type":"control_request","request_id":"h0","request":{"subtype":"initialize"}}""", ClaudeCodeStream.InitializeLine("h0"));

        var answer = ClaudeCodeStream.Read("""{"type":"control_response","response":{"subtype":"success","request_id":"h0","response":{"current_permission_mode":"auto","claude_code_version":"2.1.327","account":{"email":"someone"},"commands":[{"name":"mine"}]}}}""");
        Assert.Equal([new StreamPart(StreamKind.Control, "h0", "", false)], answer.Parts);
        Assert.Equal("auto", answer.Mode);
        Assert.Equal("2.1.327", answer.Version);
        // The account is in the line and in nothing the reader gives. The commands' names are given (SM-5.8), as the
        // start line's are, and never logged as a list.
        Assert.Equal(["mine"], answer.Commands);
        Assert.Equal(string.Empty, answer.Session);

        // The answer to an interrupt names none of it.
        var plain = ClaudeCodeStream.Read("""{"type":"control_response","response":{"subtype":"success","request_id":"h1"}}""");
        Assert.Equal(string.Empty, plain.Mode);
        Assert.False(plain.Failed);
    }

    [Theory]
    [InlineData("default", "manual mode on")]
    [InlineData("acceptEdits", "accept edits on")]
    [InlineData("plan", "plan mode on")]
    [InlineData("auto", "auto mode on")]
    [InlineData("bypassPermissions", "bypass permissions on")]
    [InlineData("somethingNew", "somethingNew mode on")]
    [InlineData("", null)]
    public void The_permission_mode_is_said_in_the_screens_words(string mode, string? words)
    {
        Assert.Equal(words, ClaudeCodeStream.ModeWords(mode));
    }

    [Fact]
    public void A_tool_result_says_whether_it_failed_and_a_worker_line_says_so()
    {
        var refused = ClaudeCodeStream.Read("""{"type":"user","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"t1","is_error":true,"content":"no"}]},"parent_tool_use_id":null}""");
        Assert.Equal([new StreamPart(StreamKind.ToolResult, "no", "", true) { Call = "t1", Output = "no" }], refused.Parts);

        var worker = ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"from the agent"}]},"parent_tool_use_id":"t9"}""");
        Assert.True(worker.FromWorker);

        // The text of a user line is not Claude's: the host's own message, or Claude Code's note of an interrupt.
        var note = ClaudeCodeStream.Read("""{"type":"user","message":{"role":"user","content":[{"type":"text","text":"[Request interrupted]"}]}}""");
        Assert.Equal([new StreamPart(StreamKind.Note, "user text", "", false)], note.Parts);
        Assert.Equal(note.Parts, ClaudeCodeStream.Read("""{"type":"user","message":{"role":"user","content":"hello"}}""").Parts);
    }

    [Fact]
    public void The_last_line_of_a_turn_says_how_it_ended()
    {
        var ok = ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"result":"done","terminal_reason":"completed","permission_denials":[],"queued_turn_count":0,"num_turns":2}""");
        Assert.Equal([new StreamPart(StreamKind.Ended, "done", "", false)], ok.Parts);
        Assert.False(ok.Failed);
        Assert.Equal("completed", ok.Terminal);
        Assert.Equal(0, ok.Denials);

        var stopped = ClaudeCodeStream.Read("""{"type":"result","subtype":"error_during_execution","is_error":true,"terminal_reason":"aborted_tools","permission_denials":[{"tool_name":"Write"}],"queued_turn_count":1}""");
        Assert.True(stopped.Failed);
        Assert.Equal("aborted_tools", stopped.Terminal);
        Assert.Equal(1, stopped.Denials);
        Assert.Equal(1, stopped.Queued);
    }

    [Fact]
    public void A_control_answer_a_piece_and_a_note_are_told_apart()
    {
        var control = ClaudeCodeStream.Read("""{"type":"control_response","response":{"subtype":"success","request_id":"r1","response":{}}}""");
        Assert.Equal([new StreamPart(StreamKind.Control, "r1", "", false)], control.Parts);
        Assert.True(ClaudeCodeStream.Read("""{"type":"control_response","response":{"subtype":"error","request_id":"r2"}}""").Failed);

        var piece = ClaudeCodeStream.Read("""{"type":"stream_event","event":{"type":"content_block_delta","delta":{"type":"text_delta","text":"He"}},"parent_tool_use_id":null}""");
        Assert.Equal([new StreamPart(StreamKind.Delta, "He", "", false)], piece.Parts);

        Assert.Equal([new StreamPart(StreamKind.Note, "task_started", "", false)], ClaudeCodeStream.Read("""{"type":"system","subtype":"task_started"}""").Parts);
        Assert.Equal([new StreamPart(StreamKind.Note, "rate_limit_event", "", false)], ClaudeCodeStream.Read("""{"type":"rate_limit_event","rate_limit_info":{}}""").Parts);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json at all")]
    [InlineData("[1,2]")]
    [InlineData("\"text\"")]
    [InlineData("{\"type\":\"assistant\"}")]
    [InlineData("{\"type\":\"assistant\",\"message\":{\"content\":7}}")]
    [InlineData("{\"type\":\"result\"}")]
    public void What_is_not_understood_never_throws(string line)
    {
        var read = ClaudeCodeStream.Read(line);
        Assert.DoesNotContain(read.Parts, part => part.Kind is StreamKind.Text or StreamKind.ToolCall);
        _ = ClaudeCodeStream.ShapeOf(line);
    }

    [Fact]
    public void A_kind_of_line_or_block_not_known_is_passed_over_by_its_name()
    {
        Assert.Equal([new StreamPart(StreamKind.Unknown, "something_new", "", false)], ClaudeCodeStream.Read("""{"type":"something_new","x":1}""").Parts);
        var block = ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"new_block"},{"type":"text","text":"still read"}]}}""");
        Assert.Equal([new StreamPart(StreamKind.Unknown, "new_block", "", false), new StreamPart(StreamKind.Text, "still read", "", false)], block.Parts);
    }

    [Fact]
    public void A_shape_holds_names_and_keys_and_no_value()
    {
        var shape = ClaudeCodeStream.ShapeOf("""{"type":"assistant","uuid":"secret-id","message":{"role":"assistant","content":[{"type":"tool_use","name":"Bash","id":"t1","input":{"command":"private"}},{"type":"text","text":"private words"}]}}""");
        Assert.NotNull(shape);
        Assert.Equal("assistant", shape.Name);
        Assert.Equal(["message", "type", "uuid"], shape.Keys);
        Assert.Equal(["id", "input", "name", "type"], shape.Blocks["tool_use"]);
        Assert.Equal(["text", "type"], shape.Blocks["text"]);
        Assert.DoesNotContain("private", JsonSerializer.Serialize(shape));
        Assert.DoesNotContain("secret", JsonSerializer.Serialize(shape));

        Assert.Equal("system/init", ClaudeCodeStream.ShapeOf("""{"type":"system","subtype":"init"}""")!.Name);
        Assert.Equal("result/success", ClaudeCodeStream.ShapeOf("""{"type":"result","subtype":"success"}""")!.Name);
        Assert.Equal("stream_event/message_start", ClaudeCodeStream.ShapeOf("""{"type":"stream_event","event":{"type":"message_start"}}""")!.Name);
        Assert.Equal("control_response/success", ClaudeCodeStream.ShapeOf("""{"type":"control_response","response":{"subtype":"success"}}""")!.Name);
    }

    [Fact]
    public void A_users_message_is_one_line_whatever_it_holds()
    {
        var line = ClaudeCodeStream.UserLine("Say \"hi\"\nthen stop \\ here", "0b9e7a52-1c3d-4e5f-8a9b-0c1d2e3f4a5b");
        Assert.DoesNotContain('\n', line);
        using var document = JsonDocument.Parse(line);
        Assert.Equal("user", document.RootElement.GetProperty("type").GetString());
        Assert.Equal("user", document.RootElement.GetProperty("message").GetProperty("role").GetString());
        Assert.Equal("Say \"hi\"\nthen stop \\ here", document.RootElement.GetProperty("message").GetProperty("content").GetString());
    }

    /// <summary>
    /// The line the window writes for a message or a slash command (both go through it, MainForm's StreamMessage) carries
    /// the id the window made and the origin of a person, as the coordinator's trials of 2026-12-05 wrote it (Claude Code
    /// 2.1.334 then tells the message's state by that id; docs/axChatCloud/stream-mode.md SM-5.10).
    /// </summary>
    [Fact]
    public void The_line_the_window_writes_carries_its_id_and_a_persons_origin()
    {
        var id = ClaudeCodeStream.NewMessageId();
        Assert.True(Guid.TryParseExact(id, "D", out _));
        Assert.NotEqual(id, ClaudeCodeStream.NewMessageId());

        foreach (var text in new[] { "Reply with exactly: ok", "/compact" })
        {
            using var document = JsonDocument.Parse(ClaudeCodeStream.UserLine(text, id));
            var root = document.RootElement;
            Assert.Equal(id, root.GetProperty("uuid").GetString());
            Assert.Equal("human", root.GetProperty("origin").GetProperty("kind").GetString());
            Assert.Equal(["kind"], root.GetProperty("origin").EnumerateObject().Select(member => member.Name));
            Assert.Equal(text, root.GetProperty("message").GetProperty("content").GetString());
        }
    }

    [Fact]
    public void An_interrupt_carries_its_id()
    {
        using var document = JsonDocument.Parse(ClaudeCodeStream.InterruptLine("r7"));
        Assert.Equal("control_request", document.RootElement.GetProperty("type").GetString());
        Assert.Equal("r7", document.RootElement.GetProperty("request_id").GetString());
        Assert.Equal("interrupt", document.RootElement.GetProperty("request").GetProperty("subtype").GetString());
        Assert.False(document.RootElement.GetProperty("request").TryGetProperty("cancel_queued", out _));
    }

    [Fact]
    public void An_interrupt_that_cancels_the_waiting_messages_is_the_same_request_with_its_flag()
    {
        // The line the coordinator's trial 3 wrote (2026-12-05), with the window's own id.
        using var document = JsonDocument.Parse(ClaudeCodeStream.InterruptAndCancelLine("r8"));
        Assert.Equal("control_request", document.RootElement.GetProperty("type").GetString());
        Assert.Equal("r8", document.RootElement.GetProperty("request_id").GetString());
        var request = document.RootElement.GetProperty("request");
        Assert.Equal("interrupt", request.GetProperty("subtype").GetString());
        Assert.Equal(JsonValueKind.True, request.GetProperty("cancel_queued").ValueKind);
    }

    // ---- A message's states, told by its id (Claude Code 2.1.334, the coordinator's trials of 2026-12-05) ----

    private const string IdA = "3f2a9c1e-5b7d-4e8f-9a0b-1c2d3e4f5a6b";
    private const string IdB = "7e6d5c4b-3a29-4180-8f7e-6d5c4b3a2918";

    [Fact]
    public void A_lifecycle_line_gives_the_messages_id_its_state_and_whether_the_session_is_idle()
    {
        // The lines as trial 2 and 3 printed them, ids made up.
        static StreamPart Of(string line) => Assert.Single(ClaudeCodeStream.Read(line).Parts);

        var queued = Of("""{"type":"command_lifecycle","command_uuid":"3f2a9c1e-5b7d-4e8f-9a0b-1c2d3e4f5a6b","state":"queued","uuid":"11111111-2222-4333-8444-555555555555","session_id":"22222222-3333-4444-8555-666666666666","written_at":"2026-12-05T23:36:29.896Z"}""");
        Assert.Equal(new StreamPart(StreamKind.Lifecycle, "queued", "", false) { MessageId = IdA, State = MessageState.Queued }, queued);

        Assert.Equal(MessageState.Started, Of("""{"type":"command_lifecycle","command_uuid":"7e6d5c4b-3a29-4180-8f7e-6d5c4b3a2918","state":"started","uuid":"u","session_id":"s"}""").State);
        Assert.Equal(MessageState.Completed, Of("""{"type":"command_lifecycle","command_uuid":"7e6d5c4b-3a29-4180-8f7e-6d5c4b3a2918","state":"completed"}""").State);

        // The last of a turn the interrupt ended says that the session is idle.
        var cancelled = Of("""{"type":"command_lifecycle","command_uuid":"3f2a9c1e-5b7d-4e8f-9a0b-1c2d3e4f5a6b","state":"cancelled","idle":true,"uuid":"u","session_id":"s","written_at":"2026-12-05T23:38:46.629Z"}""");
        Assert.Equal(MessageState.Cancelled, cancelled.State);
        Assert.True(cancelled.Idle);
        Assert.Equal(IdA, cancelled.MessageId);

        // Claude Code's two words for a message it will not run in this session (its own description of the line; never recorded).
        Assert.Equal(MessageState.NotRun, Of("""{"type":"command_lifecycle","command_uuid":"x","state":"discarded"}""").State);
        Assert.Equal(MessageState.NotRun, Of("""{"type":"command_lifecycle","command_uuid":"x","state":"refused"}""").State);

        // A word not known here, a state missing, an idle that is no true, an id that is no text: read, never thrown on.
        var later = Of("""{"type":"command_lifecycle","command_uuid":"x","state":"some-word-of-later"}""");
        Assert.Equal(MessageState.Unknown, later.State);
        Assert.Equal("some-word-of-later", later.Text);
        var odd = Of("""{"type":"command_lifecycle","command_uuid":7,"state":null,"idle":"yes"}""");
        Assert.Equal(new StreamPart(StreamKind.Lifecycle, "", "", false), odd);
    }

    [Fact]
    public void A_user_line_gives_its_id_and_its_origins_kind()
    {
        // The window's own message come back (trial 2, line 23): its id and a person's origin.
        var back = ClaudeCodeStream.Read("""{"type":"user","message":{"role":"user","content":"Reply with exactly: second answer"},"session_id":"s","parent_tool_use_id":null,"uuid":"7e6d5c4b-3a29-4180-8f7e-6d5c4b3a2918","timestamp":"2026-12-05T23:36:51.400Z","isReplay":true,"origin":{"kind":"human"}}""");
        Assert.Equal([new StreamPart(StreamKind.Message, "Reply with exactly: second answer", "", false)], back.Parts);
        Assert.Equal(IdB, back.MessageId);
        Assert.Equal(MessageOrigin.Human, back.Origin);

        // A tool's result: an id of Claude Code's own, no origin.
        var result = ClaudeCodeStream.Read("""{"type":"user","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"c1","is_error":false,"content":"ok"}]},"parent_tool_use_id":null,"session_id":"s","uuid":"99999999-8888-4777-8666-555555555555"}""");
        Assert.Equal("99999999-8888-4777-8666-555555555555", result.MessageId);
        Assert.Equal(MessageOrigin.None, result.Origin);

        // Other kinds of the pages, and an origin with no kind as a text.
        Assert.Equal(MessageOrigin.Other, ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"origin":{"kind":"peer"},"message":{"content":"hi"}}""").Origin);
        Assert.Equal(MessageOrigin.None, ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"origin":{"kind":3},"message":{"content":"hi"}}""").Origin);
        Assert.Equal(MessageOrigin.None, ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"origin":"human","message":{"content":"hi"}}""").Origin);
    }

    [Fact]
    public void A_notice_written_in_the_users_place_is_told_by_its_origin_whatever_its_text()
    {
        // Trial 2, line 22: Claude Code's notice of a background task, with its origin.
        var notice = ClaudeCodeStream.Read("""{"type":"user","message":{"role":"user","content":"<task-notification>\n<task-id>task-1</task-id>\n<status>completed</status>\n</task-notification>"},"session_id":"s","parent_tool_use_id":null,"uuid":"u","timestamp":"t","isReplay":true,"origin":{"kind":"task-notification","producer":"session-task","runId":"r"}}""");
        Assert.Equal([new StreamPart(StreamKind.Note, ClaudeCodeStream.TaskNoticeText, "", false)], notice.Parts);
        Assert.Equal(MessageOrigin.TaskNotification, notice.Origin);

        // The same origin with a text that has no tag is a notice all the same.
        var untagged = ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"origin":{"kind":"task-notification"},"message":{"content":"The task ended."}}""");
        Assert.Equal([new StreamPart(StreamKind.Note, ClaudeCodeStream.TaskNoticeText, "", false)], untagged.Parts);

        // A person's message that begins with the tag is the person's: the origin decides; the tag only on a line
        // with no origin (A_message_come_back_..., above).
        var typed = ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"origin":{"kind":"human"},"message":{"content":"<task-notification> is a tag"}}""");
        Assert.Equal(StreamKind.Message, Assert.Single(typed.Parts).Kind);
    }

    [Fact]
    public void A_turns_end_names_the_messages_it_answered_and_the_count_still_waiting()
    {
        // Trial 2, line 28: one response answered A and B.
        var end = ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"result":"second answer","terminal_reason":"completed","num_turns":3,"queued_turn_count":0,"user_message_uuids":["3f2a9c1e-5b7d-4e8f-9a0b-1c2d3e4f5a6b","7e6d5c4b-3a29-4180-8f7e-6d5c4b3a2918"],"origin":{"kind":"human"}}""");
        Assert.Equal([IdA, IdB], end.Answered);
        Assert.Equal(0, end.Queued);

        Assert.Equal(2, ClaudeCodeStream.Read("""{"type":"result","subtype":"success","queued_turn_count":2,"user_message_uuids":[]}""").Queued);

        // Read only when there and of the right kind: never thrown on.
        var odd = ClaudeCodeStream.Read("""{"type":"result","subtype":"success","queued_turn_count":"2","user_message_uuids":"3f2a9c1e-5b7d-4e8f-9a0b-1c2d3e4f5a6b"}""");
        Assert.True(odd.Has(StreamKind.Ended));
        Assert.Empty(odd.Answered);
        Assert.Equal(0, odd.Queued);
        Assert.Equal([IdA], ClaudeCodeStream.Read("""{"type":"result","user_message_uuids":[null,5,"","3f2a9c1e-5b7d-4e8f-9a0b-1c2d3e4f5a6b"]}""").Answered);
        Assert.Empty(ClaudeCodeStream.Read("""{"type":"result","subtype":"success"}""").Answered);
    }

    [Fact]
    public void An_ends_count_of_waiting_messages_is_told_from_one_that_says_nothing()
    {
        // A count of 0 says that Claude Code holds no message; a missing or null count reads as 0 (SM-4.6) and says
        // nothing, which the model must tell apart (QueuedCounted).
        var none = ClaudeCodeStream.Read("""{"type":"result","subtype":"success","queued_turn_count":0}""");
        Assert.True(none.QueuedCounted);
        Assert.Equal(0, none.Queued);
        Assert.True(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","queued_turn_count":2}""").QueuedCounted);

        foreach (var silent in new[]
        {
            """{"type":"result","subtype":"success"}""",
            """{"type":"result","subtype":"success","queued_turn_count":null}""",
            """{"type":"result","subtype":"success","queued_turn_count":"0"}""",
            """{"type":"result","subtype":"success","queued_turn_count":-1}""",
            """{"type":"result","subtype":"success","queued_turn_count":0.5}""",
        })
        {
            var read = ClaudeCodeStream.Read(silent);
            Assert.True(read.Has(StreamKind.Ended));
            Assert.False(read.QueuedCounted, silent);
        }
    }

    [Fact]
    public void An_answer_says_whether_it_lists_the_messages_still_waiting()
    {
        // The answer to an interrupt lists them, also when none waits (the recordings interrupt and cancel-waiting); the
        // answer to the first request or to a mode request has no such list.
        Assert.True(ClaudeCodeStream.Read("""{"type":"control_response","response":{"subtype":"success","request_id":"r","response":{"still_queued":[]}}}""").StillQueuedListed);
        Assert.True(ClaudeCodeStream.Read("""{"type":"control_response","response":{"subtype":"success","request_id":"r","response":{"still_queued":["7e6d5c4b-3a29-4180-8f7e-6d5c4b3a2918"]}}}""").StillQueuedListed);
        Assert.False(ClaudeCodeStream.Read("""{"type":"control_response","response":{"subtype":"success","request_id":"r","response":{}}}""").StillQueuedListed);
        Assert.False(ClaudeCodeStream.Read("""{"type":"control_response","response":{"subtype":"success","request_id":"r"}}""").StillQueuedListed);
        Assert.False(ClaudeCodeStream.Read("""{"type":"control_response","response":{"subtype":"success","request_id":"r","response":{"still_queued":{}}}}""").StillQueuedListed);
    }

    [Fact]
    public void A_replayed_message_given_back_as_a_list_of_texts_is_one_message()
    {
        // Not seen in a recording (the window writes its content as one text): a Claude Code that gives the message back
        // as a list of texts gives the way without the states the text it finds the message by.
        var back = ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":[{"type":"text","text":"first part"},{"type":"text","text":"second part"}]}}""");
        Assert.Equal([new StreamPart(StreamKind.Message, "first part\nsecond part", "", false)], back.Parts);

        // Read as a text given back is: a notice of a task by its origin or tag, a command's print by its tag.
        var notice = ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"origin":{"kind":"task-notification"},"message":{"content":[{"type":"text","text":"a task ended"}]}}""");
        Assert.Equal([new StreamPart(StreamKind.Note, ClaudeCodeStream.TaskNoticeText, "", false)], notice.Parts);
        var printed = ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":[{"type":"text","text":"<local-command-stdout>Compacted</local-command-stdout>"}]}}""");
        Assert.Equal(StreamKind.CommandOutput, Assert.Single(printed.Parts).Kind);

        // Not a replay, a synthetic one, a list that holds a block of another kind, or an empty list: no message.
        Assert.Equal([new StreamPart(StreamKind.Note, "user text", "", false)], ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"isSynthetic":true,"message":{"content":[{"type":"text","text":"x"}]}}""").Parts);
        Assert.Equal([new StreamPart(StreamKind.Note, "user text", "", false)], ClaudeCodeStream.Read("""{"type":"user","message":{"content":[{"type":"text","text":"x"}]}}""").Parts);
        var mixed = ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":[{"type":"text","text":"x"},{"type":"image"}]}}""");
        Assert.DoesNotContain(mixed.Parts, part => part.Kind == StreamKind.Message);
        Assert.Empty(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":[]}}""").Parts);
    }

    [Fact]
    public void The_start_line_says_whether_message_states_are_told()
    {
        Assert.True(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","session_id":"s","capabilities":["interrupt_receipt_v1","msg_lifecycle_v1","lifecycle_idle_v1"]}""").MessageStates);
        Assert.False(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","session_id":"s","capabilities":["interrupt_receipt_v1"]}""").MessageStates);
        Assert.False(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","session_id":"s"}""").MessageStates);
        Assert.False(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","capabilities":"msg_lifecycle_v1"}""").MessageStates);
        Assert.Equal([ClaudeCodeStream.LifecycleCapability], ClaudeCodeStream.CapabilitiesRead);
    }

    [Fact]
    public void An_interrupts_answer_names_the_messages_still_waiting_and_those_cancelled()
    {
        // Trial 3, line 21, with a made-up id.
        var cancelled = ClaudeCodeStream.Read("""{"type":"control_response","response":{"subtype":"success","request_id":"host-1","response":{"still_queued":[],"cancelled":["7e6d5c4b-3a29-4180-8f7e-6d5c4b3a2918"]}}}""");
        Assert.Equal([new StreamPart(StreamKind.Control, "host-1", "", false)], cancelled.Parts);
        Assert.Empty(cancelled.StillQueued);
        Assert.Equal([IdB], cancelled.Cancelled);

        // A plain interrupt keeps the waiting message (the fixture interrupt-waiting).
        var kept = ClaudeCodeStream.Read("""{"type":"control_response","response":{"subtype":"success","request_id":"host-1","response":{"still_queued":["7e6d5c4b-3a29-4180-8f7e-6d5c4b3a2918"]}}}""");
        Assert.Equal([IdB], kept.StillQueued);
        Assert.Empty(kept.Cancelled);

        var odd = ClaudeCodeStream.Read("""{"type":"control_response","response":{"subtype":"success","request_id":"host-1","response":{"still_queued":{},"cancelled":7}}}""");
        Assert.Empty(odd.StillQueued);
        Assert.Empty(odd.Cancelled);
    }

    [Fact]
    public void The_permission_tools_answers()
    {
        using var asked = JsonDocument.Parse("""{"file_path":"a.txt","content":"hi"}""");
        using var allow = JsonDocument.Parse(ClaudeCodeStream.AllowAnswer(asked.RootElement));
        Assert.Equal("allow", allow.RootElement.GetProperty("behavior").GetString());
        Assert.Equal("a.txt", allow.RootElement.GetProperty("updatedInput").GetProperty("file_path").GetString());

        using var deny = JsonDocument.Parse(ClaudeCodeStream.DenyAnswer("The user said no."));
        Assert.Equal("deny", deny.RootElement.GetProperty("behavior").GetString());
        Assert.Equal("The user said no.", deny.RootElement.GetProperty("message").GetString());

        // A question of Claude's: the questions as asked, and the answer for each question's text; an answers field
        // that came with the input is replaced, not doubled.
        using var question = JsonDocument.Parse("""{"questions":[{"question":"Which colour?","header":"Colour","options":[{"label":"Red"},{"label":"Blue"}],"multiSelect":false}],"answers":{"old":"x"}}""");
        using var answered = JsonDocument.Parse(ClaudeCodeStream.QuestionAnswer(question.RootElement, new Dictionary<string, string> { ["Which colour?"] = "Blue" }));
        var updated = answered.RootElement.GetProperty("updatedInput");
        Assert.Equal(1, updated.GetProperty("questions").GetArrayLength());
        Assert.Equal("Blue", updated.GetProperty("answers").GetProperty("Which colour?").GetString());
        Assert.False(updated.GetProperty("answers").TryGetProperty("old", out _));
    }

    /// <summary>
    /// The start line also names the session and the slash commands the run takes (measured 2026-11-17: 68 of them,
    /// the user's own among them); a line of another kind names neither.
    /// </summary>
    [Fact]
    public void The_start_line_names_the_session_and_the_commands_the_run_takes()
    {
        var line = ClaudeCodeStream.Read("""{"type":"system","subtype":"init","claude_code_version":"2.1.326","permissionMode":"auto","session_id":"0000-1111","slash_commands":["compact","clear","model",7,""]}""");
        Assert.Equal("0000-1111", line.Session);
        Assert.Equal(["compact", "clear", "model"], line.Commands);

        var other = ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"session_id":"0000-1111"}""");
        Assert.Equal(string.Empty, other.Session);
        Assert.Empty(other.Commands);

        // A start line without the two keys, as an older Claude Code may write it, is still the start.
        var bare = ClaudeCodeStream.Read("""{"type":"system","subtype":"init","claude_code_version":"2.0.0"}""");
        Assert.True(bare.Has(StreamKind.Started));
        Assert.Equal(string.Empty, bare.Session);
        Assert.Empty(bare.Commands);
    }

    /// <summary>
    /// The answer to the first request lists the same commands as the start line, each an object with its name
    /// (measured 2026-11-26, the probe's case command-lists: 69 in both), so a window knows them before any message
    /// (SM-5.8). A name is kept without a slash; an entry without a name is passed over.
    /// </summary>
    [Fact]
    public void The_first_answer_lists_the_commands_the_run_takes()
    {
        var line = ClaudeCodeStream.Read("""{"type":"control_response","response":{"subtype":"success","request_id":"r-1","response":{"current_permission_mode":"default","commands":[{"name":"compact","description":"Shorten"},{"name":"/clear"},{"description":"no name"},"text",{"name":7}]}}}""");
        Assert.Equal(["compact", "clear"], line.Commands);

        var none = ClaudeCodeStream.Read("""{"type":"control_response","response":{"subtype":"success","request_id":"r-2","response":{"commands":"none"}}}""");
        Assert.Empty(none.Commands);
    }

    /// <summary>An error's words that name Claude Code's sign-in command ask for the sign-in (SM-6.2); others do not.</summary>
    [Fact]
    public void An_error_that_names_the_sign_in_command_asks_for_the_sign_in()
    {
        Assert.True(ClaudeCodeStream.AsksToSignIn("Invalid API key · Please run /login"));
        Assert.False(ClaudeCodeStream.AsksToSignIn("There's an issue with the selected model. Run --model to pick a different model."));
        Assert.False(ClaudeCodeStream.AsksToSignIn(string.Empty));
    }

    /// <summary>
    /// A refusal with the user's words (SM-7.4) comes back as the call's failed result; like a bare refusal, those words
    /// are for the model, and the reader shows nothing of them under the call: the window keeps its own line of them.
    /// </summary>
    [Fact]
    public void A_refusal_with_words_is_not_shown_again_as_the_result()
    {
        var words = ClaudeCodeStream.RefusedWithWords("  Use the other folder ");
        Assert.Equal("The user refused this tool call. The user says: Use the other folder", words);
        var line = ClaudeCodeStream.Read("{\"type\":\"user\",\"message\":{\"content\":[{\"type\":\"tool_result\",\"tool_use_id\":\"c-1\",\"is_error\":true,\"content\":" + JsonSerializer.Serialize(words) + "}]}}");
        var result = Assert.Single(line.Parts);
        Assert.True(result.Error);
        Assert.Equal(string.Empty, result.Text);
    }

    /// <summary>
    /// Measured 2026-11-17 with the slash commands /compact and /clear written as messages: a status note says
    /// compacting and a later one says nothing, a note marks the boundary, and a line of a kind of its own says that
    /// the conversation was emptied. A status note can name the permission mode now in force.
    /// </summary>
    [Fact]
    public void A_status_note_says_what_claude_code_does_and_a_reset_is_a_note_of_its_own()
    {
        var compacting = ClaudeCodeStream.Read("""{"type":"system","subtype":"status","status":"compacting","session_id":"s"}""");
        Assert.Equal([new StreamPart(StreamKind.Note, "status", "", false)], compacting.Parts);
        Assert.Equal("compacting", compacting.Status);
        Assert.Equal(string.Empty, compacting.Mode);

        var over = ClaudeCodeStream.Read("""{"type":"system","subtype":"status","status":null,"permissionMode":"acceptEdits","session_id":"s"}""");
        Assert.Equal(string.Empty, over.Status);
        Assert.Equal("acceptEdits", over.Mode);

        var boundary = ClaudeCodeStream.Read("""{"type":"system","subtype":"compact_boundary","compact_metadata":{"trigger":"manual","pre_tokens":100}}""");
        Assert.Equal([new StreamPart(StreamKind.Note, "compact_boundary", "", false)], boundary.Parts);
        Assert.Equal(string.Empty, boundary.Status);

        var reset = ClaudeCodeStream.Read("""{"type":"conversation_reset","session_id":"s2"}""");
        Assert.Equal([new StreamPart(StreamKind.Note, "conversation_reset", "", false)], reset.Parts);
    }

    /// <summary>
    /// The user's "always": the call runs, and a rule of the session's alone lets the same tool run from then on
    /// (measured 2026-11-17: two writes, asked about once). Never a rule written to a settings file.
    /// </summary>
    [Fact]
    public void An_always_answer_allows_the_call_and_adds_a_rule_of_the_session_alone()
    {
        using var asked = JsonDocument.Parse("""{"file_path":"a.txt","content":"hi"}""");
        using var always = JsonDocument.Parse(ClaudeCodeStream.AlwaysAnswer(asked.RootElement, "Write"));
        Assert.Equal("allow", always.RootElement.GetProperty("behavior").GetString());
        Assert.Equal("a.txt", always.RootElement.GetProperty("updatedInput").GetProperty("file_path").GetString());
        var updates = always.RootElement.GetProperty("updatedPermissions");
        Assert.Equal(1, updates.GetArrayLength());
        Assert.Equal("addRules", updates[0].GetProperty("type").GetString());
        Assert.Equal("allow", updates[0].GetProperty("behavior").GetString());
        Assert.Equal("session", updates[0].GetProperty("destination").GetString());
        Assert.Equal(1, updates[0].GetProperty("rules").GetArrayLength());
        Assert.Equal("Write", updates[0].GetProperty("rules")[0].GetProperty("toolName").GetString());
        Assert.False(updates[0].GetProperty("rules")[0].TryGetProperty("ruleContent", out _));
    }

    [Fact]
    public void A_mode_request_carries_its_id_and_the_mode()
    {
        using var document = JsonDocument.Parse(ClaudeCodeStream.ModeLine("r9", "acceptEdits"));
        Assert.Equal("control_request", document.RootElement.GetProperty("type").GetString());
        Assert.Equal("r9", document.RootElement.GetProperty("request_id").GetString());
        Assert.Equal("set_permission_mode", document.RootElement.GetProperty("request").GetProperty("subtype").GetString());
        Assert.Equal("acceptEdits", document.RootElement.GetProperty("request").GetProperty("mode").GetString());
    }

    /// <summary>
    /// The answer that allows a call hands the call's input back, and must not grow on the way: written with the
    /// encoder's own defaults, every character outside ASCII and every quote mark, angle bracket, ampersand and plus
    /// sign would become six characters, a large call's answer would pass the frame's limit, and the user's yes would
    /// come back as "the window could not be reached".
    /// </summary>
    [Fact]
    public void An_answer_that_hands_the_input_back_is_no_longer_than_the_input_needs()
    {
        // A question that just fits the frame: a file's content of words outside ASCII, with marks a page would escape.
        var content = string.Concat(Enumerable.Repeat("naïve café <b>&</b> 'x' + ü ", 20_000));
        var question = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { tool_name = "Write", tool_use_id = "t1", input = new { file_path = "a.txt", content } },
            new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        Assert.True(question.Length < AxChatCloud.Core.Hooks.HookFrame.MaxBody);

        var ask = ClaudeCodeStream.ReadAsk(question)!;
        foreach (var answer in new[] { ClaudeCodeStream.AllowAnswer(ask.Input), ClaudeCodeStream.AlwaysAnswer(ask.Input, ask.Tool) })
        {
            Assert.True(Encoding.UTF8.GetByteCount(answer) < AxChatCloud.Core.Hooks.HookFrame.MaxBody, $"{Encoding.UTF8.GetByteCount(answer)} bytes for a question of {question.Length}");
            Assert.Contains("naïve café <b>&</b> 'x' + ü", answer, StringComparison.Ordinal);
            Assert.True(AskRelay.IsAnswer(answer));
            using var read = JsonDocument.Parse(answer);
            Assert.Equal(content, read.RootElement.GetProperty("updatedInput").GetProperty("content").GetString());
        }

        // A line is still one line: a line break in a text is written as its escape.
        Assert.DoesNotContain('\n', ClaudeCodeStream.UserLine("one\ntwo", ClaudeCodeStream.NewMessageId()));
    }

    /// <summary>
    /// One depth for a question and its answer, wherever they are read or written (<see cref="ClaudeCodeStream.AskDepth"/>):
    /// the relay reads Claude Code's request to 1024 levels: were the window to read the question only to the parser's
    /// own 64, a call nested deeper than that would be refused in the window with the user never asked.
    /// </summary>
    [Fact]
    public void A_call_nested_deeper_than_the_parsers_own_limit_is_read_and_answered()
    {
        const int levels = 200;
        var nested = string.Concat(Enumerable.Repeat("{\"a\":", levels)) + "1" + new string('}', levels);
        var question = Encoding.UTF8.GetBytes("{\"tool_name\":\"mcp__notes__save\",\"tool_use_id\":\"t1\",\"input\":{\"title\":\"x\",\"tree\":" + nested + "}}");

        var ask = ClaudeCodeStream.ReadAsk(question);
        Assert.NotNull(ask);
        var allow = ClaudeCodeStream.AllowAnswer(ask.Input);
        Assert.True(AskRelay.IsAnswer(allow));
        Assert.Contains(nested, allow, StringComparison.Ordinal);
    }

    /// <summary>
    /// Words meant for the model alone are hidden only on a result that failed, which a refusal's and an interrupt's
    /// is: a call that went well and printed a text beginning with the same words is shown as any other (were the
    /// first words alone to decide, such a file's content would not be shown).
    /// </summary>
    [Fact]
    public void A_result_that_went_well_is_shown_whatever_its_first_words()
    {
        var printed = ClaudeCodeStream.Read("{\"type\":\"user\",\"message\":{\"content\":[{\"type\":\"tool_result\",\"tool_use_id\":\"c5\",\"is_error\":false,\"content\":\"" + ClaudeCodeStream.RefusedWords + " So says the note.\"}]}}");
        var part = Assert.Single(printed.Parts);
        Assert.False(part.Error);
        Assert.Equal(ClaudeCodeStream.RefusedWords + " So says the note.", part.Output);

        var refused = ClaudeCodeStream.Read("{\"type\":\"user\",\"message\":{\"content\":[{\"type\":\"tool_result\",\"tool_use_id\":\"c6\",\"is_error\":true,\"content\":\"" + ClaudeCodeStream.RefusedWords + "\"}]}}");
        Assert.Equal(string.Empty, Assert.Single(refused.Parts).Output);
    }

    // ---- Claude Code's questions on the stream itself (stream-mode.md SM-7.3; measured with 2.1.334 on 2026-12-16) ----

    /// <summary>A question as Claude Code 2.1.334 wrote it for a shell command (the probe's case control-suggested-shell), its texts the test's own.</summary>
    private const string ShellQuestion = """{"type":"control_request","request_id":"q-1","request":{"subtype":"can_use_tool","tool_name":"Bash","display_name":"Bash","input":{"command":"git init","description":"Make a repository"},"tool_use_id":"toolu_1","description":"Make a repository","decision_reason":"This command changes the folder","decision_reason_type":"other","permission_suggestions":[{"type":"addRules","rules":[{"toolName":"Bash","ruleContent":"git init:*"}],"behavior":"allow","destination":"localSettings"}]}}""";

    [Fact]
    public void A_question_on_the_stream_is_read_down_with_its_id_who_asks_and_what_is_suggested()
    {
        var line = ClaudeCodeStream.Read(ShellQuestion);
        Assert.Equal([new StreamPart(StreamKind.Asked, "q-1", "Bash", false)], line.Parts);
        var ask = line.Ask!;
        Assert.Equal("Bash", ask.Tool);
        Assert.Equal("toolu_1", ask.Call);
        Assert.Equal("git init", ask.About);
        Assert.False(ask.HookAsks);
        Assert.Equal("This command changes the folder", ask.Reason);
        var suggestion = Assert.Single(ask.Suggestions);
        Assert.Equal(SuggestionKind.AddRules, suggestion.Kind);
        Assert.Equal(SuggestionPlace.LocalSettings, suggestion.Place);
        Assert.Equal([new AskRule("Bash", "git init:*")], suggestion.Rules);
        Assert.Equal("Bash(git init:*)", ClaudeCodeStream.RuleText(suggestion.Rules[0]));
        // Kept as it came, to be given back unchanged.
        Assert.Equal(JsonValueKind.Array, ask.Suggested.ValueKind);
        Assert.Contains("\"ruleContent\":\"git init:*\"", ask.Suggested.GetRawText(), StringComparison.Ordinal);

        // A hook's question (hook-ask-control): by its reason's kind, or by the hook's event alone.
        var hook = ClaudeCodeStream.Read("""{"type":"control_request","request_id":"q-2","request":{"subtype":"can_use_tool","tool_name":"Write","input":{"file_path":"a.txt","content":"x"},"tool_use_id":"t","decision_reason":"why","decision_reason_type":"hook","decision_reason_hook_event":"PreToolUse","decision_reason_hook_source":"settings"}}""").Ask!;
        Assert.True(hook.HookAsks);
        Assert.Equal("why", hook.Reason);
        Assert.Empty(hook.Suggestions);
        Assert.Equal(JsonValueKind.Undefined, hook.Suggested.ValueKind);
        Assert.True(ClaudeCodeStream.Read("""{"type":"control_request","request_id":"q-3","request":{"subtype":"can_use_tool","tool_name":"Write","input":{},"decision_reason_hook_event":"PreToolUse"}}""").Ask!.HookAsks);
    }

    [Fact]
    public void A_question_that_does_not_read_is_still_a_question_by_its_id_and_one_without_an_id_is_none()
    {
        // No tool, or a text that is no text: answered no by the window, the user not asked.
        foreach (var request in new[] { """{"subtype":"can_use_tool","input":{}}""", """{"subtype":"can_use_tool","tool_name":"Bash","input":{"command":"cut \ud83d"}}""" })
        {
            var line = ClaudeCodeStream.Read("{\"type\":\"control_request\",\"request_id\":\"q-9\",\"request\":" + request + "}");
            Assert.Equal(StreamKind.Asked, Assert.Single(line.Parts).Kind);
            Assert.Equal("q-9", line.Parts[0].Text);
            Assert.Null(line.Ask);
        }

        Assert.Equal(StreamKind.Unknown, Assert.Single(ClaudeCodeStream.Read("""{"type":"control_request","request":{"subtype":"can_use_tool","tool_name":"Bash","input":{}}}""").Parts).Kind);
        // Another request of Claude Code's is none of the window's.
        Assert.Equal(StreamKind.Unknown, Assert.Single(ClaudeCodeStream.Read("""{"type":"control_request","request_id":"r","request":{"subtype":"hook_callback"}}""").Parts).Kind);
        // An id or a request of another kind: no question, nothing to answer.
        Assert.Equal(StreamKind.Unknown, Assert.Single(ClaudeCodeStream.Read("""{"type":"control_request","request_id":7,"request":{"subtype":"can_use_tool","tool_name":"Bash","input":{}}}""").Parts).Kind);
        Assert.Equal(StreamKind.Unknown, Assert.Single(ClaudeCodeStream.Read("""{"type":"control_request","request_id":{"id":"q"},"request":{"subtype":"can_use_tool","tool_name":"Bash","input":{}}}""").Parts).Kind);
        Assert.Equal(StreamKind.Unknown, Assert.Single(ClaudeCodeStream.Read("""{"type":"control_request","request_id":"q","request":"can_use_tool"}""").Parts).Kind);
        Assert.Equal(StreamKind.Unknown, Assert.Single(ClaudeCodeStream.Read("""{"type":"control_request","request_id":"q","request":["can_use_tool"]}""").Parts).Kind);
    }

    /// <summary>
    /// A text that cannot be decoded, a lone half of a surrogate pair, anywhere in the question (the second reader,
    /// 2026-12-16): the question is not read, and so answered no unasked, never thrown on later at Explain or at a yes.
    /// </summary>
    [Theory]
    [InlineData("""{"subtype":"can_use_tool","tool_name":"Write","input":{"file_path":"a.txt","content":"half \ud83d"}}""")]
    [InlineData("""{"subtype":"can_use_tool","tool_name":"Write","input":{"file_path":"a.txt","more":{"deep":["x","\udc00"]}}}""")]
    [InlineData("""{"subtype":"can_use_tool","tool_name":"Write","input":{"\ud83d":"x"}}""")]
    [InlineData("""{"subtype":"can_use_tool","tool_name":"Bash","input":{"command":"x"},"permission_suggestions":[{"type":"addRules","rules":[{"toolName":"Bash","ruleContent":"half \ud83d"}],"behavior":"allow","destination":"session"}]}""")]
    [InlineData("""{"subtype":"can_use_tool","tool_name":"Bash","input":{"command":"x"},"permission_suggestions":[{"type":"addDirectories","directories":["C:\\\ud83d"],"destination":"session"}]}""")]
    public void A_question_with_a_text_that_does_not_decode_is_not_read(string request)
    {
        var line = ClaudeCodeStream.Read("{\"type\":\"control_request\",\"request_id\":\"q-8\",\"request\":" + request + "}");
        Assert.Equal(StreamKind.Asked, Assert.Single(line.Parts).Kind);
        Assert.Equal("q-8", line.Parts[0].Text);
        Assert.Null(line.Ask);
    }

    [Fact]
    public void A_question_over_its_bound_is_not_read()
    {
        string Line(int length)
        {
            const string Start = """{"type":"control_request","request_id":"q-7","request":{"subtype":"can_use_tool","tool_name":"Write","input":{"file_path":"a.txt","content":""" + "\"";
            const string End = "\"}}}";
            return Start + new string('a', length - Start.Length - End.Length) + End;
        }

        Assert.NotNull(ClaudeCodeStream.Read(Line(ClaudeCodeStream.AskLimit)).Ask);
        var over = ClaudeCodeStream.Read(Line(ClaudeCodeStream.AskLimit + 1));
        Assert.Equal(new StreamPart(StreamKind.Asked, "q-7", string.Empty, false), Assert.Single(over.Parts));
        Assert.Null(over.Ask);
    }

    [Fact]
    public void A_question_nested_deeper_than_the_parsers_own_limit_comes_on_the_stream_and_is_read()
    {
        const int levels = 200;
        var nested = string.Concat(Enumerable.Repeat("{\"a\":", levels)) + "1" + new string('}', levels);
        var line = ClaudeCodeStream.Read("{\"type\":\"control_request\",\"request_id\":\"q-4\",\"request\":{\"subtype\":\"can_use_tool\",\"tool_name\":\"mcp__notes__save\",\"input\":{\"tree\":" + nested + "}}}");
        Assert.NotNull(line.Ask);
        Assert.Contains(nested, ClaudeCodeStream.AnswerLine("q-4", ClaudeCodeStream.AllowAnswer(line.Ask.Input)), StringComparison.Ordinal);
    }

    [Fact]
    public void A_question_taken_back_is_read_with_its_id()
    {
        // Measured (control-interrupt): on an interrupt while the question waits.
        var line = ClaudeCodeStream.Read("""{"type":"control_cancel_request","request_id":"q-1"}""");
        Assert.Equal([new StreamPart(StreamKind.AskWithdrawn, "q-1", "", false)], line.Parts);
        Assert.Equal(StreamKind.Unknown, Assert.Single(ClaudeCodeStream.Read("""{"type":"control_cancel_request"}""").Parts).Kind);
    }

    [Fact]
    public void An_answer_goes_back_as_a_control_response_for_the_questions_id_with_the_answer_inside()
    {
        var ask = ClaudeCodeStream.Read(ShellQuestion).Ask!;
        var line = ClaudeCodeStream.AnswerLine("q-1", ClaudeCodeStream.AllowWithSuggested(ask.Input, ask.Suggested));
        Assert.DoesNotContain('\n', line);
        using var document = JsonDocument.Parse(line);
        var root = document.RootElement;
        Assert.Equal("control_response", root.GetProperty("type").GetString());
        var response = root.GetProperty("response");
        Assert.Equal("success", response.GetProperty("subtype").GetString());
        Assert.Equal("q-1", response.GetProperty("request_id").GetString());
        var answer = response.GetProperty("response");
        Assert.Equal("allow", answer.GetProperty("behavior").GetString());
        Assert.Equal("git init", answer.GetProperty("updatedInput").GetProperty("command").GetString());
        // What Claude Code suggested, given back unchanged.
        Assert.Equal(ask.Suggested.GetRawText(), answer.GetProperty("updatedPermissions").GetRawText());

        using var no = JsonDocument.Parse(ClaudeCodeStream.AnswerLine("q-2", ClaudeCodeStream.DenyAnswer(ClaudeCodeStream.NotReadWords)));
        Assert.Equal(ClaudeCodeStream.NotReadWords, no.RootElement.GetProperty("response").GetProperty("response").GetProperty("message").GetString());
    }

    [Theory]
    [InlineData("addRules", "addRules")]
    [InlineData("rm -rf C:\\", "(another word)")]
    [InlineData("", "(another word)")]
    public void A_word_of_Claude_Codes_reaches_the_log_only_when_it_is_a_plain_word(string word, string logged)
    {
        Assert.Equal(logged, ClaudeCodeStream.LogWord(word));
    }
}
