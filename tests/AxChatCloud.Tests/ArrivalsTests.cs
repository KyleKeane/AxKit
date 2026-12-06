using AxChatCloud.Core.Streaming;
using AxChatCloud.Core.Transcript;
using AxKit.Core.Transcript;

namespace AxChatCloud.Tests;

/// <summary>
/// The pass behind the tick (FR-7.8) and Speak replies as they arrive (FR-7.4): a tick for every change that adds a
/// line from Claude, and one utterance per change made of the reply lines that became final, in the chosen mode, and
/// of the tool calls when asked for; nothing twice, nothing from tool output or Claude Code's record of an answer.
/// The rules are read on lines made here and, at the end, over the stream's recordings. The tests that fed the
/// screen's recordings went with the screen on 2026-12-04; their rules that the stream keeps are the lines-made tests.
/// </summary>
public class ArrivalsTests
{
    private static Line Marker(int id) => new(id, LineKind.OutputMarker, "# Output 1 Reply from Claude");

    private static Line Reply(int id, string text) => new(id, LineKind.ClaudeReply, text) { Committed = true };

    private static Line Row(int id, string text) => new(id, LineKind.Plain, text) { Committed = true };

    [Fact]
    public void A_reply_made_final_in_one_pass_is_one_utterance_and_first_lines_takes_its_head()
    {
        List<Line> lines = [Marker(1), Reply(2, "claude: What Blue Is"), Row(3, "Blue is a primary color."), Row(4, "- It is calm.")];

        Assert.Equal("claude: What Blue Is. Blue is a primary color. - It is calm.", new Arrivals().Update(lines, working: false, ReplySpeechMode.All, toolCalls: false).Speech);
        Assert.Equal("claude: What Blue Is", new Arrivals().Update(lines, working: false, ReplySpeechMode.FirstLines, toolCalls: false).Speech);
        Assert.Null(new Arrivals().Update(lines, working: false, ReplySpeechMode.None, toolCalls: false).Speech);
    }

    [Fact]
    public void An_error_row_is_spoken_like_a_reply_in_both_modes_and_never_with_none()
    {
        // The login lapsed: Claude's whole answer is one error: row, and the turn said Sent, Responding and Done
        // without a word of it (2026-10-16).
        const string error = "error: API Error: 401 Invalid API key · Please run /login";
        List<Line> lines = [Marker(1), new(2, LineKind.Error, error) { Committed = true }];

        Assert.Equal(error, new Arrivals().Update(lines, working: false, ReplySpeechMode.All, toolCalls: false).Speech);
        Assert.Equal(error, new Arrivals().Update(lines, working: false, ReplySpeechMode.FirstLines, toolCalls: false).Speech);
        Assert.Null(new Arrivals().Update(lines, working: false, ReplySpeechMode.None, toolCalls: false).Speech);
    }

    [Fact]
    public void A_thinking_row_is_spoken_with_its_label_where_a_reply_is_and_never_with_none()
    {
        // A thinking block with text is spoken wherever a reply is, its label first, so that it is known for what it is:
        // in first lines its labelled row, in all lines its rows, then the reply after it.
        List<Line> lines = [Marker(1), new(2, LineKind.Thinking, "thinking: The user wants the answer.") { Committed = true }, Row(3, "Short is best."), Reply(4, "claude: Four.")];

        Assert.Equal("thinking: The user wants the answer. Short is best. claude: Four.", new Arrivals().Update(lines, working: false, ReplySpeechMode.All, toolCalls: false).Speech);
        Assert.Equal("thinking: The user wants the answer. claude: Four.", new Arrivals().Update(lines, working: false, ReplySpeechMode.FirstLines, toolCalls: false).Speech);
        Assert.Null(new Arrivals().Update(lines, working: false, ReplySpeechMode.None, toolCalls: false).Speech);
    }

    [Fact]
    public void The_lines_behind_the_speech_come_with_it_and_a_commands_print_loses_its_backticks()
    {
        var arrivals = new Arrivals();
        var lines = new List<Line>
        {
            new(1, LineKind.OutputMarker, "claude"),
            new(2, LineKind.ClaudeReply, "claude: Hello."),
            new(3, LineKind.Tool, "tool: Bash (ls)"),
        };
        var arrival = arrivals.Update(lines, working: false, ReplySpeechMode.All, toolCalls: true);
        Assert.NotNull(arrival.Speech);
        Assert.Equal([2, 3], arrival.SpokenLines.Select(line => line.Id));
        Assert.Equal("claude: Hello.", Arrivals.SpokenText(lines[1]));
        Assert.Equal("tool: Bash (ls)", Arrivals.SpokenText(lines[2]));
        Assert.Equal("Use /model to change it", Arrivals.SpokenText(new Line(4, LineKind.CommandOutput, "Use `/model` to change it")));
    }

    [Fact]
    public void What_was_remembered_about_trimmed_lines_is_forgotten()
    {
        var arrivals = new Arrivals();
        var lines = Enumerable.Range(1, 50).Select(i => new Line(i, i == 1 ? LineKind.OutputMarker : LineKind.ClaudeReply, $"claude: line {i}")).ToList();
        arrivals.Update(lines, working: false, ReplySpeechMode.All, toolCalls: false);
        var remembered = arrivals.Remembered;
        Assert.True(remembered >= 49);

        // The oldest tenth trimmed from the front (FR-3.6): the entries for those lines go, and the rest stay.
        arrivals.Update(lines.Skip(5).ToList(), working: false, ReplySpeechMode.All, toolCalls: false);
        Assert.Equal(remembered - 4, arrivals.Remembered);
    }

    [Fact]
    public void A_reply_written_again_later_in_the_same_exchange_is_not_spoken_again()
    {
        var arrivals = new Arrivals();
        List<Line> lines = [Marker(1), Reply(2, "claude: The messages never arrived.")];
        Assert.Equal("claude: The messages never arrived.", arrivals.Update(lines, working: true, ReplySpeechMode.All, toolCalls: false).Speech);

        // The same words as a new line of the same exchange, then the last message.
        lines.Add(Reply(3, "claude: The messages never arrived."));
        lines.Add(Reply(4, "claude: All done."));
        Assert.Equal("claude: All done.", arrivals.Update(lines, working: false, ReplySpeechMode.All, toolCalls: false).Speech);

        // The next exchange starts afresh: the same words in a new reply are spoken.
        lines.Add(new Line(5, LineKind.OutputMarker, "# Output 2 Reply from Claude"));
        lines.Add(Reply(6, "claude: All done."));
        Assert.Equal("claude: All done.", arrivals.Update(lines, working: false, ReplySpeechMode.All, toolCalls: false).Speech);
    }

    [Fact]
    public void The_last_line_waits_until_another_line_follows_or_claude_is_idle()
    {
        var arrivals = new Arrivals();
        // A line not yet committed while Claude works may still grow.
        List<Line> lines = [Marker(1), new(2, LineKind.ClaudeReply, "claude: Looking at the file.")];
        Assert.Null(arrivals.Update(lines, working: true, ReplySpeechMode.All, toolCalls: false).Speech);

        // A tool row after it makes it final; the tool row itself is spoken only when asked for.
        lines.Add(new Line(3, LineKind.Tool, "tool: Read (a.txt)"));
        Assert.Equal("claude: Looking at the file.", arrivals.Update(lines, working: true, ReplySpeechMode.All, toolCalls: false).Speech);

        // The closing message becomes final when Claude is idle.
        lines.Add(new Line(4, LineKind.ClaudeReply, "claude: The file is empty."));
        Assert.Null(arrivals.Update(lines, working: true, ReplySpeechMode.All, toolCalls: false).Speech);
        Assert.Equal("claude: The file is empty.", arrivals.Update(lines, working: false, ReplySpeechMode.All, toolCalls: false).Speech);
    }

    [Fact]
    public void The_tick_marks_a_change_that_adds_a_line_from_claude_and_a_tool_call_gets_its_own()
    {
        var arrivals = new Arrivals();
        List<Line> lines = [Marker(1)];
        var arrival = arrivals.Update(lines, working: true, ReplySpeechMode.None, toolCalls: false);
        Assert.False(arrival.NewLine);

        lines.Add(Reply(2, "claude: Looking."));
        lines.Add(new Line(3, LineKind.Tool, "tool: Read (a.txt)"));
        arrival = arrivals.Update(lines, working: true, ReplySpeechMode.None, toolCalls: false);
        Assert.True(arrival.NewLine);
        Assert.True(arrival.ToolCall);
        Assert.Null(arrival.Speech);

        // A change that adds nothing ticks nothing; the tool's output is a line, not a call.
        arrival = arrivals.Update(lines, working: true, ReplySpeechMode.None, toolCalls: false);
        Assert.False(arrival.NewLine);
        lines.Add(new Line(4, LineKind.Tool, "3 lines"));
        arrival = arrivals.Update(lines, working: true, ReplySpeechMode.None, toolCalls: false);
        Assert.True(arrival.NewLine);
        Assert.False(arrival.ToolCall);
    }

    [Fact]
    public void The_record_of_an_answered_question_is_never_spoken_and_the_reply_around_it_is()
    {
        List<Line> lines =
        [
            Marker(1),
            Reply(2, "claude: Before the record."),
            new(3, LineKind.AnswerRecord, ClaudeCodeTexts.AnsweredLabelText) { Committed = true },
            new(4, LineKind.AnswerRecord, ClaudeCodeTexts.AnsweredRowStart + "Which fruit?" + ClaudeCodeTexts.AnsweredArrow + "Apple") { Committed = true },
            Row(5, "After the record, still the reply."),
        ];

        Assert.Equal("claude: Before the record. After the record, still the reply.", new Arrivals().Update(lines, working: false, ReplySpeechMode.All, toolCalls: false).Speech);
    }

    [Fact]
    public void Skip_leaves_the_conversation_taken_up_unspoken_and_what_comes_after_it_is_spoken()
    {
        var arrivals = new Arrivals();
        List<Line> lines = [Marker(1), Reply(2, "claude: earlier answer")];
        arrivals.Skip(lines);
        Assert.Null(arrivals.Update(lines, working: false, ReplySpeechMode.All, toolCalls: false).Speech);

        lines.Add(new Line(3, LineKind.OutputMarker, "# Output 2 Reply from Claude"));
        lines.Add(Reply(4, "claude: live answer"));
        Assert.Null(arrivals.Update(lines, working: false, ReplySpeechMode.None, toolCalls: false).Speech);
        Assert.Equal("claude: live answer", arrivals.Update(lines, working: false, ReplySpeechMode.All, toolCalls: false).Speech);
        Assert.Null(arrivals.Update(lines, working: false, ReplySpeechMode.All, toolCalls: false).Speech);
    }

    /// <summary>The stream's model fed with the recording of a Markdown reply: spoken once, whole or by its first line, and never with None; every change that adds Claude's line ticks.</summary>
    [Fact]
    public void Over_the_stream_a_reply_is_spoken_once_whole_or_by_its_first_line()
    {
        Heard? all = null, first = null, none = null;
        StreamReplay.Run("headings", out _, model =>
        {
            all = Listen(model, ReplySpeechMode.All);
            first = Listen(model, ReplySpeechMode.FirstLines);
            none = Listen(model, ReplySpeechMode.None);
        });

        var spoken = Assert.Single(all!.Speech);
        Assert.StartsWith("claude: About the colour blue. Blue is a cool colour", spoken);
        Assert.Contains("ultramarine and cobalt", spoken);
        Assert.Equal(["claude: About the colour blue"], first!.Speech);
        Assert.Empty(none!.Speech);
        Assert.Contains(true, none.Ticks);
    }

    /// <summary>The stream's model fed with the recording of two commands: the calls are spoken when asked for, what they printed never, and the reply alone otherwise.</summary>
    [Fact]
    public void Over_the_stream_a_tool_call_is_spoken_when_asked_for_and_its_output_never()
    {
        Heard? calls = null, replies = null;
        StreamReplay.Run("tool-output", out _, model =>
        {
            calls = Listen(model, ReplySpeechMode.None, toolCalls: true);
            replies = Listen(model, ReplySpeechMode.All);
        });

        Assert.Equal(["tool: Bash (seq 1 12)", "tool: Bash (true)"], calls!.Speech);
        Assert.Equal(["claude: listed"], replies!.Speech);
        Assert.Equal(2, replies.ToolCalls.Count(call => call));
    }

    private sealed class Heard
    {
        public List<string> Speech { get; } = [];
        public List<bool> Ticks { get; } = [];
        public List<bool> ToolCalls { get; } = [];
    }

    private static Heard Listen(StreamModel model, ReplySpeechMode mode, bool toolCalls = false)
    {
        var arrivals = new Arrivals();
        var heard = new Heard();
        model.Changed += () =>
        {
            var arrival = arrivals.Update(model.Lines, model.Working, mode, toolCalls);
            heard.Ticks.Add(arrival.NewLine);
            heard.ToolCalls.Add(arrival.ToolCall);
            if (arrival.Speech is { } text)
            {
                heard.Speech.Add(text);
            }
        };
        return heard;
    }
}
