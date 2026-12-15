namespace AxKit.Core;

/// <summary>
/// The words said as a question takes the focus, just before NVDA reads it (axChatCloud SPEC.md D33, FR-7.4b; the
/// bundle's SPEC AX-9.1; the maintainer's wish of 2026-12-15): the user's own word, then the kind, as one announcement,
/// "Action. Question", "Action. Permission request" or "Action. Approval". The kind is always said
/// (<see cref="AskType"/>): <see cref="QuestionKind"/> for a question, <see cref="PermissionKind"/> for a permission
/// question (a program or an AI assistant asking leave to act), <see cref="ApprovalKind"/> for a plan to approve (the
/// maintainer, 2026-12-15: "make it an approval");
/// in a turn the program began by itself the kind ends with <see cref="AboutBackground"/>. The user's word is the
/// bundle's setting <see cref="BundleSettings.QuestionWord"/>, "Action" by default, any text, empty for the kind alone.
/// Every window that says such words builds them here, so that a second program beside Claude Code gets the same
/// words (root rule 12). Pure; tested in <c>tests/AxKit.Tests/QuestionOpeningTests</c>.
/// </summary>
public static class QuestionOpening
{
    /// <summary>The kind of an ordinary question; also how its name in the control area starts ("Question: ", "Question 1 of 2: ").</summary>
    public const string QuestionKind = "Question";

    /// <summary>The kind of a permission question; also how its name in the control area starts ("Permission request: ").</summary>
    public const string PermissionKind = "Permission request";

    /// <summary>The kind of a plan to approve; also how its name in the control area starts ("Approval: ").</summary>
    public const string ApprovalKind = "Approval";

    /// <summary>What follows the kind in a turn the program began by itself (axChatCloud FR-7.3b): "Question about background work".</summary>
    public const string AboutBackground = " about background work";

    /// <summary>The user's word until they change it.</summary>
    public const string DefaultWord = "Action";

    /// <summary>The longest word kept, in characters; the rest is cut.</summary>
    public const int MaxWordLength = 100;

    /// <summary>The kind as it is said: <see cref="QuestionKind"/>, <see cref="PermissionKind"/> or <see cref="ApprovalKind"/>, with <see cref="AboutBackground"/> after it in a turn begun by itself.</summary>
    public static string Kind(AskType type, bool background) =>
        (type == AskType.Permission ? PermissionKind : type == AskType.Approval ? ApprovalKind : QuestionKind)
        + (background ? AboutBackground : string.Empty);

    /// <summary>
    /// The opening words: <paramref name="word"/> as <see cref="Cleaned"/> leaves it, then the kind, "Action. Question";
    /// the kind alone when the word is empty. A word that ends in its own punctuation takes a space before the kind
    /// ("Attention! Question"), any other a full stop and a space.
    /// </summary>
    public static string Words(AskType type, bool background, string? word)
    {
        var said = Kind(type, background);
        var own = Cleaned(word);
        if (own.Length == 0)
        {
            return said;
        }

        return own + (char.IsPunctuation(own[^1]) ? " " : ". ") + said;
    }

    /// <summary>
    /// The word as it is kept and said: every line break and other control character a space, the spaces at either end
    /// trimmed, and no more than <see cref="MaxWordLength"/> characters (never half of a character written as two). Null
    /// is empty.
    /// </summary>
    public static string Cleaned(string? word)
    {
        var flat = Flattened(word);
        if (flat.Length <= MaxWordLength)
        {
            return flat;
        }

        var end = char.IsHighSurrogate(flat[MaxWordLength - 1]) ? MaxWordLength - 1 : MaxWordLength;
        return flat[..end].TrimEnd();
    }

    /// <summary>Whether <see cref="Cleaned"/> cuts the word: longer than <see cref="MaxWordLength"/> once its line breaks are spaces and its ends trimmed.</summary>
    public static bool Cut(string? word) => Flattened(word).Length > MaxWordLength;

    /// <summary>The word with every line break and other control character a space and its ends trimmed.</summary>
    private static string Flattened(string? word)
    {
        if (string.IsNullOrEmpty(word))
        {
            return string.Empty;
        }

        // A line break of two characters is one space.
        var chars = word.ReplaceLineEndings("\n").ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (char.IsControl(chars[i]))
            {
                chars[i] = ' ';
            }
        }

        return new string(chars).Trim();
    }
}

/// <summary>What a program asks of the user, by which <see cref="QuestionOpening"/> names it: a closed list of three.</summary>
public enum AskType
{
    /// <summary>A question to answer: one of the program's own, and anything that is neither of the two below.</summary>
    Question,

    /// <summary>A program or an AI assistant asks leave to act: a tool call's question, a request to run a command.</summary>
    Permission,

    /// <summary>A plan the program wrote and asks to carry out.</summary>
    Approval,
}
