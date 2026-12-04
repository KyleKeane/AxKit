namespace AxKit.Core.Mcp;

/// <summary>
/// The pure rules of <c>axkit_offer_command</c> (docs/axKit/mcp.md MC-9): a command an AI tool cannot or should not
/// run itself (a sign-in that asks questions, a command its own permissions refuse) is offered to the user, who hears
/// it whole in axClaude's window and alone decides; on Run, axClaude sends it to Claude Code as a <c>!</c> line, as
/// the user's own typing would. Nothing here runs anything: the check of the command, the question's words and the
/// line that is sent.
/// </summary>
public static class McpOffer
{
    /// <summary>The longest command offered: one a listener can still judge by ear.</summary>
    public const int MaxLength = 1000;

    /// <summary>How many offers one window holds for the user at a time; more are refused, so that no client buries the user in questions.</summary>
    public const int MaxWaiting = 3;

    /// <summary>
    /// Why a command is not offered, or null: empty, more than one line, a control character (which could hide part of
    /// it from the listener or press a key in Claude Code), a character that is neither seen nor heard, or too long.
    /// The seventh review of 2026-11-27 (K4): a character <see cref="DisplayText.VisibleCommand"/> writes out as its
    /// code (a zero-width or direction character, a space that is not the plain one) is refused too, nothing of the
    /// offer runs, and the AI tool is told why in the AI caution's terms. Claude Code takes such characters out of its
    /// prompt, so the line it would run is not the one the user heard, and the window's check of its prompt row can
    /// tell neither apart; until then such an offer was shown with the codes written out and sent.
    /// </summary>
    public static string? Refusal(string? command)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            return "No command was given: pass the one line to run as command.";
        }

        if (command.Any(char.IsControl))
        {
            return "The command must be one line without control characters: the user hears it whole before it runs. Join several commands on one line, or offer them one by one.";
        }

        if (DisplayText.HidesInCommand(command.Trim()))
        {
            return $"The command holds a character that is neither seen nor heard (it would be shown as {DisplayText.VisibleCommand(command.Trim())}): the user could not judge what would run, so it is not offered and nothing of it runs. Offer it with plain characters and plain spaces only.";
        }

        return command.Trim().Length > MaxLength
            ? $"The command is longer than {MaxLength} characters, too long to judge by ear: offer a shorter one, or write a script file and offer the line that runs it."
            : null;
    }

    /// <summary>
    /// The command as the question and the explanation show it: every character of it that is neither seen nor heard
    /// (a direction override, a zero-width or tag character; <see cref="DisplayText"/>) written out as its code, so
    /// that what the user judges is what runs. <see cref="Refusal"/> keeps the control characters out; these others
    /// passed unseen until the second review of 2026-11-27. A space that is not the plain one is written out as
    /// well (<see cref="DisplayText.VisibleCommand"/>, the third review of that day): it reads as a space, and a
    /// shell may take it for part of a word. The line that is sent (<see cref="Line"/>) and the copy for the
    /// clipboard are the command as it was offered.
    /// </summary>
    public static string Shown(string command) => DisplayText.VisibleCommand(command.Trim());

    /// <summary>
    /// The reason, or the user's words of a concern, as the question shows it and the /feedback line holds it: one
    /// line, at most 300 characters, empty when none was given. A control character is a blank, and every other
    /// character an offered command may not hold (<see cref="DisplayText.HidesInCommand"/>: a format character, a
    /// space that is not the plain one) is written as its code (the ninth review of 2026-11-29, L2): until then a
    /// zero-width space went into the /feedback line, which Claude Code took out of its prompt. Cut at 300 characters
    /// after the codes are written (the tenth review of 2026-11-29, L4: until then the cut came first, and 300
    /// zero-width spaces made 2400 characters), at a code's boundary and never inside a pair (<see cref="Cut"/>), so
    /// that no half of a character is left to hide and no code is left half written.
    /// </summary>
    public static string Reason(string? reason)
    {
        var line = new string((reason ?? string.Empty).Select(c => char.IsControl(c) ? ' ' : c).ToArray()).Trim();
        return Cut(DisplayText.VisibleCommand(line), 300).Trim();
    }

    /// <summary>
    /// The text cut to <paramref name="length"/> characters at most: one fewer where the cut would split a pair, and in
    /// front of a code <see cref="DisplayText"/> wrote ("‹U+200B›") that the cut would split: one whose mark opens
    /// within one code's length in front of the cut and closes past it (the eleventh review of 2026-11-30, L5: until
    /// then any mark in front of the cut that never closed, "‹U+ is how" written by a person early in a long text, cut
    /// the text back to it).
    /// </summary>
    private static string Cut(string text, int length)
    {
        if (text.Length <= length)
        {
            return text;
        }

        var end = char.IsHighSurrogate(text[length - 1]) ? length - 1 : length;
        // The mark is looked for alone: a code the cut splits may keep only its first characters in front of the cut.
        var open = text.LastIndexOf('‹', end - 1);
        if (open >= 0 && end - open < LongestCode && text.AsSpan(open).StartsWith("‹U+", StringComparison.Ordinal) && text.IndexOf('›', open) is var close && (close < 0 || close >= end))
        {
            end = open;
        }

        return text[..end];
    }

    /// <summary>The length of the longest code <see cref="DisplayText"/> writes, "‹U+10FFFF›".</summary>
    private const int LongestCode = 10;

    /// <summary>
    /// The answers of the question, in the control area's list (MC-9.4). The first is the one an Enter pressed by
    /// accident takes, and it only explains; running is the second, and never where the list starts.
    /// </summary>
    public static readonly IReadOnlyList<string> Answers =
    [
        "1. Explain this command",
        "2. Yes, run it",
        "3. No, do not run it",
        "4. No, copy it to the clipboard instead",
        "5. No, and report a concern about it",
    ];

    public const int Explain = 0;
    public const int Run = 1;
    public const int No = 2;
    public const int Copy = 3;
    public const int Concern = 4;

    /// <summary>The name of the field that follows Report a concern: an instruction, with what Enter and Escape do.</summary>
    public const string ConcernName = "Command offer. Type what concerns you about this command, or leave it empty. Enter opens Claude Code's feedback with it, for you to review before it is sent. Escape goes back";

    /// <summary>
    /// The line that opens Claude Code's own feedback with the concern (MC-9.8): the command, the reason given and the
    /// user's words on one line, 1500 characters at most, the cut never inside a pair or a written code (the tenth
    /// review of 2026-11-29, L4). Claude Code shows it for review; nothing here sends it.
    /// </summary>
    public static string ConcernLine(string client, string command, string? reason, string? concern)
    {
        var why = Reason(reason);
        var words = Reason(concern);
        var text = $"Concern about a command {McpRun.Speaker(client)} offered me to run myself (axKit, axkit_offer_command). The command: {command.Trim()} "
            + $"The reason given: {(why.Length > 0 ? why : "none")} My concern: {(words.Length > 0 ? words : "not stated")}";
        return "/feedback " + Cut(text, 1500);
    }

    /// <summary>What every offer's name starts with, and no question of Claude's: with the chime of its own, what tells the two apart though they are answered alike.</summary>
    public const string Label = "Command offer";

    /// <summary>
    /// How far a request reaches, said right after the label in every question's name and under "How far it reaches"
    /// in its explanation (the user's decision of 2026-11-13: one place that tells when something breaks out of a
    /// window). Two reaches ask: a window's own command that acts outside its window, and a shell command, which runs
    /// on the computer outside axKit. A command that stays in its window asks nothing and is only said as it runs.
    /// </summary>
    public const string ReachWindow = "it acts outside this window";
    public const string ReachComputer = "it runs on your computer, outside axKit";

    /// <summary>What every question's name starts with: the label and the reach, "Command offer: it acts outside this window".</summary>
    public static string Start(string reach) => $"{Label}: {reach}";

    /// <summary>The list's name, read each time the focus comes to it: the label and the reach, who offers, the command whole, and that an AI wrote it (<see cref="AiCaution"/>).</summary>
    public static string AskName(string client, string command) =>
        $"{Start(ReachComputer)}. {McpRun.Speaker(client)} offers a command for you to run: {Shown(command)}. {AiCaution.Short(McpRun.Speaker(client))}";

    /// <summary>What the read in full key (F7, the bundle's) reads: the name and the reason.</summary>
    public static string AskText(string client, string command, string? reason)
    {
        var why = DisplayText.Visible(Reason(reason));
        return AskName(client, command) + (why.Length > 0 ? $". Its reason: {why}" : string.Empty);
    }

    /// <summary>The breakdown as the explanation shows it: its lines kept, every other control character a space, at most 4000 characters.</summary>
    public static string Details(string? details)
    {
        var text = new string((details ?? string.Empty).Replace("\r\n", "\n").Select(c => c != '\n' && char.IsControl(c) ? ' ' : c).ToArray()).Trim();
        return text.Length > 4000 ? text[..4000] : text;
    }

    public const string ExplainTitle = "Command offer: about this command";

    /// <summary>
    /// The explanation, a text to read by line and by heading: the command, the reason, the breakdown the AI tool
    /// gave of each part with the pages it names (its own words, shown as such), and what running means.
    /// </summary>
    public static string ExplainText(string client, string command, string? reason, string? details)
    {
        var who = McpRun.Speaker(client);
        // The AI tool's own words, with nothing in them unseen (DisplayText), a breakdown's lines kept.
        var why = DisplayText.Visible(Reason(reason));
        var parts = string.Join("\n", Details(details).Split('\n').Select(DisplayText.Visible));
        return $"# Read this first\n\n{AiCaution.Command(who)}\n\n"
            + "# How far it reaches\n\nIt runs on your computer, outside axKit and outside any window. It is a shell command: it can read, change and delete what your account can, start programs and use the network. axKit sets no limit on it.\n\n"
            + $"# The command\n\n{Shown(command)}\n\n"
            + $"# Why {who} offers it\n\n{(why.Length > 0 ? why : "No reason was given.")}\n\n"
            + (parts.Length > 0 ? $"# What each part does, in {who}'s words\n\n{parts}\n\n" : string.Empty)
            + "# What your answers do\n\n"
            + "Yes, run it sends the command to Claude Code as a line that starts with an exclamation mark, as if you had typed it. It runs in Claude Code's own shell, in this session's folder, without Claude Code's permission check, and what it prints joins the conversation.\n\n"
            + "No, do not run it sends nothing. No, copy it to the clipboard instead puts the command on your clipboard, in place of what was there, and sends nothing. No, and report a concern about it asks for your words, then opens Claude Code's own feedback with the command and your concern, where you review the report before anything goes to Anthropic.\n\n"
            + "While the question shows you can read the conversation: Tab or Alt+2 goes there, and Tab or Alt+1 comes back.";
    }

    /// <summary>The line sent to Claude Code: its shell mode's mark, a space, the command.</summary>
    public static string Line(string command) => "! " + command.Trim();

    /// <summary>What the AI tool is told once the offer waits for the user: to end its turn, since the question shows only then.</summary>
    public const string Waiting = "The user will be asked in axClaude's window once your turn has ended, and hears the command whole, with your reason and details on request. Say in a few words what the command is for, then end your turn: on Yes it is sent as a ! line and what it prints joins the conversation; on No nothing is sent.";

    /// <summary>
    /// What an axClaude window answers an offer (stream-mode.md SM-5.6, measured 2026-11-25): the window runs Claude
    /// Code over its stream, where a <c>!</c> line runs nothing and goes to the model as a message, so nothing is offered
    /// that could not be sent. A command <see cref="Refusal"/> refuses is told why first, and a stopped Claude Code that
    /// nothing runs; otherwise the tool is told to name the command to the user.
    /// </summary>
    public static string InAxClaude(string? command, bool claudeRuns) =>
        Refusal(command) ?? (claudeRuns ? NotOverStream : NotRunning);

    /// <summary>What the AI tool is told while Claude Code runs over its stream in the window.</summary>
    public const string NotOverStream = "This axClaude window runs Claude Code over its stream, where a command cannot be sent for the user to run. Tell the user the command and that they can run it themselves, for example in axTerminal.";

    /// <summary>What the AI tool is told while Claude Code does not run in the window.</summary>
    public const string NotRunning = "Claude Code is not running in this axClaude window: nothing to send the command to.";

    /// <summary>What the AI tool is told when it runs outside axClaude: there is no window to ask in.</summary>
    public const string NoWindow = "This works only for a Claude Code that runs inside an axClaude window, and no axClaude window holds this session: ask the user to type the command themselves as a ! line.";
}
