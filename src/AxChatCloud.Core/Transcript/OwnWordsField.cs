namespace AxChatCloud.Core.Transcript;

/// <summary>
/// The words of the field for the user's own words after an answer that asks for them (Other, "No, and tell Claude
/// why", "No, keep planning"; SPEC.md D33, Answers; the maintainer's decision of 2026-12-19: "the question interface when
/// i choose other should make it very clear that other has been chosen and that i am now typing the answer"). The
/// field is named with what he is in and nothing of the question, which is not read again as the field opens: the
/// answer chosen, that he types now, and the short instruction last. The question is read on demand by the read again
/// keys. The answer's words are Claude Code's, read off its row by <see cref="ClaudeCodeTexts.TextPromptAnswer"/>, never
/// typed here. First drafts for the maintainer's ear.
/// </summary>
public static class OwnWordsField
{
    /// <summary>What the field asks, after the answer chosen.</summary>
    public const string TypeYourAnswer = "Type your answer";

    /// <summary>The short instruction after the field's name, as a question's list has its own (<see cref="QuestionRows.Instruction"/>).</summary>
    public const string Instruction = "Enter submits, Escape goes back to the answers";

    /// <summary>
    /// The field's name: "Other chosen. Type your answer. Enter submits, Escape goes back to the answers", with the
    /// answer <paramref name="chosen"/> as Claude Code names it; without it when Claude Code's row names none.
    /// </summary>
    public static string Name(string? chosen) =>
        (string.IsNullOrWhiteSpace(chosen) ? string.Empty : chosen.Trim() + " chosen. ") + TypeYourAnswer + ". " + Instruction;
}
