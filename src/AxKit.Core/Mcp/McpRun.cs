using System.Text.Json.Nodes;

namespace AxKit.Core.Mcp;

/// <summary>One command of a window as <c>axkit_window_run</c> matches it: its label with its letter, and the menus that hold its item ("Navigate, Next"), empty for a key without an item.</summary>
public sealed record McpCommandName(string Label, string Menu);

/// <summary>
/// What an act command would act on (docs/axKit/mcp.md MC-7.3): <paramref name="Shown"/>, the few words the question
/// names it by ("report.pdf in files"), and <paramref name="Identity"/>, what the user's Run compares (axFile's full
/// paths, the item apps' list and item file), so that two selections with the same short words are never taken for
/// one. <see cref="Of"/> for a target whose words say it whole. <see cref="Names"/>, the selected things a command acts on
/// (axFile's selected entries, the selected rows of an item window), names each of them whole: the question's explanation
/// gives them one a line, and where the list's name or the notice cuts words that list them it says how many more there
/// are. <see cref="Folder"/>, where the target's words name a folder by its last part (axFile's), is its full path.
/// </summary>
public sealed record RunTarget(string Shown, string Identity)
{
    public static readonly RunTarget None = new(string.Empty, string.Empty);

    public static RunTarget Of(string shown) => new(shown, shown);

    /// <summary>The selected things the command acts on, each whole, in the window's order; empty when nothing is selected.</summary>
    public IReadOnlyList<string> Names { get; init; } = [];

    /// <summary>The folder the target is in, by its full path, which the question's explanation ends with; empty where the words say where.</summary>
    public string Folder { get; init; } = string.Empty;
}

/// <summary>
/// What a command would send (docs/axKit/mcp.md MC-7.3a): <paramref name="Words"/>, as the question says it, and
/// <paramref name="Raw"/>, what the user's Yes compares (the field's text itself, the key, the tool and its arguments,
/// the clip and the window it goes into), so that two payloads whose words read alike are never taken for one.
/// <see cref="Of"/> for a payload whose words say it whole.
/// </summary>
public sealed record RunPayload(string Words, string Raw)
{
    public static RunPayload Of(string words) => new(words, words);
}

/// <summary>
/// The pure rules of <c>axkit_window_run</c> (docs/axKit/mcp.md MC-7): the words of a refusal (a closed door, control
/// off), how a command's name is matched, and what the window says when a command ran. The window does the running
/// (<c>AxKit.Forms/AxKitForm.Mcp.cs</c>); the switch is the app's control (<see cref="McpAccess"/>). Tested
/// in <c>tests/AxKit.Tests/McpTests</c>.
/// </summary>
public static class McpRun
{
    /// <summary>Where a sensitive window's door is opened (MC-4.6; the maintainer's decision of 2026-12-03): its Session menu, which holds what lasts for this window alone.</summary>
    public const string SessionOpen = "Session, Open this window to axKit Tools";

    /// <summary>Where a sensitive window's door is closed, beside <see cref="SessionOpen"/>.</summary>
    public const string SessionClose = "Session, Close this window to axKit Tools";

    /// <summary>
    /// What a program is told while an app's door of axKit Tools is closed (MC-6.4), naming the app and where the user
    /// opens it: the switch in the axKit menu for a standard app; for a sensitive app, that only the user opens it, in
    /// its window's Session menu. <paramref name="appVerb"/> in any case.
    /// </summary>
    public static string Closed(string appVerb)
    {
        var app = Dispatch.OfVerb(appVerb) ?? throw new ArgumentException($"No app has the verb {appVerb}.", nameof(appVerb));
        return app.Sensitive
            ? $"{ClosedStart}{app.Name}, a sensitive app: only the user opens it, in its window: {SessionOpen}."
            : $"{ClosedStart}{app.Name}: axKit menu, axKit Tools, axKit Tools can read this app.";
    }

    /// <summary>
    /// What a program is told by a window that holds a file or folder in axKit's own folders (MC-7.0a: the saved
    /// reports in axList, a settings file in an editor), whatever its app's switches say: such a window answers no read,
    /// no run and no tool, and is left out of the list of windows. The place itself is not named: it is the user's.
    /// </summary>
    public static string OnAxKitPlace(string appVerb)
    {
        var app = Dispatch.OfVerb(appVerb) ?? throw new ArgumentException($"No app has the verb {appVerb}.", nameof(appVerb));
        return $"{OnAxKitPlaceStart}{app.Name} window: it holds a file or folder {ToolPaths.Rules[0]}.";
    }

    /// <summary>The start of <see cref="OnAxKitPlace"/>'s sentence, before the app's name.</summary>
    private const string OnAxKitPlaceStart = "axKit Tools never reach this ";

    /// <summary>
    /// The decision of MC-7.0a: <see cref="OnAxKitPlace"/>'s words when any of the places a window holds is axKit's own
    /// by <paramref name="axKits"/>, null when none is. The window's pipe asks it with the full judgement
    /// (<see cref="ToolDoor.IsAxKitPlace"/>) on its own thread; the window's thread, for places that changed since, with
    /// the judgement of the path as written (<see cref="ToolDoor.IsAxKitPlaceAsWritten"/>), which asks nothing of the disk.
    /// </summary>
    public static string? PlaceRefusal(string appVerb, IEnumerable<string> places, Func<string, bool> axKits) =>
        places.Any(axKits) ? OnAxKitPlace(appVerb) : null;

    /// <summary>What a program is told while an app's door is open to reading and not to control (MC-7.2), naming the app and where the user turns control on.</summary>
    public static string ControlOff(string appVerb)
    {
        var app = Dispatch.OfVerb(appVerb) ?? throw new ArgumentException($"No app has the verb {appVerb}.", nameof(appVerb));
        return app.Sensitive
            ? $"{ControlOffStart}{app.Name}, a sensitive app: only the user opens it for control, in its window: {SessionClose}, then {SessionOpen}, Read and control."
            : $"{ControlOffStart}{app.Name}: axKit menu, axKit Tools, axKit Tools can control this app.";
    }

    /// <summary>
    /// Why a second command chosen inside a run through axKit Tools does not run: whatever a run sets off is asked at the gate
    /// as the tool's (<see cref="CommandGate"/>, origin <see cref="CommandOrigin.ToolCaller"/>), and only a command the tool could run itself without
    /// a question runs. The reason after "not run:", as the user hears it.
    /// </summary>
    public static string SecondCommand(CommandRefusal why) => why == CommandRefusal.Withheld
        ? "it was chosen inside an AI assistant's run, and it is never run through axKit Tools"
        : "it was chosen inside an AI assistant's run, and it acts outside the window, which only you choose";

    /// <summary>
    /// The gate's answer for a menu item clicked by any other origin while <paramref name="runner"/>'s run is under way
    /// on the window's thread: null when no run is under way (the click is whoever's it is), or when the tool could
    /// have run the item itself without a question (it then runs as the tool's); else the reason after "not run:"
    /// (<see cref="SecondCommand"/>), for an item withheld from the tools or one that asks first. The window's
    /// conditions were asked for the run itself. <c>AxKitForm.ClickFor</c> asks it.
    /// </summary>
    public static string? SecondCommandRefusal(string? runner, CommandMark mark, bool forAxKitTools)
    {
        if (runner is null)
        {
            return null;
        }

        // Security rule SR-11: A command that a program's run sets off inside the window is held at the same gate as the program's own command.
        var verdict = CommandGate.Decide(CommandOrigin.ToolCaller, mark, new CommandState { NeverForAxKitTools = !forAxKitTools });
        return verdict.Answer == CommandAnswer.RunsAndIsSaid ? null : SecondCommand(verdict.Why);
    }

    /// <summary>What the window says when the command palette would open inside a run through axKit Tools: the palette is never theirs; its list of commands is axkit_window_commands.</summary>
    public const string PaletteNotForTools = "Command palette not opened: it is never opened through axKit Tools";

    /// <summary>Why a run that waited does not run, when control was turned off meanwhile (MC-7.3): the reason after "not run:".</summary>
    public const string ControlTurnedOff = "axKit Tools can no longer control this app";

    /// <summary>What the tool answers while the window shows a Windows dialog (MC-7.3).</summary>
    public const string DialogShown = "The window shows the user a Windows dialog: commands run once the user has closed it.";

    /// <summary>What the tool answers for an act within a minute of the user's No (MC-7.3): whichever client asks, the window asks no more.</summary>
    public const string DeniedLately = "The user said no to a program's request a moment ago; this window asks no more within a minute.";

    /// <summary>What the tool answers while the window shows a notice (MC-7.3), which it names by its title.</summary>
    public static string NoticeShown(string? title) =>
        $"{NoticeShownStart}{title}: commands run once the user has answered it, and axKit Tools never answer it.";

    /// <summary>The start of <see cref="NoticeShown"/>'s sentence, before the notice's title.</summary>
    private const string NoticeShownStart = "The window shows the user a notice, ";

    /// <summary>The start of <see cref="Closed"/>'s sentence, before the app's name.</summary>
    private const string ClosedStart = "axKit Tools are closed for ";

    /// <summary>The start of <see cref="ControlOff"/>'s sentence, before the app's name.</summary>
    private const string ControlOffStart = "axKit Tools cannot control ";

    /// <summary>
    /// The gate's own name (<see cref="CommandRefusal"/>) of a refusal whose sentence is one of this class's, read off
    /// the sentence, for the log of axKit Tools, which writes a sensitive window's refusal by its kind alone (MC-6.6): the
    /// sentence can quote the title of the notice the window shows, and such a title can hold a name of the window's
    /// content. The list of an AI's request and the program's own question are a notice to the gate. Null for a
    /// sentence the gate did not give (a name no command has, a field, a path), which the log writes without a kind.
    /// </summary>
    public static string? RefusalKind(string sentence) => sentence switch
    {
        _ when sentence.StartsWith(NoticeShownStart, StringComparison.Ordinal) || sentence == RequestWaits || sentence == ProgramAsks => nameof(CommandRefusal.Notice),
        _ when sentence.StartsWith(ClosedStart, StringComparison.Ordinal) || sentence.StartsWith(OnAxKitPlaceStart, StringComparison.Ordinal) => nameof(CommandRefusal.AppNeverRun),
        _ when sentence.StartsWith(ControlOffStart, StringComparison.Ordinal) => nameof(CommandRefusal.RunCommandsOff),
        _ when sentence == KeyTest.AxKitToolsRefusal => nameof(CommandRefusal.KeyTest),
        DialogShown => nameof(CommandRefusal.Dialog),
        UserBusy => nameof(CommandRefusal.UserBusy),
        DeniedLately => nameof(CommandRefusal.DeniedLately),
        _ => null,
    };

    /// <summary>
    /// What the tool answers while the window shows the list of an AI's request, the question an act command asks
    /// first (MC-7.3): to the gate that list is a notice, over the window or in the window's place at the bottom, and
    /// it has no title to name.
    /// </summary>
    public const string RequestWaits = "The window asks the user about a command an AI assistant asked to run: commands run once the user has answered it, and axKit Tools never answer it.";

    /// <summary>
    /// The words of a refusal the gate gave the path of axKit Tools (<see cref="CommandGate"/>,
    /// docs/axKit/command-language.md section 3): one sentence per reason, each written once, here or where this
    /// points. Only the reasons that path can get: a name's refusals are <see cref="Find"/>'s, and the first switch is
    /// the pipe's own answer; any other reason is a mistake of the caller.
    /// </summary>
    public static string Refusal(CommandRefusal why, string appVerb, string? noticeTitle) => why switch
    {
        CommandRefusal.AppNeverRun => Dispatch.OfVerb(appVerb) is { Sensitive: true } ? Closed(appVerb) : throw new ArgumentOutOfRangeException(nameof(appVerb), appVerb, "a standard app, whose closed door is the pipe's own answer"),
        CommandRefusal.RunCommandsOff => ControlOff(appVerb),
        CommandRefusal.KeyTest => KeyTest.AxKitToolsRefusal,
        CommandRefusal.Notice => NoticeShown(noticeTitle),
        CommandRefusal.Dialog => DialogShown,
        CommandRefusal.UserBusy => UserBusy,
        CommandRefusal.DeniedLately => DeniedLately,
        _ => throw new ArgumentOutOfRangeException(nameof(why), why, "no refusal of axkit_window_run"),
    };

    /// <summary>
    /// The command a name gives (MC-7.1), found by the bundle's one resolver (<see cref="CommandNames.Resolve"/>,
    /// docs/axKit/user-workflows.md WF-1.7): the label as <c>axkit_window_commands</c> lists it or as the palette shows
    /// it (its letter's marker and dots do not matter, nor case); <paramref name="menu"/>, when given, the menus that
    /// hold it ("Navigate, Next"), which tells apart two commands of one name; or, without a menu, the whole line as the
    /// palette lists it without its key ("Heading, Navigate, Next"). The index in <paramref name="commands"/>, or the
    /// refusal that says why none, in this tool's own sentences, which scripts and tests expect word for word.
    /// </summary>
    public static (int Index, string? Refusal) Find(IReadOnlyList<McpCommandName> commands, string? name, string? menu)
    {
        var names = commands.Select(command => new CommandName(command.Label, command.Menu)).ToList();
        var found = CommandNames.Resolve(names, name, menu);
        // The nearest commands, as the checks' do step names them (command-language.md section 8 (b)): one rule for both.
        var nearest = found.Candidates.Select(i => CommandNames.Line(names[i])).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return found.Match switch
        {
            CommandMatch.Found => (found.Index, null),
            CommandMatch.NoName => (-1, "Name the command, as axkit_window_commands lists it."),
            CommandMatch.Unknown when nearest.Count > 0 => (-1, $"The window has no command {found.Wanted}; the nearest: {string.Join("; ", nearest)}. axkit_window_commands lists them all."),
            CommandMatch.Unknown => (-1, $"The window has no command {found.Wanted}: axkit_window_commands lists them."),
            CommandMatch.UnknownInMenu => (-1, $"The window has no command {found.Wanted} in the menu {found.WantedMenu}: axkit_window_commands lists the commands with their menus."),
            _ when Menus(commands, found.Candidates) is [var only] =>
                (-1, $"The window has several commands named {found.Wanted}, all {(only == NoMenu ? "with no menu" : "in the menu " + only)}: neither the name nor the menu tells them apart, and none was run."),
            _ => (-1, $"The window has several commands named {found.Wanted}: give the menu too, one of: {string.Join("; ", Menus(commands, found.Candidates))}."),
        };
    }

    /// <summary>What an ambiguous name's commands are told apart by: their menus, each once, in the list's order (docs/axKit/user-workflows.md WF-1.5).</summary>
    private static List<string> Menus(IReadOnlyList<McpCommandName> commands, IReadOnlyList<int> candidates) =>
        [.. candidates.Select(i => commands[i].Menu.Length > 0 ? commands[i].Menu : NoMenu).Distinct(StringComparer.OrdinalIgnoreCase)];

    private const string NoMenu = "no menu";

    /// <summary>
    /// The names Claude Code gives itself in MCP's <c>initialize</c>, which the window says as "Claude" (MC-7.5); matched
    /// whole, so that a client that only starts with the word ("Claudette", "claude-whatever") is said by its own name.
    /// </summary>
    public static readonly IReadOnlyList<string> ClaudeCodeNames = ["claude-code", "Claude Code", "claude"];

    /// <summary>How long after the user's last key or mouse move a window in front refuses a run (MC-7.8, MC-D8), so that no command moves the caret or the focus under the user's hands.</summary>
    public const int UserBusyMs = 3000;

    /// <summary>The refusal while the user works in the window (MC-7.8).</summary>
    public const string UserBusy = "The user is working in this window right now (a key or the mouse within the last 3 seconds): commands run in a window in front only while the user pauses. Try again in a moment.";

    /// <summary>
    /// Why a run that was accepted did not happen (MC-7.8): the user began to work in the window between the check
    /// and the moment the window took the run up. The answer's <c>notRun</c> holds it ("Find did not run: the user
    /// was working in the window."), and nothing ran, so a client may ask again.
    /// </summary>
    public const string UserWasBusy = "the user was working in the window";

    /// <summary>MC-7.8: whether a run is refused because the user is working in the window: it is in front and the user's last input is more recent than <see cref="UserBusyMs"/>.</summary>
    public static bool IsUserBusy(bool inFront, long idleMs) => inFront && idleMs >= 0 && idleMs < UserBusyMs;

    /// <summary>Who ran it, as the user hears it at a sentence's start (MC-7.5): "Claude" for Claude Code by one of its own names (<see cref="ClaudeCodeNames"/>, any case), the client's own name otherwise, its hidden characters made visible and at most 40 characters; "An AI assistant that gave no name" for none (<see cref="McpAudit.UnnamedClient"/>), with a small letter inside a sentence (<see cref="AiCaution.InLine"/>).</summary>
    public static string Speaker(string client)
    {
        var name = DisplayText.Visible(client.Trim());
        if (ClaudeCodeNames.Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            return "Claude";
        }

        return name.Length == 0 ? McpAudit.UnnamedClient : name.Length > 40 ? name[..40] : name;
    }

    /// <summary>What the window says as a command runs through axKit Tools (MC-7.5): "Claude ran Word wrap".</summary>
    public static string Said(string client, string label, string? text = null) => $"{Speaker(client)} ran {Named(label, text)}";

    /// <summary>The longest text a run carries for the field a command asks for (MC-7.9): a field of one line.</summary>
    public const int TextLimit = 1000;

    // Security rule SR-112: The text of a run through axKit Tools is one line of at most 1000 characters.
    /// <summary>
    /// MC-7.9: why a run's text is refused before anything runs, or null: a field a command asks for takes one line of
    /// at most <see cref="TextLimit"/> characters. Null for no text.
    /// </summary>
    public static string? TextRefusal(string? text) => text switch
    {
        null => null,
        { Length: 0 } => "The text is empty: leave it out for a command that asks for none.",
        { Length: > TextLimit } => $"The text is longer than {TextLimit} characters: the field a command asks for takes one line.",
        _ when text.Contains('\n') || text.Contains('\r') => "The text has a line break: the field a command asks for takes one line.",
        _ => null,
    };

    /// <summary>MC-7.9: what the answer says when the command ran and opened no field for the text.</summary>
    public const string TextNotAsked = "The command asked for no text, so the text was not used.";

    /// <summary>MC-7.9: what the answer says when the field the command opened hides what is typed (a password): axKit Tools never fill one.</summary>
    public const string TextHidden = "The command asks for a password, which axKit Tools never type: the user answers its question.";

    /// <summary>MC-7.10: what <c>axkit_window_field</c> answers when the window shows no form.</summary>
    public const string NoForm = "The window shows no form: axkit_window_state names the notice it shows, if any. A form's fields are listed under form there.";

    /// <summary>MC-7.10: what it answers for a call without a field.</summary>
    public const string NoFieldNamed = "Name the field: its number, its name or its key, as axkit_window_state lists them under form.";

    /// <summary>MC-7.10: what it answers for a field the form does not have.</summary>
    public static string NoSuchField(string field) => $"The form has no field {ShownTarget(field)}: axkit_window_state lists its fields under form.";

    /// <summary>MC-7.10: what the window says as an AI assistant puts the focus on a field: "Claude moved to Due".</summary>
    public static string MovedTo(string client, string field) => $"{Speaker(client)} moved to {ShownTarget(field)}";

    /// <summary>
    /// A command's label as the user hears it, with the text it is run with when there is one (MC-7.9): "Find with
    /// the text budget". A long text is cut here (<see cref="ShownText"/>) and says that more follows; the explanation
    /// and the question's own text show it whole (<see cref="WholeText"/>).
    /// </summary>
    public static string Named(string label, string? text) =>
        text is null ? CommandNames.Plain(label) : $"{CommandNames.Plain(label)} with the text {ShownText(text)}";

    /// <summary>
    /// What a text an AI assistant gave ends with where a name, a title or the words of a run show only its beginning
    /// (MC-7.9), as the stream's question says it of a long command. The question's explanation and text show the
    /// rest; a run that asks nothing (a command that only reads or changes the window) has typed it into the field.
    /// </summary>
    public const string MoreFollows = ", and more";

    /// <summary>
    /// MC-7.9: the text of a run as a list's name or a title shows it: on one line, its hidden characters made visible,
    /// at most <see cref="TargetShownLength"/> characters and then <see cref="MoreFollows"/>, never cut without a word
    /// (up to 1000 characters are typed, and three dots after 200 would be all that says so).
    /// </summary>
    public static string ShownText(string text)
    {
        var line = WholeText(text);
        return line.Length > TargetShownLength ? line[..TargetShownLength].TrimEnd() + MoreFollows : line;
    }

    /// <summary>MC-7.9: the text of a run whole, on one line, its hidden characters made visible (<see cref="DisplayText"/>): what the explanation and the question's text show, so that every character that would be typed can be read first (bundle AX-11.12).</summary>
    public static string WholeText(string text) => DisplayText.Visible(text.ReplaceLineEndings(" ").Trim());

    // Security rule SR-121: The headings of the explanation of a program's request, and of its question's text, are axKit's own.
    /// <summary>
    /// A text that is not axKit's own as the question's text and its explanation put it at the start of a line (who
    /// asks, the command's name, the run's text, what it sends, what it would act on, each selected thing): the
    /// explanation is read by heading (<see cref="MarkdownOutline"/>, a notice's heading keys), and its headings are
    /// axKit's own. A line that would read there as a heading, or as the start of a code block or of a comment,
    /// either of which would take the headings after it away (<see cref="MarkdownBlocks"/>'s own judgement of each),
    /// has its first character written as its code, "‹U+0023› Notes" for "# Notes", as a character that is not seen
    /// is written (<see cref="DisplayText"/>): every character is still read, and the line is a line of words. A line
    /// of only "=" or only "-" is written so only where a line with words stands directly above it in the text given,
    /// where it would underline that line into a heading: the second and later of the selected things, which are
    /// given here as one text, and a later line of a text of several. The first line is put under a blank line or at
    /// the text's start by every caller, where it underlines nothing, so "---" alone is as it was. Any other line is
    /// as it was too, so that a name, a path or a command is heard unchanged. Not in <see cref="WholeText"/>, which
    /// also gives a text inside a sentence (a name, a title, what is said of a run), where it starts no line and
    /// nothing is to be changed, and which what a command sends does not pass.
    /// </summary>
    public static string OnItsOwnLine(string text)
    {
        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            lines[i] = StartsNoBlock(lines[i], underWords: i > 0 && !string.IsNullOrWhiteSpace(lines[i - 1]));
        }

        return string.Join('\n', lines);
    }

    /// <summary>
    /// One line as <see cref="OnItsOwnLine"/> gives it, a "\r" at its end not read, as the reader drops it;
    /// <paramref name="underWords"/>: the line above it in the same text has words, so that a line of "=" or "-"
    /// would underline it.
    /// </summary>
    private static string StartsNoBlock(string line, bool underWords)
    {
        var words = line.TrimStart(' ', '\t');
        var read = words.TrimEnd('\r');
        var starts = MarkdownBlocks.HeadingLevel(read) > 0 || (underWords && MarkdownBlocks.SetextLevel(read) > 0)
            || MarkdownBlocks.FenceRun(read).Length > 0 || read.StartsWith("<!--", StringComparison.Ordinal);
        return starts ? $"{line[..^words.Length]}‹U+{(int)words[0]:X4}›{words[1..]}" : line;
    }

    /// <summary>
    /// A field's text as the question for a tool's run says what will be sent (MC-7.3a), the line count first every
    /// time: <see cref="EmptyLine"/> when the field is empty, "1 line: git status", "2 lines, line 1: git status; line 2:
    /// exit", an empty line of several "line 2 empty",
    /// without a colon; every hidden character made visible (<see cref="DisplayText"/>), nothing trimmed, so that what
    /// is heard is what goes. Inside a line of several, a semicolon followed by " line " is written as its code, so
    /// that no line can read as a line break and the next line's number. The raw text beside the words is what the
    /// user's Yes compares.
    /// </summary>
    public static RunPayload SentText(string text)
    {
        if (text.Length == 0)
        {
            return new RunPayload(EmptyLine, text);
        }

        var lines = text.ReplaceLineEndings("\n").Split('\n');
        var words = lines.Length == 1
            ? $"1 line: {DisplayText.Visible(lines[0])}"
            : $"{lines.Length} lines, " + string.Join("; ", lines.Select((line, i) => line.Length == 0 ? $"line {i + 1} empty" : $"line {i + 1}: {LineOfSeveral(line)}"));
        return new RunPayload(words, text);
    }

    /// <summary>One line of several as <see cref="SentText"/> says it: visible, and the words that start a line's number written so that no line holds them.</summary>
    private static string LineOfSeveral(string line) =>
        DisplayText.Visible(line).Replace(LineBreakWords, "‹U+003B› line ", StringComparison.Ordinal);

    /// <summary>What separates the lines of several in <see cref="SentText"/>'s words, before the next line's number.</summary>
    private const string LineBreakWords = "; line ";

    /// <summary>
    /// What an empty field sends, as the question says it, in axTerminal, the one window whose send writes Enter alone
    /// for it: Enter alone, and what the program under the window does with it, which runs what stands on its line or
    /// answers what it asks there. The words say both, so that a yes to "an empty line" is never a yes to nothing; no
    /// text reads as them, since a line that holds them says "1 line: " first. A window whose send takes nothing from
    /// an empty field says <see cref="NothingFromField"/> (<see cref="SentOrNothing"/>).
    /// </summary>
    public const string EmptyLine = "an empty line, Enter alone, which runs or answers whatever the program's line holds now";

    /// <summary>
    /// A field's text as the question says it (MC-7.3a) in a window whose send takes nothing from a field of blanks
    /// alone and refuses in words of its own (axChatCloud's Send message, "Nothing to send"; axChatLocal's Send the
    /// message, "Type a message"; axCalc's Answer, "Type an expression"): <see cref="NothingFromField"/> there, the
    /// field's text kept as the raw text the Yes compares; any other text as <see cref="SentText"/> says it. Blanks are
    /// judged as those sends judge them (a field whose text trims to nothing).
    /// </summary>
    public static RunPayload SentOrNothing(string text) =>
        string.IsNullOrWhiteSpace(text) ? new RunPayload(NothingFromField, text) : SentText(text);

    /// <summary>What a send that takes nothing from an empty field says it sends (<see cref="SentOrNothing"/>).</summary>
    public const string NothingFromField = "nothing: the field holds no text";

    /// <summary>What axClipboard's Paste says of an empty clip (<see cref="SentPaste"/>): no such clip is kept, and none would be pasted.</summary>
    public const string NothingFromClip = "nothing: the clip is empty";

    /// <summary>
    /// What a run through axKit Tools is refused with when no axKit window is in front to say it (MC-7.5a): a change the user
    /// would not hear is not done.
    /// </summary>
    public const string NotHeard = "Not done: no axKit window is in front, so the user would not hear it.";

    /// <summary>
    /// What the axKit window in front says of a change run through axKit Tools in another window (MC-7.5a): the app, what
    /// that window holds open (the first part of its title, when the title names one), the command and who ran it:
    /// "axTerminal, work: Bookmark this line, run by Claude". The window in front keeps the line in its recent actions and
    /// hands it to a tool that reads what it said, so a sensitive window (<paramref name="sensitive"/>, MC-4.6) is named
    /// by its app alone, its title left out, a command that is an entry of a list of the user's own things by its menus
    /// and its number (<see cref="RecentActions.LabelOrEntryNumber"/>, <paramref name="menus"/> the command's menu path),
    /// and who ran it by <see cref="SensitiveSpeaker"/> inside a sentence (<see cref="AiCaution.InLine"/>), never the name the tool gave itself, as the sensitive
    /// window's own record holds it: "axPass: Lock, run by an AI assistant".
    /// </summary>
    public static string HeardInFront(string app, string title, string label, string menus, string client, bool sensitive)
    {
        if (sensitive)
        {
            return $"{app}: {RecentActions.LabelOrEntryNumber(label, menus)}, run by {AiCaution.InLine(SensitiveSpeaker)}";
        }

        var first = title.Split(AxKitWindows.Separator)[0].Trim();
        var what = first.Length == 0 || string.Equals(first, app, StringComparison.Ordinal) ? string.Empty : AxKitWindows.Separator + DisplayText.Visible(first);
        return $"{app}{what}: {CommandNames.Plain(label)}, run by {AiCaution.InLine(Speaker(client))}";
    }

    /// <summary>
    /// What a change by a typed tool, a field's focus or a drafted report is named in the words of
    /// <see cref="HeardInFront"/>: "Add an item", "Move to the field Due", "Draft a
    /// report"; a tool this table does not name by its own name.
    /// </summary>
    public static string ToolHeardLabel(string tool) => tool switch
    {
        McpTools.TaskAdd => "Add an item",
        McpTools.DraftReport => "Draft a report",
        _ => tool,
    };

    /// <summary>What a field's focus moved by a tool is named in <see cref="HeardInFront"/>.</summary>
    public static string FieldHeardLabel(string field) => $"Move to the field {ShownTarget(field)}";

    /// <summary>
    /// What a run through axKit Tools is refused with when the axKit window in front did not take the words that say it
    /// (MC-7.5a): it was hung, or it went away; a change the user would not hear is not done.
    /// </summary>
    public const string NotTaken = "Not done: the axKit window in front did not take the words that say it, so the user would not hear it.";

    /// <summary>Why a posted run did not happen (after "not run:"): between the request and the run no axKit window was in front any more, or the one in front did not take the words (MC-7.5a).</summary>
    public const string NoLongerHeard = "no axKit window in front took the words that say it, so the user would not have heard it";

    /// <summary>
    /// The word the window in front puts before a "said" it is handed (MC-7.5a): the receiver adds it, never the
    /// sender, so that a line any program hands a window is heard as axKit Tools' and never as the window's own words.
    /// </summary>
    public const string SaidMark = "axKit Tools: ";

    /// <summary>A handed "said" as the window in front says it: <see cref="SaidMark"/>, then the line with its hidden characters made visible.</summary>
    public static string SaidInFront(string line) => SaidMark + DisplayText.Visible(line);

    // Security rule SR-89: axPass locks its database when Windows locks.
    /// <summary>
    /// Whether a switch of the Windows session (its reason by name, <c>Microsoft.Win32.SessionSwitchReason</c>) closes a
    /// sensitive window's open door, and the cause the log names: the session locked, the console or a remote
    /// connection left, the user signed out; null for the switches back.
    /// </summary>
    public static string? SessionSwitchCloses(string reason) => reason switch
    {
        "SessionLock" => "Windows locked",
        "ConsoleDisconnect" => "the user switched away",
        "RemoteDisconnect" => "the remote session ended",
        "SessionLogoff" => "the user signed out",
        _ => null,
    };

    /// <summary>
    /// Whether a change of the computer's power (its mode by name, <c>Microsoft.Win32.PowerModes</c>) closes a sensitive
    /// window's open door and locks axPass, and the cause the log names: the computer went to sleep; null for any other
    /// change. Beside <see cref="SessionSwitchCloses"/>, the window base and axPass both reading it.
    /// </summary>
    public static string? PowerModeCloses(string mode) => mode switch
    {
        "Suspend" => "the computer went to sleep",
        _ => null,
    };

    /// <summary>
    /// The bound of what a window hands a program that asks what it said (security rule SR-34): in a sensitive window
    /// the moment its door opened (<paramref name="doorOpened"/>, when its pipe started), in a standard one the last
    /// change of the switches (<paramref name="switchChanged"/>, asked only then, since it reads the file's time), so
    /// that nothing said while the door was closed reaches a program let in later.
    /// </summary>
    public static DateTime SaidBound(bool sensitive, DateTime doorOpened, Func<DateTime> switchChanged) =>
        sensitive ? doorOpened : switchChanged();

    /// <summary>The words a window kept that were said after <paramref name="since"/> (<see cref="SaidBound"/>), never at it, in the order they were said (security rule SR-34).</summary>
    public static string[] SaidAfter(IEnumerable<(DateTime At, string Text)> said, DateTime since) =>
        said.Where(entry => entry.At > since).Select(entry => entry.Text).ToArray();

    /// <summary>
    /// A line put into the field the user sends next, as the question says it: nothing goes now;
    /// <paramref name="field"/> is the whole field as the window's own taking of the line will make it, which the
    /// user's next Enter sends. Null when the line would go nowhere (an empty view, a line that is no entry).
    /// </summary>
    public static RunPayload PutInField(string? field) => field is null
        ? RunPayload.Of(NothingIntoField)
        : new RunPayload($"nothing yet; it puts the line into the field, which then holds what your next Enter sends: {SentText(field).Words}", field);

    /// <summary>What a line put into the field says when no line would go there: the view is empty, or the line is not one the window takes.</summary>
    public const string NothingIntoField = "nothing: no line here would go into the field";

    /// <summary>
    /// A template put into the field the user sends next (Actions, Insert template in a conversation window), as the
    /// question says it: nothing goes now; <paramref name="field"/> is the whole field as the template put in at its
    /// selection will make it, null when the window has no field to take it. <paramref name="clipboardLeftEmpty"/>:
    /// the template names the clipboard, whose place stays empty, since a run through axKit Tools reads no clipboard
    /// there, asked or not, so that the field holds what the question showed; said before the field's text, so that the
    /// list's name, which cuts a long payload, keeps it. Where the field stays empty (a template that is the
    /// clipboard's place alone, into an empty field) the order is the other: the empty line's words
    /// (<see cref="EmptyLine"/>) first, which say what the next Enter does and which the name's cut must leave whole,
    /// then the clipboard's, of which the name keeps the beginning and the explanation all.
    /// </summary>
    public static RunPayload PutTemplateInField(string? field, bool clipboardLeftEmpty)
    {
        if (field is null)
        {
            return RunPayload.Of(NoFieldForTemplate);
        }

        var clipboard = clipboardLeftEmpty ? TemplateClipboardLeftEmpty : string.Empty;
        var words = field.Length == 0
            ? $"nothing yet; it puts the template into the field, which then holds what your next Enter sends: {EmptyLine}{clipboard}"
            : $"nothing yet; it puts the template into the field{clipboard}, which then holds what your next Enter sends: {SentText(field).Words}";
        return new RunPayload(words, field);
    }

    /// <summary>What a template put into the field says when the window has no field to take it now.</summary>
    public const string NoFieldForTemplate = "nothing: no field to put a template into now";

    /// <summary>What a template that names the clipboard adds to its payload's words, right after "the field", or after the empty line's words when the field stays empty (<see cref="PutTemplateInField"/>).</summary>
    public const string TemplateClipboardLeftEmpty = " (the clipboard's place left empty: axKit Tools read no clipboard)";

    /// <summary>
    /// An item window's Undo as the question says it (MC-7.3a): nothing is sent; it takes back the newest step, by the
    /// words "Undone:" would say (<paramref name="said"/>), null when there is none. The words are what the user's Yes
    /// compares, so that a Yes after another step came runs nothing.
    /// </summary>
    public static RunPayload TakesBack(string? said) => said is null
        ? RunPayload.Of(NothingToTakeBack)
        : new RunPayload($"nothing; it takes back: {DisplayText.Visible(said)}", said);

    /// <summary>What an item window's Undo says when it has no step to take back.</summary>
    public const string NothingToTakeBack = "nothing: there is no step to take back";

    /// <summary>A key sent to a program, as the question says it: "the key Ctrl+C".</summary>
    public static RunPayload SentKey(string key) => new($"the key {key}", key);

    /// <summary>A call of an MCP server's tool or prompt, as the question says it: its name and every argument, the arguments as the JSON that goes ("the tool search, with the arguments {"query":"x"}").</summary>
    public static RunPayload SentCall(string kind, string name, string arguments) =>
        new($"the {kind} {DisplayText.Visible(name)}, " + (arguments is "" or "{}" ? "with no arguments" : $"with the arguments {DisplayText.Visible(arguments)}"), $"{kind}\n{name}\n{arguments}");

    /// <summary>
    /// axClipboard's Paste as the question says it: the window that takes the paste first,
    /// by its title and program (<paramref name="window"/>, <see cref="WindowNamed"/>), then the clip whole
    /// (<see cref="SentText"/>); the window's handle is in what the Yes compares, so that a paste into another window
    /// than the one named is never run. With no window to take it, or no clip selected, it says so; an empty clip,
    /// which axClipboard never keeps, says <see cref="NothingFromClip"/>, never the empty line's words.
    /// </summary>
    public static RunPayload SentPaste(string? clip, string window, long handle)
    {
        if (clip is null)
        {
            return RunPayload.Of("nothing: no clip is selected");
        }

        if (clip.Length == 0)
        {
            return new RunPayload(NothingFromClip, $"{handle}\n");
        }

        var text = SentText(clip);
        var raw = $"{handle}\n{clip}";
        return handle == 0
            ? new RunPayload($"nothing to a program, since none was in front; it puts the clip on the clipboard: {text.Words}", raw)
            : new RunPayload($"the key Ctrl+V into {window}, after the clip is put on the clipboard; the clip, {text.Words}", raw);
    }

    /// <summary>A window of another program as a question names it: "the window notes.txt - Notepad, of notepad"; its hidden characters made visible; what cannot be read said so.</summary>
    public static string WindowNamed(string? program, string? title)
    {
        var shownTitle = string.IsNullOrWhiteSpace(title) ? null : DisplayText.Visible(title.ReplaceLineEndings(" ").Trim());
        var shownProgram = string.IsNullOrWhiteSpace(program) ? null : DisplayText.Visible(program.Trim());
        return (shownTitle, shownProgram) switch
        {
            (null, null) => "a window whose name and program cannot be read",
            (null, { } only) => $"a window without a title, of {only}",
            ({ } only, null) => $"the window {only}, of a program that cannot be read",
            _ => $"the window {shownTitle}, of {shownProgram}",
        };
    }

    /// <summary>The sentence the question gives a command's payload (MC-7.3a), cut where the name is read, whole where the text is (F7) and the explanation.</summary>
    private static string Sends(string? payload, bool whole) =>
        payload is null ? string.Empty : $" It sends: {(whole ? payload : ShownText(payload))}.";

    // Security rule SR-109: axChatCloud keeps at most three requests of AI assistants to run a command waiting for the user.
    /// <summary>How many offers one window holds for the user at a time; more are refused, so that no client buries the user in questions.</summary>
    public const int MaxWaiting = 3;

    /// <summary>
    /// What every offer's name starts with, and no question of Claude's: with the chime of its own, what tells the two
    /// apart though they are answered alike. The kind's word of a list that offers to run something for the user,
    /// "Automation request", from the one table of the kinds' words (<see cref="QuestionOpening.AutomationKind"/>; the
    /// maintainer, 2026-12-20).
    /// </summary>
    public const string Label = QuestionOpening.AutomationKind;

    /// <summary>
    /// How far a request reaches, said right after the label in every question's name and under "How far it reaches"
    /// in its explanation (the user's decision of 2026-11-13: one place that tells when something breaks out of a
    /// window): a window's own command that acts outside its window asks. A command that stays in its window asks
    /// nothing and is only said as it runs.
    /// </summary>
    public const string ReachWindow = "it acts outside this window";

    /// <summary>What every question's name starts with: the label and the reach, "Automation request: it acts outside this window".</summary>
    public static string Start(string reach) => $"{Label}: {reach}";

    /// <summary>The title of the question an act command asks first (MC-7.3): "Automation request: Claude asks to run Delete", who asks with a small letter after the colon where it is words and not a name ("Automation request: an AI assistant that gave no name asks to run Delete").</summary>
    public static string AskTitle(string client, string label, string? text = null) => $"{Label}: {AiCaution.InLine(Speaker(client))} asks to run {Named(label, text)}";

    /// <summary>
    /// The answers of the question as a list (MC-7.3): the first only explains, so that an Enter pressed by accident
    /// runs nothing; running is never where the list starts.
    /// </summary>
    public static readonly IReadOnlyList<string> Answers =
    [
        // Security rule SR-41: Running is never where a question about an AI's command starts.
        "1. Explain this command",
        "2. Yes, run it",
        "3. No, do not run it",
    ];

    public const int Explain = 0;
    public const int Yes = 1;
    public const int No = 2;

    // Security rule SR-39: The question that lets a program's command run is answered only by choosing an answer with Enter or Space.
    /// <summary>
    /// The two buttons of the question where a window has no place for the list and asks in a notice: the same words,
    /// the same order, and no letter on either (MC-7.3), so that no typed character presses either, a letter with Alt
    /// included (with a letter on Yes, Alt+Y typed in a hurry would answer Yes). Enter or Space on a button answers,
    /// after the notice's hold; Enter elsewhere and Escape are No.
    /// </summary>
    public const string YesButton = "Yes, run it";
    public const string NoButton = "No, do not run it";

    /// <summary>
    /// The two buttons of the question <c>axkit_open</c> asks before it opens an app ("Open axList?", MC-6.5a), No first
    /// and the default: no letter on either, for the reason <see cref="YesButton"/> has none.
    /// </summary>
    public const string OpenButton = "Open";
    public const string NotOpenButton = "No";

    /// <summary>
    /// The list's name, read each time the focus comes to it: the label every offer starts with, who asks, the command
    /// with its menus and what it would act on, and that an AI asks (<see cref="AiCaution"/>). For a command marked
    /// open (<paramref name="opens"/>; such a command asks) the words say that it opens, and in which
    /// app (<paramref name="app"/>, the window's): "Claude asks to open with this window's command Go to folder
    /// with the text C:\work (Navigation), in axFile."
    /// </summary>
    public static string AskName(string client, string label, string menu, string target, string? text = null, bool opens = false, string app = "", string? payload = null, IReadOnlyList<string>? names = null)
    {
        var place = menu.Length > 0 ? $" ({menu})" : string.Empty;
        var on = target.Trim().Length > 0 ? $" on {ShownTarget(target, names)}" : string.Empty;
        var asks = opens ? $"asks to open with this window's command {Named(label, text)}{place}, in {app}{on}" : $"asks to run this window's command {Named(label, text)}{place}{on}";
        return $"{Start(ReachWindow)}. {Speaker(client)} {asks}.{Sends(payload, whole: false)} {AiCaution.Asked(Speaker(client))}";
    }

    /// <summary>What a command marked open may do, in the question and its explanation: it opens what it names, here or in another window.</summary>
    public const string OpensReach = "It opens what the command names: a file or a folder in this window, another window, or an app, as when you run it yourself; what it opens can then be read through axKit Tools while their read is on.";

    /// <summary>
    /// What the window's recent actions keep of the question in place of its name, null where they keep the name as
    /// shown: in a sensitive window (MC-4.6) the name without what the command would act on and without the run's
    /// text, both the window's content or the tool's words about it, and with <see cref="SensitiveSpeaker"/> for the
    /// tool's own name, forty characters of its choosing; a command that is an entry of a list of the user's own things
    /// ("1. Work server") by its number (<see cref="RecentActions.LabelOrEntryNumber"/>; its menus follow in brackets).
    /// </summary>
    public static string? AskRecorded(bool sensitive, string client, string label, string menu, bool opens = false, string app = "") =>
        sensitive ? AskName(SensitiveSpeaker, RecentActions.LabelOrEntryNumber(label, string.Empty), menu, string.Empty, opens: opens, app: app) : null;

    /// <summary>
    /// What a window's recent actions keep of the question for a tool's run, in every window: a sensitive window's
    /// <see cref="AskRecorded"/>; else, when the command declares what it would send (<paramref name="sends"/>: a
    /// field the user typed, a passphrase meant for Send without recording), the question's name without it,
    /// <paramref name="nameWithout"/>, since the recent actions go to AI help and the fuller report and never hold
    /// what the user typed; null, the name as shown, for a question that sends nothing.
    /// </summary>
    public static string? QuestionRecorded(bool sensitive, string client, string label, string menu, bool opens, string app, bool sends, string nameWithout) =>
        AskRecorded(sensitive, client, label, menu, opens, app) ?? (sends ? nameWithout : null);

    /// <summary>The title of the question where a window asks it in a notice, which the recent actions keep: in a sensitive window without the run's text, with <see cref="SensitiveSpeaker"/> for the tool's name (<see cref="AskRecorded"/>) and an entry of a list of the user's things by its menus and number (<paramref name="menus"/>, <see cref="RecentActions.LabelOrEntryNumber"/>); the notice's own text shows the text and the name whole.</summary>
    public static string AskTitleIn(bool sensitive, string client, string label, string menus, string? text) =>
        sensitive ? AskTitle(SensitiveSpeaker, RecentActions.LabelOrEntryNumber(label, menus)) : AskTitle(client, label, text);

    /// <summary>Who asks, in what a sensitive window's recent actions keep of a tool's question: fixed words, <see cref="AiCaution.Assistant"/>, "An AI assistant", never the name a tool gave itself.</summary>
    public const string SensitiveSpeaker = AiCaution.Assistant;

    public const string ExplainTitle = Label + ": about this window command";

    /// <summary>
    /// The explanation the list's first answer opens, a text to read by line and by heading: the caution first (bundle
    /// AX-11.12), the command, what it would act on, what an act may do, and what each answer does. What it would act
    /// on is given whole, never cut (<see cref="TargetWhole"/>): the selected things each on a line, the folder by its
    /// full path.
    /// </summary>
    public static string ExplainText(string client, string label, string menu, string target, string? text = null, bool opens = false, string? payload = null, IReadOnlyList<string>? names = null, string folder = "")
    {
        var who = Speaker(client);
        var shown = TargetWhole(target, names, folder);
        var reach = opens ? OpensReach : $"It acts outside this window{ActsInside}: it may delete, move, send, open or start a program, or end something, exactly as when you run it yourself.";
        // Every line that starts with a text not axKit's own starts no heading (OnItsOwnLine; the target's lines in TargetWhole).
        return $"# Read this first\n\n{OnItsOwnLine($"{AiCaution.RunAsked(who)} {AiCaution.Request} {AiCaution.RunWhy(who)}")}\n\n"
            + $"# How far it reaches\n\n{reach} It is this window's own menu command and does only what that menu item does; it is not a shell command.\n\n"
            + $"# The command\n\n{OnItsOwnLine($"{CommandNames.Plain(label)}{(menu.Length > 0 ? $", in the menu {menu}" : string.Empty)}.")}\n\n"
            + (text is null ? string.Empty : $"# The text it is run with\n\n{OnItsOwnLine(WholeText(text))}\n\nIt is typed into the field the command asks for, and the field's main button pressed, as you would.\n\n")
            + (payload is null ? string.Empty : $"# What it sends\n\n{OnItsOwnLine(payload)}\n\nThis is what the window holds now; Yes runs it only while this is still the same.\n\n")
            + $"# What it would act on\n\n{(shown.Length > 0 ? shown : "Nothing in particular: the window names no selection.")}\n\n"
            + "# What your answers do\n\n"
            + "Yes, run it runs the command once, now, and not at all if what is selected has changed meanwhile.\n\n"
            + "No, do not run it, which is Escape too, runs nothing. This window then asks no more for a minute.";
    }

    /// <summary>
    /// What the question's words add to "it acts outside this window" (MC-3.1): an act may also stay in the window and
    /// take away there what no undo brings back (a transcript cleared, a step undone in a window with no redo), or fill
    /// what the user sends next (a template in the field, axCalc's Answer, axMCP's argument). "Undo" and not its key,
    /// which the key tables name.
    /// </summary>
    public const string ActsInside = ", or inside it takes away what no undo brings back or fills what you send next";

    /// <summary>The longest target the list's name and the notice show (MC-7.3); the rest is cut with three dots and, for a target of several things, how many more there are; the explanation gives it whole, and the whole is what is compared.</summary>
    public const int TargetShownLength = 200;

    /// <summary>The reason a Run is refused when the window's selection is no longer the one the question named (MC-7.3).</summary>
    public const string SelectionChanged = "the selection changed";

    /// <summary>The reason a Run is refused when what the command would send is no longer what the question said (MC-7.3a).</summary>
    public const string PayloadChanged = "what it would send changed";

    /// <summary>
    /// Why the user's Run does not run because the payload changed since the question (MC-7.3a), or null when it is the
    /// same: the raw payloads are compared, never the words, so that a one-line field
    /// that reads like two lines is never taken for them.
    /// </summary>
    public static string? PayloadRefusal(RunPayload? asked, RunPayload? now) =>
        // Security rule SR-8: The question before a program's command runs shows exactly what it would send.
        string.Equals(asked?.Raw, now?.Raw, StringComparison.Ordinal) ? null : PayloadChanged;

    /// <summary>
    /// What a tool's run is told while the program under the window waits on a question of its own (MC-7.3a): to the
    /// gate the program's question is the window asking, as a notice is.
    /// </summary>
    public const string ProgramAsks = "The program in this window waits on the user's answer to a question of its own: commands run once the user has answered it, and axKit Tools never answer it.";

    /// <summary>Names as one target (MC-7.3): "report.pdf", "a.txt and b.txt", "a.txt, b.txt and c.txt"; empty for none.</summary>
    public static string Names(IReadOnlyList<string> names) => names.Count switch
    {
        0 => string.Empty,
        1 => names[0],
        _ => string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1],
    };

    /// <summary>
    /// A target as the list's name and the notice show it: on one line, its hidden characters made visible, at most
    /// <see cref="TargetShownLength"/> characters, then three dots; for words that list two things or more
    /// (<paramref name="names"/>, <see cref="RunTarget.Names"/>, each in the words, as axFile's are) and are cut, how many
    /// of them the cut leaves out: "a.txt, b.txt, c.t... and 38 more, 40 in all". Words that do not list the names (an
    /// item window's "Fix the tap, and 3 selected") get the three dots alone.
    /// </summary>
    public static string ShownTarget(string target, IReadOnlyList<string>? names = null)
    {
        var line = WholeText(target);
        if (line.Length <= TargetShownLength)
        {
            return line;
        }

        var cut = line[..TargetShownLength].TrimEnd();
        var more = names is { Count: > 1 } && NamesWhole(line, names) == names.Count ? names.Count - NamesWhole(cut, names) : 0;
        return more > 0 ? $"{cut}... and {more} more, {names!.Count} in all" : cut + "...";
    }

    /// <summary>How many of <paramref name="names"/>, in their order, stand whole in <paramref name="shown"/>.</summary>
    private static int NamesWhole(string shown, IReadOnlyList<string> names)
    {
        var whole = 0;
        var from = 0;
        foreach (var name in names)
        {
            var visible = WholeText(name);
            var at = visible.Length == 0 ? -1 : shown.IndexOf(visible, from, StringComparison.Ordinal);
            if (at < 0)
            {
                break;
            }

            whole++;
            from = at + visible.Length;
        }

        return whole;
    }

    /// <summary>
    /// A target as the question gives it whole (the explanation, and the notice where the words were cut): the words
    /// whole, on one line, their hidden characters made visible; then the selected things (<paramref name="names"/>),
    /// each whole, one a line, under "The 3 selected, one a line:"; then the folder by its full path
    /// (<paramref name="folder"/>), "In the folder C:\work\files". The words and each selected thing start a line, and
    /// start no heading there; the selected things go through <see cref="OnItsOwnLine"/> as one text, so that none
    /// underlines the one above it.
    /// </summary>
    public static string TargetWhole(string target, IReadOnlyList<string>? names = null, string folder = "")
    {
        var whole = OnItsOwnLine(WholeText(target));
        var selected = names is { Count: > 0 } ? $"\n\nThe {names.Count} selected, one a line:\n\n{OnItsOwnLine(string.Join("\n", names.Select(WholeText)))}" : string.Empty;
        var where = folder.Length > 0 ? $"\n\nIn the folder {WholeText(folder)}" : string.Empty;
        return whole + selected + where;
    }

    /// <summary>
    /// The text of the question an act command asks first (MC-7.3): who asks, the command with its menus, what it would act
    /// on (<paramref name="target"/>, the window's selection as <c>McpTarget</c> describes it; left out when empty), what
    /// an act may do, and that a changed selection stops it. A text too long for the first sentence is given whole in
    /// a paragraph of its own (MC-7.9), and so is a target the first sentence cuts (<see cref="TargetWhole"/>): where
    /// the question is a notice, this text is all the user reads before a Yes.
    /// </summary>
    public static string AskText(string client, string label, string menu, string target, string? text = null, bool opens = false, string app = "", string? payload = null, IReadOnlyList<string>? names = null, string folder = "")
    {
        var place = menu.Length > 0 ? $" ({menu})" : string.Empty;
        var shownTarget = ShownTarget(target, names);
        var on = target.Trim().Length > 0 ? $" on {shownTarget}" : string.Empty;
        var whole = text is not null && WholeText(text).Length > TargetShownLength ? $"The whole text it is run with:\n\n{OnItsOwnLine(WholeText(text))}\n\n" : string.Empty;
        var wholeTarget = shownTarget != WholeText(target) ? $"What it would act on, whole:\n\n{TargetWhole(target, names, folder)}\n\n" : string.Empty;
        var asks = opens
            ? $"{Speaker(client)} asks to open with {Named(label, text)}{place}{on}, in this {app} window. {OpensReach}"
            : $"{Speaker(client)} asks to run {Named(label, text)}{place}{on} in this window. It acts outside the window{ActsInside}: it may delete, move, send, open or start a program, or end something, as when you run it yourself.";
        // The notice is read by heading too, and has none: who asks starts its first line (OnItsOwnLine).
        return $"{OnItsOwnLine($"{asks} {AiCaution.Request}")}\n\n"
            + (payload is null ? string.Empty : $"It sends:\n\n{OnItsOwnLine(payload)}\n\n")
            + whole
            + wholeTarget
            + "Yes, run it runs it once, now, and not at all if what is selected has changed meanwhile. No, do not run it, does not.";
    }

    /// <summary>
    /// Why the user's Run does not run (MC-7.3): <see cref="SelectionChanged"/> when the target's identity now differs
    /// from the one asked about, null when it is the same; the shown words are never compared.
    /// </summary>
    public static string? TargetRefusal(RunTarget asked, RunTarget now) =>
        // Security rule SR-9: A command a program asked to run is refused at the user's yes when the window's selection is no longer the one the question named.
        string.Equals(asked.Identity, now.Identity, StringComparison.Ordinal) ? null : SelectionChanged;

    /// <summary>What a run's answer says when the window closed while the answer listened (MC-7.1).</summary>
    public const string WindowClosed = "The window closed; whether the command ran is not known.";

    /// <summary>
    /// The answer of <c>axkit_window_run</c> (MC-7.1), without the parts that do not apply: the label the window matched
    /// (the log of axKit Tools names the command by it, MC-6.6); <c>ran</c> only for a run the window took up and ran, with
    /// what became of its text (MC-7.9); <c>notRun</c>, <c>unknown</c> or <c>asked</c> otherwise; then what the window
    /// said while the answer listened, the notice and its text, and a Windows dialog. <paramref name="closed"/> is a
    /// sensitive window's refusal when its door closed while the answer listened (MC-4.6): what came of the run is
    /// kept, since it is the tool's own and the log must say it ran (a tool's
    /// run of axClipboard's Hide closes the door every time), and nothing of the window is given, neither what it said nor
    /// its notice nor a dialog; the refusal is the answer's <c>closed</c>, never an <c>error</c>, which would stand for
    /// the whole answer.
    /// </summary>
    public static JsonObject RunAnswer(string label, bool asked, bool? ran, string? notRun, string? textNote, IReadOnlyList<string> said, string? notice, string? noticeText, bool dialog, string? closed)
    {
        var answer = new JsonObject { ["command"] = label };
        AddText(answer, "ran", !asked && ran == true ? label : null);
        AddText(answer, "text", !asked && ran == true ? textNote : null);
        AddText(answer, "notRun", !asked && ran == false ? $"{label} did not run: {notRun}." : null);
        AddText(answer, "unknown", !asked && ran is null ? closed is null ? $"Whether {label} ran is not known yet: axkit_window_said tells." : $"Whether {label} ran is not known." : null);
        AddText(answer, "asked", asked ? $"The window asks the user whether to run {label}; the user answers there, and axkit_window_said tells what came of it." : null);
        if (closed is not null)
        {
            answer["closed"] = closed;
            return answer;
        }

        answer["said"] = Texts(said);
        AddText(answer, "notice", notice);
        AddText(answer, "noticeText", noticeText);
        AddText(answer, "dialog", dialog ? "The window shows the user a Windows dialog." : null);
        return answer;
    }

    /// <summary>
    /// The answer of a run whose window closed while the answer listened (MC-7.1): the label and that whether it ran is
    /// not known, with what the window said meanwhile, but never from a sensitive window (<paramref name="sensitive"/>),
    /// whose door ended with it.
    /// </summary>
    public static JsonObject GoneAnswer(string label, IReadOnlyList<string> said, bool sensitive)
    {
        var answer = new JsonObject { ["command"] = label };
        if (!sensitive)
        {
            answer["said"] = Texts(said);
        }

        answer["closed"] = WindowClosed;
        return answer;
    }

    private static void AddText(JsonObject answer, string name, string? text)
    {
        if (text is not null)
        {
            answer[name] = text;
        }
    }

    private static JsonArray Texts(IReadOnlyList<string> texts) => new([.. texts.Select(text => (JsonNode?)JsonValue.Create(text))]);

    /// <summary>How long after a chime for a run in a window behind the same window plays none for the next (MC-7.5): one chime for a burst of runs.</summary>
    public const int ChimeQuietMs = 5000;

    /// <summary>MC-7.5: whether a run in a window behind chimes and flashes: the first run, or one at least <see cref="ChimeQuietMs"/> after the last chime (-1 for none yet).</summary>
    public static bool Chimes(long lastChimeTick, long now) => lastChimeTick < 0 || now - lastChimeTick >= ChimeQuietMs;
}
