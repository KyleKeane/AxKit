using System.Text.Json;
using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>
/// What a window gave back to the stand-in of Claude Code's stream with its answer (GivenBack): Claude Code's suggestions
/// unchanged or not, the input as asked or not, in the fixed words the stand-in's log holds for axChatCloud's script 111.
/// </summary>
public sealed class GivenBackTests
{
    // The suggestion and the input of the recording suggest-rule (tests/fixtures/streams, Claude Code 2.1.334).
    private const string Rule = """[{"type":"addRules","behavior":"allow","destination":"localSettings","rules":[{"toolName":"PowerShell","ruleContent":"git init"}]}]""";
    private const string Input = """{"command":"git init","description":"Initialize a git repository in the working directory"}""";

    private static JsonElement Of(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    [Fact]
    public void The_suggestions_given_back_as_they_came_and_the_input_as_asked_are_said_so()
    {
        var answer = Of($$"""{"behavior":"allow","updatedInput":{{Input}},"updatedPermissions":{{Rule}}}""");
        Assert.Equal(GivenBack.Unchanged + ", " + GivenBack.InputAsAsked, GivenBack.Words(Of(Rule), Of(Input), answer));
    }

    [Fact]
    public void The_same_members_in_another_order_within_an_object_are_unchanged()
    {
        const string reordered = """[{"rules":[{"ruleContent":"git init","toolName":"PowerShell"}],"destination":"localSettings","behavior":"allow","type":"addRules"}]""";
        var answer = Of($$"""{"behavior":"allow","updatedInput":{{Input}},"updatedPermissions":{{reordered}}}""");
        Assert.Equal(GivenBack.Unchanged + ", " + GivenBack.InputAsAsked, GivenBack.Words(Of(Rule), Of(Input), answer));
    }

    [Fact]
    public void A_suggestion_changed_widened_or_not_asked_for_is_not_unchanged()
    {
        // The rule's content widened to every use of the tool.
        const string widened = """[{"type":"addRules","behavior":"allow","destination":"localSettings","rules":[{"toolName":"PowerShell"}]}]""";
        Assert.StartsWith(GivenBack.Changed, GivenBack.Words(Of(Rule), Of(Input), Of($$"""{"behavior":"allow","updatedInput":{{Input}},"updatedPermissions":{{widened}}}""")));
        // Kept somewhere else than the suggestion says.
        var elsewhere = Rule.Replace("localSettings", "userSettings", StringComparison.Ordinal);
        Assert.StartsWith(GivenBack.Changed, GivenBack.Words(Of(Rule), Of(Input), Of($$"""{"behavior":"allow","updatedInput":{{Input}},"updatedPermissions":{{elsewhere}}}""")));
        // A second update added.
        var added = Rule[..^1] + """,{"type":"setMode","mode":"acceptEdits","destination":"session"}]""";
        Assert.StartsWith(GivenBack.Changed, GivenBack.Words(Of(Rule), Of(Input), Of($$"""{"behavior":"allow","updatedInput":{{Input}},"updatedPermissions":{{added}}}""")));
        // Updates where the question suggested none (the window's own session yes must give none back).
        Assert.StartsWith(GivenBack.Changed, GivenBack.Words(null, Of(Input), Of($$"""{"behavior":"allow","updatedInput":{{Input}},"updatedPermissions":{{Rule}}}""")));
    }

    [Fact]
    public void An_input_changed_is_said_so()
    {
        const string other = """{"command":"git init --bare","description":"Initialize a git repository in the working directory"}""";
        Assert.Equal(GivenBack.InputChanged, GivenBack.Words(Of(Rule), Of(Input), Of($$"""{"behavior":"allow","updatedInput":{{other}}}""")));
    }

    [Fact]
    public void A_yes_once_says_the_input_alone_and_a_no_says_nothing()
    {
        Assert.Equal(GivenBack.InputAsAsked, GivenBack.Words(Of(Rule), Of(Input), Of($$"""{"behavior":"allow","updatedInput":{{Input}}}""")));
        Assert.Equal(GivenBack.InputAsAsked, GivenBack.Words(Of(Rule), Of(Input), Of($$"""{"behavior":"allow","updatedInput":{{Input}},"updatedPermissions":[]}""")));
        Assert.Null(GivenBack.Words(Of(Rule), Of(Input), Of("""{"behavior":"deny","message":"no"}""")));
        Assert.Null(GivenBack.Words(Of(Rule), Of(Input), default));
    }

    [Fact]
    public void The_words_are_fixed_and_hold_no_value_of_the_answer()
    {
        var words = GivenBack.Words(Of(Rule), Of(Input), Of($$"""{"behavior":"allow","updatedInput":{{Input}},"updatedPermissions":{{Rule}}}"""))!;
        Assert.DoesNotContain("git", words, StringComparison.Ordinal);
        Assert.DoesNotContain("PowerShell", words, StringComparison.Ordinal);
    }
}
