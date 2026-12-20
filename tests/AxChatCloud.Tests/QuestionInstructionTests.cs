using AxChatCloud.Core.Transcript;

namespace AxChatCloud.Tests;

/// <summary>
/// The short instruction every question Claude asks ends with (<see cref="QuestionInstruction"/>, SPEC.md D33): Enter
/// twice, since the first Enter in such a list answers nothing (bundle AX-6.4); Space named where several answers are
/// allowed; none for a list of the window's own.
/// </summary>
public class QuestionInstructionTests
{
    private static Question Asked(bool claudeAsks, bool several) =>
        new("Which fruits do you like?", [], [new("1", "Apple"), new("2", "Banana")])
        {
            ClaudeAsks = claudeAsks,
            AllowsSeveral = several,
        };

    [Fact]
    public void A_question_Claude_asks_ends_with_Enter_twice_and_Space_where_several_are_allowed()
    {
        Assert.Equal(QuestionInstruction.One, QuestionInstruction.For(Asked(claudeAsks: true, several: false)));
        Assert.Equal(QuestionInstruction.Several, QuestionInstruction.For(Asked(claudeAsks: true, several: true)));
        Assert.Contains("Enter twice", QuestionInstruction.One, StringComparison.Ordinal);
        Assert.Contains("Space ticks", QuestionInstruction.Several, StringComparison.Ordinal);
    }

    [Fact]
    public void A_list_of_the_windows_own_has_no_instruction()
    {
        Assert.Null(QuestionInstruction.For(Asked(claudeAsks: false, several: false)));
        Assert.Null(QuestionInstruction.For(Asked(claudeAsks: false, several: true)));
    }
}
