namespace AxChatCloud.Core.Transcript;

/// <summary>
/// The short instruction heard after every question Claude asks, at the end of its list's name and of what the read
/// again key says, so that it comes after the question each time the question is read (SPEC.md D33; the maintainer's
/// words of 2026-12-19, "arrows select enter submits"). Since 2026-12-20 the first Enter in such a list answers nothing
/// and the second answers (bundle AX-6.4), so it says Enter twice; where several answers are allowed it says that Space
/// ticks, so that it never says less than Enter does. Null for a list of the window's own. First drafts for the
/// maintainer's ear.
/// </summary>
public static class QuestionInstruction
{
    /// <summary>The instruction of a question that takes one answer.</summary>
    public const string One = "Arrows select, Enter twice submits";

    /// <summary>The instruction of a question that takes several answers.</summary>
    public const string Several = "Arrows select, Space ticks, Enter twice submits";

    /// <summary>The instruction after <paramref name="asked"/>: null for a list of the window's own.</summary>
    public static string? For(Question asked) =>
        !asked.ClaudeAsks ? null
        : asked.AllowsSeveral ? Several
        : One;
}
