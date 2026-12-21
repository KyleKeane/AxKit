using AxChatCloud.Core.Record;
using AxChatCloud.Core.Streaming;
using AxChatCloud.Core.Transcript;
using AxKit.Core.Events;
using AxKit.Core.Transcript;

namespace AxChatCloud.Tests;

/// <summary>
/// The bells of a piece of Claude's reply that arrives while a message is being typed (SPEC.md FR-7.3c; the
/// maintainer's decision of 2026-12-21, "Each piece of reply"): a piece is exactly a stop of the C key that is Claude's
/// text (<see cref="ReplyPiece"/>, the one rule of both); the stream's model tells each piece once as it enters the
/// conversation live (<see cref="StreamModel.ReplyArrived"/>) and nothing else; the bells ring only while a message is
/// typed and the chimes are on (<see cref="ReplyPiece.Rings"/>); the window raises the kind for it and for nothing else.
/// </summary>
[Trait("Holds", "events")]
public class ReplyPieceTests
{
    [Fact]
    public void A_piece_while_typing_with_the_chimes_on_rings_and_otherwise_nothing_does()
    {
        Assert.True(ReplyPiece.Rings(typing: true, chimes: true));
        Assert.False(ReplyPiece.Rings(typing: false, chimes: true));
        Assert.False(ReplyPiece.Rings(typing: true, chimes: false));
        Assert.False(ReplyPiece.Rings(typing: false, chimes: false));
    }

    [Fact]
    public void The_kind_has_the_two_bells_chosen_by_ear()
    {
        Assert.Equal([EventSound.ReplyBells], EventPresenter.SoundsOf(EventKind.ReplyWhileTyping));
        Assert.Equal("reply-while-typing", EventPresenter.Id(EventKind.ReplyWhileTyping));
    }

    [Theory]
    [InlineData(LineKind.ClaudeReply, true, true)]
    [InlineData(LineKind.Thinking, true, false)]
    [InlineData(LineKind.Tool, false, false)]
    [InlineData(LineKind.ToolError, false, false)]
    [InlineData(LineKind.Error, false, false)]
    [InlineData(LineKind.CommandOutput, false, false)]
    [InlineData(LineKind.Question, false, false)]
    [InlineData(LineKind.AnswerRecord, false, false)]
    [InlineData(LineKind.System, false, false)]
    [InlineData(LineKind.UserEcho, false, false)]
    [InlineData(LineKind.UserMessage, false, false)]
    [InlineData(LineKind.InputMarker, false, false)]
    [InlineData(LineKind.OutputMarker, false, false)]
    [InlineData(LineKind.Plain, false, false)]
    [InlineData(LineKind.Bookmark, false, false)]
    public void A_piece_is_a_stop_of_the_C_key_that_is_not_thinking(LineKind kind, bool stop, bool piece)
    {
        var line = new Line(1, kind, "claude: words");
        Assert.Equal(stop, ReplyPiece.IsStop(line));
        Assert.Equal(piece, ReplyPiece.IsPiece(line));
    }

    [Fact]
    public void Every_kind_of_line_is_judged_by_the_rule()
    {
        // A kind of line added later is a piece only by a change of the rule here, never by accident.
        var pieces = Enum.GetValues<LineKind>().Where(kind => ReplyPiece.IsPiece(new Line(1, kind, string.Empty)));
        Assert.Equal([LineKind.ClaudeReply], pieces);
    }

    [Fact]
    public void Each_piece_of_a_turn_is_told_once_and_nothing_else_of_it()
    {
        // A long turn with tool calls between its texts: thinking first, a text, a tool call and its result, a second
        // text, then the end. Two pieces, each told once, as its row enters; the thinking, the call and the end tell none.
        var model = new StreamModel();
        var told = new List<string>();
        model.ReplyArrived += () => told.Add(model.Lines.Last(ReplyPiece.IsPiece).Text);
        model.Send("hello");
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"hello"}}"""));
        Assert.Empty(told);

        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"thinking","thinking":"Looking first.","signature":"c2ln"}]}}"""));
        Assert.Empty(told);

        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"First piece.\nIts second line."}]}}"""));
        Assert.Equal(["claude: First piece."], told);

        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"tool_use","id":"c1","name":"Read","input":{"file_path":"a.txt"}}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"c1","is_error":false,"content":"one line"}]}}"""));
        Assert.Single(told);

        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"Second piece."}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":2,"result":"Second piece."}"""));
        Assert.Equal(["claude: First piece.", "claude: Second piece."], told);

        // Each told piece is a stop of the C key, and every stop of it that is no thinking was told.
        Assert.Equal(told, model.Lines.Where(ReplyPiece.IsStop).Where(line => line.Kind != LineKind.Thinking).Select(line => line.Text));
    }

    [Fact]
    public void A_subagents_text_an_error_and_a_commands_print_tell_nothing()
    {
        var model = new StreamModel();
        var told = 0;
        model.ReplyArrived += () => told++;
        model.Send("hello");
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"hello"}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","parent_tool_use_id":"call-9","message":{"content":[{"type":"text","text":"A worker's words."}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","is_api_error_message":true,"error":"model_not_found","message":{"content":[{"type":"text","text":"Run --model to pick a different model."}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":1}"""));
        Assert.Contains(model.Lines, line => line.Kind == LineKind.Error);

        Assert.False(model.Send("/goal"));
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"No goal set."}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"result","subtype":"success","is_error":false,"num_turns":0}"""));
        Assert.Contains(model.Lines, line => line.Kind == LineKind.CommandOutput);

        Assert.Equal(0, told);
    }

    [Fact]
    public void A_question_and_a_note_of_Claude_Codes_tell_nothing()
    {
        var model = new StreamModel();
        var told = 0;
        model.ReplyArrived += () => told++;
        model.Send("hello");
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"hello"}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"tool_use","id":"c1","name":"Bash","input":{"command":"del a.txt"}}]}}"""));
        model.Ask(new Question("Permission: Bash", [], [new QuestionOption("1", "No"), new QuestionOption("2", "Yes")]));
        model.MarkQuestion();
        model.Answered();
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"status","permissionMode":"acceptEdits"}"""));

        Assert.Equal(0, told);
    }

    [Fact]
    public void A_conversation_read_back_in_tells_nothing()
    {
        // Continue and the choice of a conversation to resume show the older lines (SM-8); none of them arrived now.
        var model = new StreamModel();
        var told = 0;
        model.ReplyArrived += () => told++;
        var added = model.ShowOlder(
        [
            new RecordEntry(RecordKind.Prompt, "p1", Text: "Remember kiwi."),
            new RecordEntry(RecordKind.ReplyText, "r1", Text: "Noted."),
            new RecordEntry(RecordKind.ReplyText, "r2", Text: "Again."),
        ]);

        Assert.True(added > 0);
        Assert.Equal(2, model.Lines.Count(ReplyPiece.IsPiece));
        Assert.Equal(0, told);
    }

    [Fact]
    public void The_window_raises_the_kind_at_a_piece_alone_by_the_one_meaning_of_typing()
    {
        // The window reads no text of Claude's to decide (rule 13): the model tells the piece, and the window asks the
        // rule with MC-7.3b's reading of typing (ConversationForm.MessageBeingTyped, the same that holds a request) and
        // the chimes. The kind is raised there and nowhere else, and the C key stops by the same rule.
        var root = SourceTexts.RepositoryRoot();
        var form = File.ReadAllText(Path.Combine(root, "src", "AxChatCloud", "MainForm.cs")).ReplaceLineEndings("\n");
        var handler = form[form.IndexOf("_model.ReplyArrived += () =>", StringComparison.Ordinal)..];
        handler = handler[..handler.IndexOf("};", StringComparison.Ordinal)];
        Assert.Contains("if (ReplyPiece.Rings(MessageBeingTyped, _settings.SoundOnBell))", handler, StringComparison.Ordinal);
        Assert.Contains("EventDoor.Raise(EventKind.ReplyWhileTyping);", handler, StringComparison.Ordinal);

        var raisers = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => File.ReadAllText(file).Contains("EventKind.ReplyWhileTyping)", StringComparison.Ordinal))
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'));
        Assert.Equal(["src/AxChatCloud/MainForm.cs"], raisers);

        Assert.Contains("new(ClaudeReply, \"Claude reply\", ReplyPiece.IsStop)", File.ReadAllText(Path.Combine(root, "src", "AxChatCloud", "AxChatCloudKeys.cs")), StringComparison.Ordinal);
        var requests = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "ConversationForm.Requests.cs"));
        Assert.Contains("_requestWait.Arrives(RequestsWaitBehindField && MessageBeingTyped)", requests, StringComparison.Ordinal);
    }

    public static IEnumerable<object[]> Cases() => StreamReplay.Cases().Select(name => new object[] { name });

    [Theory]
    [MemberData(nameof(Cases))]
    public void Over_every_recording_each_piece_is_told_once_as_it_enters(string name)
    {
        // Each telling finds exactly one piece the conversation did not hold at the telling before, and at the end every
        // piece the conversation holds was told: the bells and the C key cannot part.
        var seen = new HashSet<Line>();
        StreamReplay.Run(name, out var model, watch: watched => watched.ReplyArrived += () =>
        {
            var fresh = watched.Lines.Where(ReplyPiece.IsPiece).Where(line => !seen.Contains(line)).ToList();
            Assert.Single(fresh);
            seen.Add(fresh[0]);
        });

        Assert.All(model.Lines.Where(ReplyPiece.IsPiece), line => Assert.Contains(line, seen));
    }

    [Fact]
    public void The_recording_with_two_pieces_in_one_turn_tells_both_before_its_one_end()
    {
        // while-writing: the reply to a message, then the reply to a second message Claude Code took up in the same
        // turn, with no end between: the one recording with two pieces in a turn.
        var told = 0;
        var log = StreamReplay.Run("while-writing", out _, watch: watched =>
        {
            watched.ReplyArrived += () => told++;
            watched.Bell += () => Assert.Equal(2, told);
        });

        Assert.Equal(1, log.Count(entry => entry == "    the bell"));
        Assert.Equal(2, told);
    }
}
