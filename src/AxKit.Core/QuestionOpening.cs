using AxKit.Core.Events;

namespace AxKit.Core;

/// <summary>
/// The words said as a question takes the focus, just before NVDA reads it (axChatCloud SPEC.md D33, FR-7.4b; the
/// bundle's SPEC AX-9.1; the maintainer's wishes of 2026-12-15 and 2026-12-20): the user's own word, then the kind, as
/// one announcement, "Attention. Question", "Attention. Permission request", "Attention. Approval" or "Attention.
/// Automation request"; the word alone, "Attention", before a question whose own name starts with its kind, so that
/// the kind is heard once. The word is said only before a list that arrived by itself, never before one the user
/// opened or brought back with a key of their own (<c>arrived</c>; the maintainer's answer of 2026-12-20, "Every
/// arriving list"). The kind is always said, here or by the name (<see cref="AskType"/>): <see cref="QuestionKind"/>
/// for a question, <see cref="PermissionKind"/> for a program's request for leave to use a tool,
/// <see cref="ApprovalKind"/> for a plan to approve (the maintainer, 2026-12-15: "make it an approval"),
/// <see cref="AutomationKind"/> for a list that offers to run something for the user (the maintainer, 2026-12-20:
/// "things that you will run should be called automation requests"); in a turn the program began by itself the kind
/// ends with <see cref="AboutBackground"/>. These four are the one table of the kinds' words: a question's name, the
/// opening words, the sentence of a question that waits and the name of an AI assistant's request
/// (<c>Mcp/McpRun.Label</c>) are all built from them. The user's word is the bundle's setting
/// <see cref="BundleSettings.QuestionWord"/>, "Attention" by default, any text, empty for the kind alone. Every window
/// that says such words builds them here, so that a second program beside Claude Code gets the same words (root rule
/// 12). The words of every attention request (docs/axKit/sounds.md, "The attention requests") come from here: whether
/// the word is said (<see cref="Arrived"/>, the one fact), the word and the kind (<see cref="Words"/>), the kind of
/// event they are raised as (<see cref="EventOf"/>), and the name of the request to open an app
/// (<see cref="OpenAppName"/>); a window raises them through its one place, <c>AxKitForm.RequestWord</c>. Pure; tested
/// in <c>tests/AxKit.Tests/QuestionOpeningTests</c>.
/// </summary>
public static class QuestionOpening
{
    /// <summary>The kind of an ordinary question; also how its name in the control area starts ("Question: ", "Question 1 of 2: ").</summary>
    public const string QuestionKind = "Question";

    /// <summary>The kind of a program's request for leave to use a tool (Claude Code's tool call); also how its name in the control area starts ("Permission request: ").</summary>
    public const string PermissionKind = "Permission request";

    /// <summary>The kind of a plan to approve; also how its name in the control area starts ("Approval: ").</summary>
    public const string ApprovalKind = "Approval";

    /// <summary>The kind of a list that offers to run something for the user (an AI assistant's request to run a window command); also how its name starts ("Automation request: ").</summary>
    public const string AutomationKind = "Automation request";

    /// <summary>What follows the kind in a turn the program began by itself (axChatCloud FR-7.3b): "Question about background work".</summary>
    public const string AboutBackground = " about background work";

    /// <summary>The user's word until they change it (the maintainer, 2026-12-20: "change the default pre-string for these dialogs to be attention").</summary>
    public const string DefaultWord = "Attention";

    /// <summary>
    /// The default word of before (2026-12-15 to 2026-12-20). A settings file of that time holds it under its former
    /// member whether or not the user typed it, since every change of the file writes every member, so it is read as
    /// no word of the user's and the default stands (<see cref="BundleSettings.ReadQuestionWord(string)"/>).
    /// </summary>
    public const string FormerDefaultWord = "Action";

    /// <summary>The longest word kept, in characters; the rest is cut.</summary>
    public const int MaxWordLength = 100;

    /// <summary>
    /// The name of the request to open an app that an AI assistant makes through axKit Tools (docs/axKit/mcp.md
    /// MC-6.5a), the notice's title, which the focus reads after the user's word: "Open axTask?". It says what it asks,
    /// so the word is said alone before it, as before every request whose name says what it is.
    /// </summary>
    public static string OpenAppName(string app) => $"Open {app}?";

    /// <summary>
    /// Whether the user's word is said before a request, the one fact of the attention requests (docs/axKit/sounds.md,
    /// "The attention requests"; the maintainer, 2026-12-21: whatever asks him by itself starts with Attention):
    /// <paramref name="byItself"/>, the request arrived by itself, what a program or an AI assistant made appear, the
    /// same fact a list of the control area is shown with (its <c>byItself</c>, by which its Enter is two steps) and a
    /// notice opens with (its <c>Unprompted</c>, by which it chimes); and no key or command of the user's put it before
    /// him now (<paramref name="atUsersCommand"/>: a request that waited and was brought up by his own key, a list of
    /// the window's own he opened, a notice that follows his own command). So the word is never said before a list
    /// whose Enter is one step, nor before a notice that does not chime.
    /// </summary>
    public static bool Arrived(bool byItself, bool atUsersCommand) => byItself && !atUsersCommand;

    /// <summary>The kind as it is said: <see cref="QuestionKind"/>, <see cref="PermissionKind"/>, <see cref="ApprovalKind"/> or <see cref="AutomationKind"/>, with <see cref="AboutBackground"/> after it in a turn begun by itself.</summary>
    public static string Kind(AskType type, bool background) =>
        type switch
        {
            AskType.Permission => PermissionKind,
            AskType.Approval => ApprovalKind,
            AskType.Automation => AutomationKind,
            _ => QuestionKind,
        }
        + (background ? AboutBackground : string.Empty);

    /// <summary>The kind of event a request of <paramref name="type"/> is raised as at the door (docs/axKit/events.md, rule 13), its sound and the words before it alike: an automation request as <see cref="EventKind.AiAsksToRun"/>, every question, permission request and approval as <see cref="EventKind.ProgramAsks"/>.</summary>
    public static EventKind EventOf(AskType type) => type == AskType.Automation ? EventKind.AiAsksToRun : EventKind.ProgramAsks;

    /// <summary>
    /// The opening words: <paramref name="word"/> as <see cref="Cleaned"/> leaves it, then the kind, "Attention.
    /// Question"; the kind alone when the word is empty. A word that ends in its own punctuation takes a space before
    /// the kind ("Attention! Question"), any other a full stop and a space.
    ///
    /// <paramref name="arrived"/>: the list arrived by itself (what a program or an AI assistant made appear), as the
    /// window that shows it knows. When not (a list the user opened with a command of their own, or a question that
    /// waited and was brought up by the user's own key), the word is left out, and the words are those of an empty
    /// word: the kind alone, or nothing (<see cref="Said"/>).
    ///
    /// <paramref name="named"/>: the question's own name, which the focus reads right after these words, starts with
    /// its kind ("Question: ...", "Automation request: ..."). Then the word is said alone, "Attention", so that the kind
    /// is heard once, from the name (the maintainer by ear, 2026-12-15: "it is very weird to hear action question
    /// question"), with <see cref="AboutBackground"/> after it in a turn begun by itself, "Attention about background
    /// work". With no word the kind is said even so: something must cut off what is being read.
    /// </summary>
    public static string Words(AskType type, bool background, string? word, bool named, bool arrived)
    {
        var said = Kind(type, background);
        var own = arrived ? Cleaned(word) : string.Empty;
        if (own.Length == 0)
        {
            return said;
        }

        if (named)
        {
            return background ? own + AboutBackground : own;
        }

        return own + (char.IsPunctuation(own[^1]) ? " " : ". ") + said;
    }

    /// <summary>
    /// Whether a list that arrived by itself leaves the keyboard focus where the user reads (the maintainer, 2026-12-22:
    /// "it should always arrive when it does... but it should not necessarily take the cursor"): <paramref name="reading"/>,
    /// the conversation view is the window's active control, and the user's switch, <paramref name="goWhileReading"/>
    /// (Options, General, Go to a question as it arrives while I read the conversation, off in a new install), is off. The
    /// list is shown in its place all the same, at once; only the focus stays, and the user goes to it with the window's
    /// focus key. No time is part of the rule.
    /// </summary>
    public static bool StaysWithReader(bool reading, bool goWhileReading) => reading && !goWhileReading;

    /// <summary>What follows the key in the words of a list that arrived while the user reads: "Tab goes to it".</summary>
    public const string GoesToIt = " goes to it";

    /// <summary>
    /// The words said once as a list arrives by itself and the focus stays with the reader (<see cref="StaysWithReader"/>),
    /// in place of the focus that would read it: the opening words with the kind, as before a name that is not heard
    /// ("Attention. Permission request"), then the key that goes to it, <paramref name="key"/> as the window's key table
    /// names it ("Tab goes to it"). Nothing of the question's text: its list says it when the focus reaches it.
    /// </summary>
    public static string BesideReader(AskType type, bool background, string? word, string key) =>
        Words(type, background, word, named: false, arrived: true) + ". " + key + GoesToIt;

    /// <summary>How the refusal starts of a command that would put something in place of a list that arrived by itself and waits beside the reader.</summary>
    public const string AnswerFirstWords = "Answer the question first";

    /// <summary>
    /// The words of a command refused while a list that arrived by itself waits in the field's place (Enter on a line of
    /// the view, Recent commands; the second reader's finding of 2026-12-22): such a command would empty the area and
    /// leave the request unanswered. "Answer the question first. Tab goes to it", the key from the window's table.
    /// </summary>
    public static string AnswerFirst(string key) => AnswerFirstWords + ". " + key + GoesToIt;

    /// <summary>
    /// Whether the opening words are said at all as a question takes the focus: always before a list that arrived by
    /// itself (<paramref name="arrived"/>), the user's word being there to be heard at every one (the maintainer by
    /// ear, 2026-12-15: "it did not say my word", of a question that opened while nothing was being read), but for one
    /// case, where <see cref="Words"/> would be the kind alone before a name that says it (<paramref name="named"/>, no
    /// word, or a list the user brought up himself): then only when something is being read that they must cut off
    /// (<paramref name="cuts"/>), since the kind would otherwise be heard twice.
    /// </summary>
    public static bool Said(string? word, bool named, bool cuts, bool arrived) => cuts || !named || (arrived && Cleaned(word).Length > 0);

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

/// <summary>What a program or an AI assistant asks of the user, by which <see cref="QuestionOpening"/> names it: a closed list of four.</summary>
public enum AskType
{
    /// <summary>A question to answer: one of the program's own, and anything that is none of the three below.</summary>
    Question,

    /// <summary>A program asks leave to use a tool: Claude Code's tool call's question.</summary>
    Permission,

    /// <summary>A plan the program wrote and asks to carry out.</summary>
    Approval,

    /// <summary>A list that offers to run something for the user: an AI assistant's request to run a window command through axKit Tools.</summary>
    Automation,
}
