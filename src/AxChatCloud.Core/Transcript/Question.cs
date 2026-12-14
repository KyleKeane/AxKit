namespace AxChatCloud.Core.Transcript;

/// <summary>
/// One answer to a question: the key the window answers it by (<c>1</c>, <c>2</c>, <c>y</c>, <c>n</c>), its text
/// without the key, and whether it is the current choice.
/// </summary>
public sealed record QuestionOption(string Key, string Text, bool Current = false)
{
    /// <summary>
    /// The answer is not the answer yet: Claude asks for the user's own words next (Other; plan approval's "No, keep
    /// planning"; "No, and tell Claude why"). Said by whoever reads the question, so that the window asks nobody
    /// else: it says "Your words next" and keeps the sound of sending for the words.
    /// </summary>
    public bool AsksForWords { get; init; }
}

/// <summary>
/// A question Claude waits to have answered (a permission request, a question of Claude's own, plan approval, a list
/// of the window's own): its title, the lines between the title and the answers, and the answers.
/// </summary>
public sealed record Question(string Title, IReadOnlyList<string> Text, IReadOnlyList<QuestionOption> Options)
{
    /// <summary>Several answers may be given at once. The answer list in the control area shows check boxes for them (D33).</summary>
    public bool AllowsSeveral { get; init; }

    /// <summary>
    /// Where the question stands when Claude asks several in one call: its number and how many there are; null for a
    /// single question.
    /// </summary>
    public (int Number, int Count)? Step { get; init; }

    /// <summary>
    /// A permission question's core, its tool and target in a few words ("Write permission-test.txt"), which every
    /// answer's label carries in the control area (<see cref="PermissionCore"/>, SPEC.md D33); null for any other
    /// question. Not part of the <see cref="Signature"/>, and never sent: an answer goes as its key.
    /// </summary>
    public string? Core { get; init; }

    /// <summary>
    /// Claude asks it: a question of Claude's own, a tool call asking leave, a plan to approve; not a list of the
    /// window's own (Choose the model, a conversation to resume). Its name in the control area then starts with
    /// <see cref="Heading"/>'s word (SPEC.md D33).
    /// </summary>
    public bool ClaudeAsks { get; init; }

    /// <summary>The word that starts every name of a question Claude asks (SPEC.md D33; the maintainer, 2026-12-05), so that the focus landing on it says that this is the question, not the message field.</summary>
    public const string Word = "Question";

    /// <summary>
    /// How the question's name in the control area starts (SPEC.md D33): "Question 1 of 2: " where Claude asks several
    /// in one call, "Question: " for any other question Claude asks, and nothing for a list of the window's own.
    /// </summary>
    public string Heading => Step is (int number, int count) ? $"{Word} {number} of {count}: " : ClaudeAsks ? Word + ": " : string.Empty;

    /// <summary>What tells one question from the next: the title and the answers. The same question asked again keeps it.</summary>
    public string Signature => Title + "\n" + string.Join("\n", Options.Select(option => option.Key + ". " + option.Text));

    /// <summary>
    /// The answers chosen in the control area's list as the window says they were sent: each key and the answer's
    /// name without Claude's explanation after the dash, "3, Yes, once" or "1, Apple, 3, Cherry".
    /// </summary>
    public static string Named(IReadOnlyList<QuestionOption> chosen) => string.Join(", ", chosen.Select(option =>
    {
        var dash = option.Text.IndexOf(ClaudeCodeTexts.AnswerDash, StringComparison.Ordinal);
        return $"{option.Key}, {(dash > 0 ? option.Text[..dash] : option.Text)}";
    }));
}
