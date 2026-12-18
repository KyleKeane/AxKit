using System.Text;
using System.Text.Json;
using AxChatCloud.Core.Streaming;

namespace AxChatCloud.Tests;

/// <summary>
/// The window's yes for the session (docs/axChatCloud/stream-mode.md SM-7.4, SPEC.md FR-14.6; the maintainer's decision
/// of 2026-12-18): kept by the tool's name and, when a hook asks, the hook's reason exactly as it came; never for a
/// question of Claude's own or a plan; forgotten whole.
/// </summary>
public sealed class SessionYesTests
{
    /// <summary>A question as Claude Code's request holds it: the tool, its input, and members more written as they are after a comma.</summary>
    private static StreamAsk Ask(string tool, string input = "{}", string more = "") =>
        ClaudeCodeStream.ReadAsk(Encoding.UTF8.GetBytes("{\"tool_name\":" + JsonSerializer.Serialize(tool) + ",\"input\":" + input + ",\"tool_use_id\":\"call-1\"" + more + "}"))!;

    private static string Hook(string reason) => ",\"decision_reason\":" + JsonSerializer.Serialize(reason) + ",\"decision_reason_type\":\"hook\",\"decision_reason_hook_event\":\"PreToolUse\"";

    [Fact]
    public void A_yes_without_a_hook_covers_every_use_of_its_tool_asked_without_a_hook_and_nothing_else()
    {
        var yes = new SessionYes();
        Assert.False(yes.Covers(Ask("Bash", "{\"command\":\"dir\"}")));

        Assert.True(yes.Add(Ask("Bash", "{\"command\":\"dir\"}")));
        Assert.Equal(1, yes.Count);
        // Every use of the tool, another command and another reason of Claude Code's own included.
        Assert.True(yes.Covers(Ask("Bash", "{\"command\":\"del notes.txt\"}")));
        Assert.True(yes.Covers(Ask("Bash", "{}", ",\"decision_reason\":\"Path is outside allowed working directories\",\"decision_reason_type\":\"workingDir\"")));
        // Another tool, a tool of another case, and a hook that asks about the same tool are asked.
        Assert.False(yes.Covers(Ask("Write", "{\"file_path\":\"a.txt\"}")));
        Assert.False(yes.Covers(Ask("bash", "{\"command\":\"dir\"}")));
        Assert.False(yes.Covers(Ask("Bash", "{\"command\":\"dir\"}", Hook("Every command is checked first"))));

        // The same yes again is no new one.
        Assert.False(yes.Add(Ask("Bash", "{\"command\":\"del notes.txt\"}")));
        Assert.Equal(1, yes.Count);
    }

    [Fact]
    public void A_yes_to_a_hooks_question_covers_that_hook_asking_that_about_that_tool_alone()
    {
        var yes = new SessionYes();
        Assert.True(yes.Add(Ask("Write", "{\"file_path\":\"a.txt\"}", Hook("Every write here is checked first"))));

        Assert.True(yes.Covers(Ask("Write", "{\"file_path\":\"b.txt\"}", Hook("Every write here is checked first"))));
        // The reason exactly as it came: another word, another case, a space more, is another hook's question.
        Assert.False(yes.Covers(Ask("Write", "{}", Hook("Every write here is checked first!"))));
        Assert.False(yes.Covers(Ask("Write", "{}", Hook("every write here is checked first"))));
        Assert.False(yes.Covers(Ask("Write", "{}", Hook("Every write here is checked first "))));
        // Another tool with the same reason, and the same tool without a hook, are asked.
        Assert.False(yes.Covers(Ask("Edit", "{}", Hook("Every write here is checked first"))));
        Assert.False(yes.Covers(Ask("Write", "{\"file_path\":\"a.txt\"}")));

        Assert.Equal(new SessionYes.Key("Write", true, "Every write here is checked first"), SessionYes.KeyOf(Ask("Write", "{}", Hook("Every write here is checked first"))));
        Assert.Equal(new SessionYes.Key("Write", false, string.Empty), SessionYes.KeyOf(Ask("Write", "{}", ",\"decision_reason\":\"why\"")));
    }

    [Fact]
    public void A_question_of_Claudes_own_and_a_plan_have_no_key_and_are_never_covered()
    {
        var question = Ask(ClaudeCodeStream.QuestionTool, "{\"questions\":[{\"question\":\"Which?\",\"options\":[{\"label\":\"A\"},{\"label\":\"B\"}]}]}");
        var plan = Ask(ClaudeCodeStream.PlanTool, "{\"plan\":\"Do it\"}");
        Assert.True(question.IsQuestion);
        Assert.Null(SessionYes.KeyOf(question));
        Assert.Null(SessionYes.KeyOf(plan));
        // Nor has the question tool when none of its questions could be read: it is asked as a tool call, every time.
        var unread = Ask(ClaudeCodeStream.QuestionTool, "{}");
        Assert.False(unread.IsQuestion);
        Assert.Null(SessionYes.KeyOf(unread));

        var yes = new SessionYes();
        Assert.False(yes.Add(question));
        Assert.False(yes.Add(plan));
        Assert.Equal(0, yes.Count);
        Assert.False(yes.Covers(question));
        Assert.False(yes.Covers(plan));
    }

    [Fact]
    public void Clearing_forgets_every_yes_and_says_how_many()
    {
        var yes = new SessionYes();
        Assert.Equal(0, yes.Clear());
        yes.Add(Ask("Bash"));
        yes.Add(Ask("Write", "{}", Hook("checked")));
        Assert.Equal(2, yes.Count);

        Assert.Equal(2, yes.Clear());
        Assert.Equal(0, yes.Count);
        Assert.False(yes.Covers(Ask("Bash")));
        Assert.False(yes.Covers(Ask("Write", "{}", Hook("checked"))));
    }
}
