using System.Text.RegularExpressions;

namespace AxChatCloud.Core.Transcript;

/// <summary>
/// The one table of Claude Code's own texts that axChatCloud writes or compares as Claude Code's (root CLAUDE.md rule 12;
/// repair R-28): the labels of the conversation's lines, the words of a question's answers and of the record of an
/// answered question, the row that asks for the user's own words, and the words Claude Code counts background work by.
/// The lines are labelled as Claude Code's screen labels them, so that the conversation reads the same as it always
/// did. When Claude Code changes its words, this file is adjusted and nothing the user hears or presses moves; a test
/// (<c>ClaudeCodeTextsTests</c>) fails when one of the most characteristic texts is written anywhere else. The names
/// of the slash commands are the table <see cref="SlashCommands.All"/>; the stream's own words are
/// <see cref="Streaming.ClaudeCodeStream"/>'s. A second agent program would get a table of its own of the same shape;
/// nothing here is an abstraction over programs.
/// </summary>
public static partial class ClaudeCodeTexts
{
    // ---- Line labels: what a line of the conversation starts with (SPEC.md FR-5, stream-mode.md SM-4.4) ----

    /// <summary>The user's message, and a slash command (<c>you: /model</c>).</summary>
    public const string YouLabel = "you:";

    /// <summary>The first line of a reply.</summary>
    public const string ClaudeLabel = "claude:";

    public const string ToolErrorLabel = "tool error:";

    /// <summary>The line that names a tool call, <c>tool: Read (a.txt)</c>.</summary>
    public const string ToolLabel = "tool:";

    public const string ErrorLabel = "error:";

    /// <summary>The first line of a thinking block that has text: what Claude thought, shown and spoken as its own and never as a reply.</summary>
    public const string ThinkingLabel = "thinking:";

    // ---- What a typed text starts with ----

    /// <summary>The mark of a line for Claude Code's shell, <c>!ls</c>.</summary>
    public const char PromptBang = '!';

    /// <summary>What a slash command starts with.</summary>
    public const char CommandStart = '/';

    // ---- What background work is counted by ("1 shell, 2 agents") ----

    /// <summary>The word for background shells, "1 shell", "2 shells": how <see cref="BackgroundWork.Count"/> knows the kind.</summary>
    public const string CountedShell = "shell";

    /// <summary>The word for background agents, "2 agents": how <see cref="BackgroundWork.Count"/> knows the kind.</summary>
    public const string CountedAgent = "agent";

    // ---- Questions (SPEC.md D33) ----

    /// <summary>The row where Claude waits for the user's own words: "Enter text for option 4 (Other), or Escape for the list:".</summary>
    public const string EnterTextFor = "Enter text for";

    /// <summary>The answer a text row asks the words for, group 1: "Other" in "Enter text for option 4 (Other), or Escape for the list:".</summary>
    [GeneratedRegex(@"^Enter text for option \d+ \((.+?)\)[,:]")]
    public static partial Regex TextPrompt();

    /// <summary>
    /// That row as Claude Code's screen writes it, for the stream's questions, where the model asks for the user's own
    /// words itself (docs/axChatCloud/stream-mode.md SM-7.5): the window names the answer from it.
    /// </summary>
    public static string TextPromptFor(int option, string answer) =>
        $"{EnterTextFor} option {option.ToString(System.Globalization.CultureInfo.InvariantCulture)} ({answer}), or Escape for the list:";

    /// <summary>The answer such a row asks the words for: "Other" in "Enter text for option 4 (Other), or Escape for the list:"; null when it names none.</summary>
    public static string? TextPromptAnswer(string text) =>
        TextPrompt().Match(text) is { Success: true } m ? m.Groups[1].Value : null;

    /// <summary>The quote mark a question's row may start with ("&gt; Which colour …"), which is not read.</summary>
    public const string QuoteMark = "> ";

    /// <summary>The answer after which Claude asks for the user's own words.</summary>
    public const string OtherAnswer = "Other";

    /// <summary>What stands between an answer's name and its explanation.</summary>
    public const string AnswerDash = " — ";

    /// <summary>
    /// What each row of the record of an answered question starts with, one row per question answered: "· Which
    /// colour do you prefer? → Green", the whole question, an arrow, then the answer's name, the names of several
    /// ("Apple, Cherry") or the words typed after Other ("tulip").
    /// </summary>
    public const string AnsweredRowStart = "· ";

    /// <summary>The label of that record as Claude Code's screen prints it, a no-break space and a space after the bullet: what the stream's model writes in its place (docs/axChatCloud/stream-mode.md SM-7.5). The no-break space is written as its escape, so that no rewrite of the file can turn it into a plain one unseen (it did on 2026-12-04).</summary>
    public const string AnsweredLabelText = "●\u00A0 User answered Claude's questions:";

    /// <summary>What stands between the question and the answer on a row of that record.</summary>
    public const string AnsweredArrow = " → ";

    // ---- What the app compares as Claude Code's own ----

    /// <summary>The name of the command that signs in, after which the window says where signing in goes.</summary>
    public const string LoginCommandName = "login";
}
