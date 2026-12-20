using AxChatCloud.Core.Transcript;

namespace AxChatCloud.Tests;

/// <summary>
/// The field for the user's own words is named with what he is in and nothing of the question (SPEC.md D33, Answers;
/// the maintainer's decision of 2026-12-19): the answer chosen, as Claude Code's row names it, that he types now, and
/// the short instruction last.
/// </summary>
public class OwnWordsFieldTests
{
    [Theory]
    [InlineData(4, "Other", "Other chosen. Type your answer. Enter submits, Escape goes back to the answers")]
    [InlineData(2, "No, and tell Claude why", "No, and tell Claude why chosen. Type your answer. Enter submits, Escape goes back to the answers")]
    public void The_field_names_the_answer_chosen_as_Claude_Codes_row_names_it(int option, string answer, string name)
    {
        Assert.Equal(name, OwnWordsField.Name(ClaudeCodeTexts.TextPromptAnswer(ClaudeCodeTexts.TextPromptFor(option, answer))));
    }

    [Fact]
    public void A_row_that_names_no_answer_leaves_the_field_asking_for_the_words_alone()
    {
        Assert.Equal("Type your answer. Enter submits, Escape goes back to the answers", OwnWordsField.Name(null));
    }
}
