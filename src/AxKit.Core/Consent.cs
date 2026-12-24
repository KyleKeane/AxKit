using System.Globalization;
using System.Text.Json;

namespace AxKit.Core;

/// <summary>
/// One thing the user agreed to (AX-11.5, AX-11.5a): an access layer's first connection to a program (App "axClaude",
/// Target "Claude Code"), the terms of an update (App <see cref="Consent.UpdateApp"/>, Target "axKit 4.0.0"), or a yes
/// to a folder, an action of a list or the files of Claude's working folder (Target "Claude Code in the folder C:\work"), with axKit's
/// version at the time and the date.
/// </summary>
public sealed record ConsentRecord(string App, string Target, string Version, DateTime When)
{
    /// <summary>
    /// What exactly the yes was for, where the target's words cannot hold it: the working folder's files as one
    /// SHA-256, an action's whole text as one, a command line of the user's own as one. The agreement counts only while the thing
    /// still has this mark. Null for every other agreement, and then not written.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Mark { get; init; }
}

/// <summary>
/// A program or service an access layer connects to (AX-11.4): its name, which is the consent's target, what it does,
/// whose terms apply and where they are.
/// </summary>
public sealed record ConsentTarget(string Program, string Work, string Terms, string TermsUrl)
{
    /// <summary>
    /// What the notice's sentences and its check box call the program: <see cref="Program"/> itself, unless the target
    /// is longer than a name (an MCP server's, which holds the whole of what would run).
    /// </summary>
    public string Name { get; init; } = Program;

    /// <summary>
    /// What the window's recent actions keep in place of <see cref="Program"/> in the reminder's title, when the target
    /// holds a command line of the user's own, which can hold a password given as an option: the recent actions go
    /// into a report's fuller form and into AI help. Null keeps the title.
    /// </summary>
    public string? Recorded { get; init; }

    /// <summary>
    /// What tells the exact thing agreed to from any other, where <see cref="Program"/>, compared without regard to
    /// capitals, cannot (AX-11.5): for a command line of the user's own, the SHA-256 of the line as it is started. It
    /// goes with the agreement as its <see cref="ConsentRecord.Mark"/>, which <see cref="Consent.Given(string, string, string, string?)"/>
    /// compares exactly. Null for every other target.
    /// </summary>
    public string? Mark { get; init; }

    /// <summary>The reminder's first sentence where the access layer's own does not fit (Add axKit to Claude Code, AX-11.15); null keeps the access layer's.</summary>
    public string? Opening { get; init; }

    /// <summary>The check box's sentence where the access layer's own does not fit (Add axKit to Claude Code, AX-11.15); null keeps the access layer's.</summary>
    public string? Box { get; init; }

    /// <summary>The reminder's first sentence as <paramref name="who"/> asks it (AX-11.4): <see cref="Opening"/>, else <see cref="AccessLayerOpening"/>.</summary>
    public string OpeningFor(string who) => Opening ?? AccessLayerOpening(who, Name);

    /// <summary>The check box's sentence as <paramref name="who"/> asks it (AX-11.4): <see cref="Box"/>, else <see cref="AccessLayerBox"/>.</summary>
    public string BoxFor(string who) => Box ?? AccessLayerBox(who, Name);

    /// <summary>An access layer's first sentence of the reminder (AX-11.4), for every target without words of its own.</summary>
    public static string AccessLayerOpening(string who, string name) =>
        $"A reminder: {who} is only an access layer. It shows what {name} does and passes your commands to it; {name} is not part of axKit.";

    /// <summary>An access layer's check box sentence (AX-11.4), for every target without words of its own.</summary>
    public static string AccessLayerBox(string who, string name) =>
        $"I understand that {who} is only an access layer, and that following the terms of {name} is up to me";

    /// <summary>What the recent actions keep of a reminder titled <paramref name="title"/>: the title with <see cref="Recorded"/> in the target's place; null, the title itself, for a target without such words.</summary>
    public string? RecordedTitle(string title) =>
        Recorded is { } words ? title.Replace(Program, words, StringComparison.Ordinal) : null;

    public static readonly ConsentTarget ClaudeCode = new(
        "Claude Code",
        "Claude Code, Anthropic's program, and Anthropic's service behind it do the work under your own Anthropic account: everything you type goes to them, and Claude Code can create, change and delete files, run commands and use your account's usage or money.",
        "Anthropic's terms and privacy policy",
        "https://www.anthropic.com/legal");

    /// <summary>
    /// AI help (docs/axKit/ai-help.md AH-1.2): Claude Code in its print mode with read-only tools, recorded under the
    /// app "AI help", one agreement for every window (axHelp's conversation is axChatCloud's, under axChatCloud's own agreement).
    /// </summary>
    public static readonly ConsentTarget AiHelp = new(
        "Claude Code",
        "Claude Code, Anthropic's program, answers under your own Anthropic account: your question, what the window gathered about itself (its name, its keyboard shortcuts and guide, the names of its controls and your last actions there, never the text of a document), a picture of the screen when you ask for one, and the files Claude reads in the folders you allowed go to Anthropic's service and use your account's usage or money. Here Claude Code runs with read-only tools: it changes no file and runs no command.",
        "Anthropic's terms and privacy policy",
        "https://www.anthropic.com/legal");

    /// <summary>
    /// Add axKit to Claude Code (docs/axKit/mcp.md MC-6.8; AX-11.15): the bundle's one agreement for it, with words of
    /// its own that say what it writes. The program is "Claude Code", as the agreements kept before for it were, so they count still.
    /// </summary>
    public static readonly ConsentTarget AddToClaudeCode = new(
        "Claude Code",
        "Add axKit to Claude Code runs Claude Code's own command, claude mcp add, which writes axKit Tools into Claude Code's list of servers for your account, in every folder. A new Claude session can then read axKit's windows while their door to axKit Tools is open. Nothing else of Claude Code's settings changes.",
        "Anthropic's terms and privacy policy",
        "https://www.anthropic.com/legal")
    {
        Opening = "A reminder: Claude Code is another maker's program, not part of axKit. This lets axKit run one command of Claude Code's own.",
        Box = "I agree that axKit adds axKit Tools to Claude Code's list of servers for my account, and that following the terms of Claude Code is up to me",
    };

    public static readonly ConsentTarget Git = new(
        "Git",
        "Git, a program you install, does the work on your repository: its commands change, remove and publish work.",
        "Git's licence",
        "https://git-scm.com/about/free-and-open-source");

    public static readonly ConsentTarget KeePassXC = new(
        "KeePassXC",
        "KeePassXC's command-line tool, a program you install, reads, encrypts and writes your password database; your master password goes to it.",
        "KeePassXC's licence",
        "https://keepassxc.org/");

    /// <summary>llama.cpp, installed from axChatLocal's page of llama.cpp (AX-2.9; docs/axChatLocal/SPEC.md CH-10.1): its server runs the models of the user's folder on this computer.</summary>
    public static readonly ConsentTarget LlamaCpp = new(
        "llama.cpp",
        "llama.cpp's server, a program you install, runs the models of your model folder on this computer; what you type on a llama.cpp connection goes to it.",
        "llama.cpp's licence (MIT)",
        "https://github.com/ggml-org/llama.cpp/blob/master/LICENSE");

    /// <summary>
    /// The reports (docs/axKit/reports.md RP-6.6): GitHub, where a report is stored encrypted in a private repository
    /// whose issues the reporter token can read and change too; recorded under the app name "axKit", since every window
    /// sends the same way. The target's name goes with its words and with <see cref="GitHubReportsBox"/>'s: an agreement
    /// to the targets of earlier words (<see cref="GitHubReportsBefore"/>) does not count, so that a user who agreed to
    /// them is asked again.
    /// </summary>
    public static readonly ConsentTarget GitHubReports = new(
        "GitHub, reports encrypted for the maintainer",
        "Your report is encrypted on your computer before it is sent. It is stored as an issue in a private repository on GitHub. The token inside every copy of axKit that posts reports can also read and change that repository's issues, so the encryption is what keeps your report private: only the maintainer's key can read it. "
        + "The maintainer may use tools of his choice to process reports, such as AI assistants, which then receive what a report holds. "
        + "GitHub, a Microsoft company, stores the encrypted text and sees when and from which network address it was sent. "
        + "It is posted with axKit's reporter token, never with an account of yours, and carries, not encrypted, a random id of this install, axKit's version, the report's kind and the time it was sent. Nothing in it is meant to name you or your files unless you write it or check the box for more detail. "
        + "The maintainer may quote or summarise a report in axKit's public repository when fixing it, without anything that identifies you.",
        "GitHub's terms and privacy statement",
        "https://docs.github.com/site-policy");

    /// <summary>The check box of the reports' consent notice (RP-6.6), agreed to with <see cref="GitHubReports"/>'s words under its target.</summary>
    public const string GitHubReportsBox = "I understand that my report is sent encrypted to a private repository on GitHub, that only the maintainer's key can open it, that the maintainer may use tools of his choice to process it, such as AI assistants, and that GitHub's terms apply to what GitHub stores";

    /// <summary>
    /// The reports' earlier targets: "GitHub" of 5.1.0 to 5.8.0, whose words said "public issue", and "GitHub,
    /// encrypted reports", whose words said the repository was one "that only axKit's maintainer can open". An
    /// agreement to either does not count for <see cref="GitHubReports"/> and is taken out when the new one is recorded.
    /// </summary>
    public static readonly IReadOnlyList<string> GitHubReportsBefore = ["GitHub", "GitHub, encrypted reports"];

    /// <summary>
    /// The target of a program Install it now installs (<see cref="ProgramInstall"/>'s name), so that agreeing there
    /// counts for the first connection. A shell installed for axTerminal passes its own target (Git for Windows is
    /// "Git Bash" there, not "Git"); an unknown name is a mistake, never Windows' terms by default.
    /// </summary>
    public static ConsentTarget For(string program) => program switch
    {
        "Claude Code" => ClaudeCode,
        "Git" => Git,
        "KeePassXC" => KeePassXC,
        "llama.cpp" => LlamaCpp,
        "PowerShell 7" => Shell("PowerShell 7"),
        _ => throw new ArgumentException($"No consent target for the program {program}", nameof(program)),
    };

    /// <summary>A shell of axTerminal by its name as ShellLauncher says it: each is its own consent (AX-11.5). A custom shell has no address for its terms.</summary>
    public static ConsentTarget Shell(string name) => new(
        name,
        $"{name} runs every command you type, with your rights, on your computer and on any network the commands reach.",
        name switch
        {
            "PowerShell 7" => "PowerShell's licence",
            "Git Bash" => "Git for Windows' licence",
            "Custom shell" => "the terms of the program you set",
            _ => "Microsoft's licence terms for Windows",
        },
        name switch
        {
            "PowerShell 7" => "https://github.com/PowerShell/PowerShell/blob/master/LICENSE.txt",
            "Git Bash" => "https://gitforwindows.org/",
            "Custom shell" => "",
            _ => "https://www.microsoft.com/useterms",
        });

    // Security rule SR-53: Every yes the user gives inside an app is an agreement in axKit's consent file.
    /// <summary>
    /// A shell started from a command line of the user's own (axTerminal's Custom shell and the user's shells, AT-1.6a):
    /// the consent's target is the name with the command line, so that agreeing to one command line
    /// is not agreeing to another, and a command line put under an agreed name is asked about. The target's words are
    /// compared without regard to capitals, so the agreement carries the line's own mark, the SHA-256 of the line
    /// as it is started (<see cref="Mark"/>): a line that differs in a capital or a space inside it asks, and one kept
    /// before the mark asks once. No address for its terms.
    /// </summary>
    public static ConsentTarget CommandLineShell(string name, string commandLine) => new(
        $"{name}, command line {commandLine}",
        $"{name} is a shell of your own, started with the command line {commandLine}. It runs every command you type, with your rights, on your computer and on any network the commands reach.",
        "the terms of the program you set",
        string.Empty)
    {
        Recorded = "a shell of your own",
        Mark = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(commandLine))),
    };
}

/// <summary>
/// The shape of the file: one list, oldest first. Each agreement is read alone (<see cref="EachAgreementAlone"/>), so
/// that one that does not read costs itself alone (otherwise one date made a word would lose every agreement, and the
/// next yes would write the file with its one record).
/// </summary>
internal sealed class ConsentList
{
    [System.Text.Json.Serialization.JsonConverter(typeof(EachAgreementAlone))]
    public List<ConsentRecord?> Items { get; set; } = [];

    /// <summary>The members of the file this version does not know, kept and written back (AX-5.8).</summary>
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, System.Text.Json.JsonElement>? OtherMembers { get; set; }
}

/// <summary>
/// The list of agreements read one at a time, with the file's own reading options: an agreement that does not read,
/// or names no app or target, is null in its place, which <see cref="Consent"/> leaves out and counts. Written as a
/// plain list, the nulls left out. A value that is no list does not read.
/// </summary>
internal sealed class EachAgreementAlone : System.Text.Json.Serialization.JsonConverter<List<ConsentRecord?>>
{
    public override List<ConsentRecord?> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var list = JsonDocument.ParseValue(ref reader);
        if (list.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("The agreements are not a list.");
        }

        var items = new List<ConsentRecord?>();
        foreach (var item in list.RootElement.EnumerateArray())
        {
            try
            {
                items.Add(item.Deserialize<ConsentRecord>(options) is { App: not null, Target: not null } record ? record : null);
            }
            catch (JsonException)
            {
                items.Add(null);
            }
        }

        return items;
    }

    public override void Write(Utf8JsonWriter writer, List<ConsentRecord?> value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        foreach (var item in value)
        {
            if (item is not null)
            {
                JsonSerializer.Serialize(writer, item, options);
            }
        }

        writer.WriteEndArray();
    }
}

// Security rule SR-53: Every yes the user gives inside an app is an agreement in axKit's consent file.
/// <summary>
/// What the user has agreed to (docs/axKit/SPEC.md AX-11.4 to AX-11.8), in one file for the bundle
/// (<see cref="AppPaths.ConsentFile"/>). An access layer asks <see cref="Given(string, string, string, string?)"/> before
/// it connects to a program and calls <see cref="Record"/> when the user checks the box and connects; every other yes
/// an app keeps is here too (AX-11.5a: axChatCloud's folders, axTask's actions of a
/// list, the files of Claude's working folder), asked at the moment it decides. About, Licence lists <see cref="Read"/>,
/// and <see cref="Withdraw"/> takes one back, so that the app asks again. A missing or damaged file means nothing was
/// agreed, so the user is asked again rather than taken to have agreed. Tested in <c>tests/AxKit.Tests</c>.
/// </summary>
public static class Consent
{
    /// <summary>The App of an update's acceptance (AX-11.7).</summary>
    public const string UpdateApp = "Update";

    /// <summary>
    /// The App axChatCloud's agreements are kept under (AX-11.5, AX-11.5a): its first connection to Claude Code, the
    /// folders it trusts (<see cref="FolderTrust"/>) and axHelp's look at that connection. The name the app was released
    /// under, "axClaude", byte for byte and for ever, so that no yes given before is asked again; the name the window
    /// says is Dispatch's and changes apart from it (<see cref="App.ConsentName"/>).
    /// </summary>
    public const string ChatCloudApp = "axClaude";

    /// <summary>
    /// The App of an agreement asked once for the whole bundle, the same in every window (AX-11.15): Add axKit to Claude
    /// Code's agreement for Claude Code (docs/axKit/mcp.md MC-6.8), and the reports' (RP-6.6), each under its own target.
    /// </summary>
    public const string BundleApp = "axKit";

    /// <summary>
    /// Whether Add axKit to Claude Code may run Claude Code's program in a window of <paramref name="windowApp"/> (its
    /// <see cref="App.ConsentApp"/>) without asking (AX-11.15): the bundle's agreement for Claude Code, asked once for
    /// every window, or one an earlier version kept under this window's own app, which counts in this window alone, as
    /// it said. Neither is ever taken for an access layer's own connection, which asks under its app (AX-11.5).
    /// </summary>
    public static bool AddToClaudeCodeAgreed(string file, string windowApp)
    {
        var agreed = Read(file);
        return Given(agreed, BundleApp, ConsentTarget.AddToClaudeCode.Program) || Given(agreed, windowApp, ConsentTarget.AddToClaudeCode.Program);
    }

    /// <summary>
    /// The agreements the file holds. The file is plain data (AX-5.6): what it says counts, whoever wrote it, a hand
    /// edit and a restored backup included.
    /// </summary>
    public static IReadOnlyList<ConsentRecord> Read(string file)
    {
        // Security rule SR-118: A consent file that is missing or does not read means nothing was agreed.
        var list = SettingsFile.Load<ConsentList>(file, out var error);
        var agreed = Records(list.Items, out var notRead);
        if (error is null && notRead > 0)
        {
            error = $"{file}: {notRead} of its agreements could not be read";
        }

        if (error is not null && error != _saidError)
        {
            // An agreement that does not read is asked again, and the file's other agreements count; a file that does
            // not read at all costs every one.
            // The log says why, once for an error, since the file is read at every connection.
            _saidError = error;
            Log.Error("The agreements' file could not be read whole, so what did not read is asked again: " + error);
        }

        return agreed;
    }

    /// <summary>The last error of <see cref="Read"/> that went to the log.</summary>
    private static string? _saidError;

    /// <summary>The file's agreements that read (<see cref="EachAgreementAlone"/>); those that did not are left out and counted in <paramref name="notRead"/>.</summary>
    private static List<ConsentRecord> Records(List<ConsentRecord?>? items, out int notRead)
    {
        var records = (items ?? []).OfType<ConsentRecord>().ToList();
        notRead = (items?.Count ?? 0) - records.Count;
        return records;
    }

    /// <summary>
    /// Whether the file holds the agreement: the same app and target, and the same <paramref name="mark"/> (none for an
    /// agreement without one). Read fresh at every call: a yes given or taken back in another window counts at once.
    /// </summary>
    public static bool Given(string file, string app, string target, string? mark = null) => Given(Read(file), app, target, mark);

    /// <summary><see cref="Given(string, string, string, string?)"/> over agreements read once, for a caller that asks about several things at one moment.</summary>
    public static bool Given(IReadOnlyList<ConsentRecord> agreed, string app, string target, string? mark = null) =>
        agreed.Any(item => Same(item, app, target) && string.Equals(item.Mark, mark, StringComparison.Ordinal));

    /// <summary>
    /// The most agreements with a mark the file keeps: beyond them the oldest with a mark goes, and what it was for is
    /// asked about once more (a shell of the user's own command line among them). An agreement without a mark (a
    /// built-in program's first connection, an update's terms, the reports, a folder for Claude Code) is never counted
    /// nor pushed out.
    /// </summary>
    public const int MaxItems = 1000;

    /// <summary>
    /// What a window says when a yes the user gave could not be written (the console windows write it as a
    /// line of the conversation): it counts for what it was given for, this once.
    /// </summary>
    public const string NotKept = "Your yes could not be remembered: the consent file could not be written. It counts this once, and you are asked again next time.";

    /// <summary>Keeps the agreement, replacing an earlier one for the same app and target whatever its mark; whether it was written. A file that cannot be written is logged: the user is then asked again next time (the window keeps the agreement for the session).</summary>
    public static bool Record(string file, string app, string target, string version, DateTime when, string? mark = null)
    {
        if (!Write(file, items => items.Where(item => !Same(item, app, target)).Append(new ConsentRecord(app, target, version, when) { Mark = mark })))
        {
            return false;
        }

        // The app alone: a target can name a folder, a repository or a file of the user's (AX-11.5a), which the log never holds.
        Log.Info($"Consent recorded: {app}, axKit {version}");
        return true;
    }

    /// <summary>Takes the agreement back, whatever its mark, so that the app asks again; whether the file was written (false also when it could not be read).</summary>
    public static bool Withdraw(string file, string app, string target)
    {
        if (!Write(file, items => items.Where(item => !Same(item, app, target))))
        {
            return false;
        }

        Log.Info($"Consent withdrawn: {app}");
        return true;
    }

    /// <summary>
    /// "axChatCloud, Claude Code, 29 October 2026, axKit 4.0.0"; "Update to axKit 4.0.0, 29 October 2026". An agreement
    /// kept under an app's <see cref="App.ConsentName"/> is said under the app's present name (axChatCloud's, kept
    /// under <see cref="ChatCloudApp"/>): the key stays as stored, the words follow the name (AX-11.5).
    /// <paramref name="targetWords"/>, when not null, are said in place of the stored target: a window that knows what
    /// a record's mark stands for gives its names while About is open, and nothing of them is kept.
    /// </summary>
    public static string Line(ConsentRecord item, string? targetWords = null)
    {
        var date = item.When.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
        var app = Dispatch.Apps.FirstOrDefault(each => each.ConsentName == item.App)?.Name ?? item.App;
        var target = targetWords ?? item.Target;
        return item.App == UpdateApp ? $"Update to {target}, {date}" : $"{app}, {target}, {date}, axKit {item.Version}";
    }

    /// <summary>
    /// One change of the file (<see cref="SettingsFile.Change{T}"/>): the agreements as it holds them now made into
    /// what <paramref name="change"/> gives, and what a newer version keeps beside them stays (AX-5.8). False when
    /// nothing was written (held, unreadable, read-only): nothing is logged as recorded or withdrawn then. An agreement
    /// that does not read is left out, and every other is kept; of those with a mark, the newest
    /// <see cref="MaxItems"/>.
    /// </summary>
    private static bool Write(string file, Func<IEnumerable<ConsentRecord>, IEnumerable<ConsentRecord>> change) =>
        SettingsFile.Change<ConsentList>(file, list => list.Items = [.. Bounded([.. change(Records(list.Items, out _))])]); // Data written, consent: the agreements the user gave.

    /// <summary>The agreements in their order, the oldest with a mark left out beyond <see cref="MaxItems"/> of them; every one without a mark kept.</summary>
    private static IEnumerable<ConsentRecord> Bounded(IReadOnlyList<ConsentRecord> items)
    {
        var over = items.Count(item => item.Mark is not null) - MaxItems;
        foreach (var item in items)
        {
            if (item.Mark is not null && over > 0)
            {
                over--;
                continue;
            }

            yield return item;
        }
    }

    private static bool Same(ConsentRecord item, string app, string target) =>
        string.Equals(item.App, app, StringComparison.OrdinalIgnoreCase) && string.Equals(item.Target, target, StringComparison.OrdinalIgnoreCase);
}
