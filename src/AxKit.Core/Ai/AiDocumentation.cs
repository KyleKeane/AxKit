using System.Text;

namespace AxKit.Core.Ai;

/// <summary>
/// axKit's own guides in Claude's working folder (docs/axKit/ai-help.md AH-7; the user's ask of 2026-11-15: "a better
/// developed RAG system by copying the relevant documentation for axKit into the axHelp folder"): the folder
/// <c>documentation</c> with the bundle's guide, one guide per app under the app's name and an index, and the rule
/// file <c>.claude\rules\axkit-documentation.md</c>, which Claude Code reads at every start beside the user's
/// CLAUDE.md and which tells Claude to read the guides before it answers a question about axKit; and the rule file of
/// axKit Tools beside it (AH-8, <see cref="AxKitToolsRule"/>), kept current the same way; and the workflow pages
/// beside the guides (docs/axKit/user-workflows.md WF-8), from which the rule tells Claude to give a goal's steps as
/// they are written (<see cref="WorkflowPages"/>). Claude Code's own Read, Grep and Glob do the finding: no index
/// service, no embeddings, no network (AH-7.5). The files are axKit's,
/// not the user's: written where missing or changed (AH-7.7: a file that no longer holds axKit's text is put right at
/// the next use, by comparison alone), and all written again when the version in the folder's marker is not this
/// axKit's, so that they follow each release; a file of the user's own in the folder is never touched. The texts are
/// embedded by AxKit.Core.csproj once more (an app's project keeps its own copy for Help, User guide; this project
/// may not reference an app).
/// </summary>
public static class AiDocumentation
{
    /// <summary>The folder inside the working folder.</summary>
    public const string FolderName = "documentation";

    /// <summary>The list of the guides, one line each, which Claude reads first.</summary>
    public const string IndexName = "index.md";

    /// <summary>The bundle's guide, docs/axKit/README.md.</summary>
    public const string BundleName = "axKit.md";

    /// <summary>The marker: the version of the axKit that wrote the files, alone on one line.</summary>
    public const string VersionName = "axkit-version.txt";

    /// <summary>The rule file, from the working folder: Claude Code loads every .md file of .claude\rules at its start, as it loads CLAUDE.md.</summary>
    public static readonly string RulePath = Path.Combine(".claude", "rules", "axkit-documentation.md");

    /// <summary>The index of the workflow pages (docs/axKit/workflows.md, WF-8.1): what a user can do in each app, as workflows and their goals.</summary>
    public const string WorkflowsName = "workflows.md";

    /// <summary>The commands page (docs/axKit/window-commands.md, WF-8.1), under the name it has in the repository; never commands.md, which there is the developer's commands.</summary>
    public const string WindowCommandsName = "window-commands.md";

    /// <summary>The keys by group (docs/axKit/key-groups.md): what kind of thing each pattern of keys does, the page a user learns the keys from.</summary>
    public const string KeyGroupsName = "key-groups.md";

    /// <summary>The keys by key (docs/axKit/key-map.md): every key and what it does in each app.</summary>
    public const string KeyMapName = "key-map.md";

    /// <summary>
    /// The further pages (AH-7.1, 2026-11-17, the user's ask that the built app carry every document that says what
    /// axKit does and how to reach a goal): each with the name AxKit.Core.csproj embeds it under, its file in the
    /// folder (the name it has in the repository, in small letters), where it is in the repository, and its line of
    /// the index. Three are written from axKit's source by a script and name its files and tests, which the rule
    /// tells Claude to leave out of an answer. <c>AiDocumentationTests</c> holds each to its file, and fails on a
    /// document of the repository that is neither carried nor named there as a developer's.
    /// </summary>
    public static readonly IReadOnlyList<(string Resource, string Name, string Source, string Says)> FurtherPages =
    [
        ("Families.md", "families.md", "docs/axKit/families.md",
            "what starts something in axKit, what the menus' functions are, every kind of event with its sound and its words, and every sound with what it means."),
        // Its resource is SoundsPage.md: "Sounds." in the code reads as a sound played outside the door (EventDoorTests).
        ("SoundsPage.md", "sounds.md", "docs/axKit/sounds.md",
            "every sound of axKit in a user's words: what is heard, when, and the switch that turns it off."),
        ("Cases.md", "cases.md", "docs/axKit/cases.md",
            "what axKit does and says in each unexpected situation: a settings file that does not read, a setting changed outside axKit, a key another program holds, a file or a program that is gone."),
        ("OutsideCalls.md", "outside-calls.md", "docs/axKit/outside-calls.md",
            "everything axKit reaches outside its own process: each network request, each program it starts and each pipe, by what is reached."),
        ("Privacy.md", "privacy.md", "PRIVACY.md",
            "the privacy statement: what stays on the computer, what axKit contacts, when, and what it sends."),
        ("Changelog.md", "changelog.md", "CHANGELOG.md",
            "what changed in each version, the newest first; a long file, to be searched."),
    ];

    /// <summary>
    /// The rule file's last paragraph (AH-7.3a; unasked, Claude remarks on the hour and on rest): what Claude does
    /// not remark on unless asked. It is in axKit's rule file, which axKit
    /// keeps at this text (AH-7.7), not in the user's CLAUDE.md, which is the user's to change.
    /// </summary>
    public const string Manner = """
        Never remark on the user's rest, health or the time of day unless the user asks: do not say that it is late
        or early, and do not suggest a break, sleep or stopping for the day. The computer's clock may not be the
        user's time.
        """;

    /// <summary>
    /// What the rule file says (AH-7.3), and how to answer from the workflow pages (WF-8.3): their sentences follow
    /// the guides' word for word. By the decision of 2026-11-16 (WF-D-24, AH-7.3b) Claude may offer, once, to
    /// carry out the steps it gave, with <see cref="AiCaution.OfferToDo"/>, running nothing before the user's yes; what a
    /// run may do stays in the rule file of axKit Tools. It ends with <see cref="Manner"/>.
    /// </summary>
    public const string Rule = $"""
        # axKit's guides

        This file is axKit's: axKit writes it again with each new version, so a change to it is lost. Your own
        instructions for Claude belong in CLAUDE.md, in the folder above.

        The folder documentation in this working folder holds axKit's own guides. index.md there lists them: axKit.md
        is the guide of axKit as a whole, and each app has one file under its name (axFile.md, axChatCloud.md).

        For a question about axKit or one of its apps (what an app does, a key, a menu, a setting, how to do
        something in a window), read documentation/index.md and the guide that fits with your Read tool before you
        answer, and answer from the guide. When you do not know which guide holds the answer, search the folder with
        your Grep tool. When the guides do not cover the question, say so, and say what you answer from instead.

        workflows.md lists what a user can do in each app: its workflows, and under each its goals. The steps of an
        app's goals, with the keys as they are in this version, are in workflows-<app>.md (workflows-axFile.md).
        window-commands.md lists every command of every window with its menu and its key, one a line.

        When the user asks what axKit or one of its apps can do, answer from workflows.md: name the workflows and
        goals that fit.

        When the user asks how to do something, find its goal in the app's workflows file (search for the goal's
        title with your Grep tool, the files are long) and give its steps as they are written there, keys included.

        The steps come from axKit's own checks: a file name or a word they type is an example. Say so in a few words
        and put the user's own in its place; change nothing else, not a key, not a menu, not the order.

        Never invent a key or a menu: a key you name comes from a workflows file, window-commands.md or a guide.
        Where a guide and window-commands.md name different keys for one command, window-commands.md is right: it is
        written from the windows themselves.

        When no goal covers the question, look in the app's guide and in window-commands.md, and say when you are not
        sure.

        After you have given the steps, you may offer once, in one sentence, to carry them out in the open window
        with axKit Tools, when the tools are there and a window of that app is open. Say this with the offer,
        word for word: "{AiCaution.OfferToDo}" Run nothing until the user says yes. Then run each step's command
        with axkit_window_run, the command a step names, never a key the user must press; a step that is a key
        alone (Tab, Enter on a row, typing) stays the user's: say it. When the user has not allowed commands to
        run, say where to allow it instead of offering.

        For what a sound means, or what axKit says when something happens, read families.md. For how a sound is
        heard, when, and the switch that turns it off, in a user's words, read sounds.md. For what axKit does
        when something goes wrong (a settings file that does not read, a program that is missing), read cases.md.
        For what axKit contacts or runs outside itself, read privacy.md, and outside-calls.md for the exact list.
        For what changed in a version, search changelog.md with your Grep tool: it is long, the newest version first.

        families.md, cases.md and outside-calls.md are written from axKit's source and name its files and tests:
        leave those names out of an answer unless the user asks for them.

        {Manner}
        """;

    /// <summary>The file of an app's guide in the folder: the app's name as shown, so that Claude finds it by the name the user says ("axFile.md").</summary>
    public static string GuideName(App app) => app.Name + ".md";

    /// <summary>An app's user guide as AxKit.Core.csproj embeds it (<c>Guide.axFile.md</c>); null for an app whose guide is not embedded, which <c>AiDocumentationTests</c> fails on.</summary>
    public static string? Guide(App app) => Embedded("Guide." + app.Name + ".md");

    /// <summary>The page of axKit Tools' goals (<c>docs/axKit/workflows/axkit-tools.md</c>), AxAutomate.Core's <c>Reference.PageName</c> of its group.</summary>
    public const string ToolsPage = "axkit-tools";

    /// <summary>
    /// The file of a group's workflow page in the folder (WF-8.1): <c>workflows-axFile.md</c> for the page
    /// <c>docs/axKit/workflows/axFile.md</c>. The page of axKit Tools is <c>workflows-ai-tools.md</c> there: a name on
    /// disk, which the working folders written by an earlier axKit already hold, so that no second copy is left beside it.
    /// </summary>
    public static string WorkflowPageName(string page) => "workflows-" + (page == ToolsPage ? "ai-tools" : page) + ".md";

    /// <summary>
    /// The workflow pages of the groups as AxKit.Core.csproj embeds them (<c>Workflows.axFile.md</c>), in the order
    /// of <see cref="Dispatch.Apps"/> and then the page of axKit Tools and the NVDA-only page (the page names of
    /// AxAutomate.Core's <c>Reference.PageName</c>): each page's name, the words the index names its goals by, and its
    /// text. Found by trying each name, never by listing the resources; a group without a page is left out.
    /// </summary>
    public static IReadOnlyList<(string Page, string Goals, string Text)> WorkflowPages()
    {
        var pages = new List<(string Page, string Goals, string Text)>();
        var names = Dispatch.Apps.Select(app => (Page: app.Name, Goals: app.Name + "'s goals"))
            .Append((ToolsPage, "the goals of axKit Tools"))
            .Append(("nvda-only", "the NVDA-only goals"));
        foreach (var (page, goals) in names)
        {
            if (Embedded("Workflows." + page + ".md") is { } text)
            {
                pages.Add((page, goals, text));
            }
        }

        return pages;
    }

    /// <summary>
    /// Every file axKit keeps in the working folder for the guides, each with its path from the working folder and
    /// its text: the bundle's guide, a guide per app of <see cref="Dispatch.Apps"/>, the workflow pages (WF-8.1: the
    /// index of the workflows, each group's page and the commands page), the two key pages, the further pages
    /// (<see cref="FurtherPages"/>), the index, which names <paramref name="version"/>, and the two rule files.
    /// </summary>
    public static IReadOnlyList<(string Path, string Text)> Files(string version)
    {
        var files = new List<(string Path, string Text)>();
        var index = new StringBuilder();
        index.Append("# axKit's guides\n\n");
        index.Append("axKit's own guides, written here by axKit ").Append(version).Append(" for Claude to read. axKit writes these files again with each new version, so a change to one of them is lost; a file of your own in this folder is left alone.\n\n");
        if (Embedded("AxKitGuide.md") is { } bundle)
        {
            files.Add((Path.Combine(FolderName, BundleName), bundle));
            index.Append("- ").Append(BundleName).Append(": axKit as a whole: what the apps are, installing and updating, the menus, keys and notices every window shares, the settings, AI help and axKit Tools.\n");
        }

        foreach (var app in Dispatch.Apps)
        {
            if (Guide(app) is { } guide)
            {
                files.Add((Path.Combine(FolderName, GuideName(app)), guide));
                index.Append("- ").Append(GuideName(app)).Append(": ").Append(app.Description).Append(".\n");
            }
        }

        if (Embedded("Workflows.md") is { } workflows)
        {
            files.Add((Path.Combine(FolderName, WorkflowsName), workflows));
            index.Append("- ").Append(WorkflowsName).Append(": what a user can do in each app, as workflows and their goals.\n");
        }

        foreach (var (page, goals, text) in WorkflowPages())
        {
            files.Add((Path.Combine(FolderName, WorkflowPageName(page)), text));
            index.Append("- ").Append(WorkflowPageName(page)).Append(": the steps of ").Append(goals).Append(" with their keys.\n");
        }

        if (Embedded("WindowCommands.md") is { } commands)
        {
            files.Add((Path.Combine(FolderName, WindowCommandsName), commands));
            index.Append("- ").Append(WindowCommandsName).Append(": every command of every window with its menu and its key, one a line.\n");
        }

        // The key pages, as tools/key-map.ps1 wrote them: the keys by group, then every key by key.
        if (Embedded("KeyGroups.md") is { } groups)
        {
            files.Add((Path.Combine(FolderName, KeyGroupsName), groups));
            index.Append("- ").Append(KeyGroupsName).Append(": how axKit's keys are grouped, to explain the patterns and to guess a key.\n");
        }

        if (Embedded("KeyMap.md") is { } map)
        {
            files.Add((Path.Combine(FolderName, KeyMapName), map));
            index.Append("- ").Append(KeyMapName).Append(": every key and what it does in each app.\n");
        }

        // The further pages: sounds and events, the cases, the outside calls, privacy, the changelog.
        foreach (var (resource, name, _, says) in FurtherPages)
        {
            if (Embedded(resource) is { } page)
            {
                files.Add((Path.Combine(FolderName, name), page));
                index.Append("- ").Append(name).Append(": ").Append(says).Append('\n');
            }
        }

        files.Insert(0, (Path.Combine(FolderName, IndexName), index.ToString()));
        files.Add((RulePath, Rule));
        // AH-8: the second rule file, when to use which of axKit Tools; kept current as the guides are.
        files.Add((AxKitToolsRule.RulePath, AxKitToolsRule.Text));
        return files;
    }

    /// <summary>
    /// Whether the working folder has never had the guides: the index or one of the two rule files is missing (the
    /// tools' rule in a folder an axKit before it wrote). Then they must be there before Claude Code starts, which
    /// reads the rules at its start; otherwise a refresh can follow in the background, the files of the version
    /// before serving until it is done.
    /// </summary>
    public static bool IsMissing(string workingFolder) =>
        !File.Exists(Path.Combine(workingFolder, FolderName, IndexName))
        || !File.Exists(Path.Combine(workingFolder, RulePath))
        || !File.Exists(Path.Combine(workingFolder, AxKitToolsRule.RulePath));

    /// <summary>
    /// Whether one of the two rule files is missing or no longer holds axKit's text (AH-7.7). Claude Code reads the
    /// rules as it starts, so a changed rule is put right before the start, not in the background after it: two small
    /// files read and compared, no more.
    /// </summary>
    public static bool RulesNeedRepair(string workingFolder) =>
        !Holds(Path.Combine(workingFolder, RulePath), AsWritten(Rule))
        || !Holds(Path.Combine(workingFolder, AxKitToolsRule.RulePath), AsWritten(AxKitToolsRule.Text));

    /// <summary>A text as <see cref="Write"/> puts it into its file: Windows line ends, one at the end.</summary>
    private static string AsWritten(string text) => text.ReplaceLineEndings("\r\n").TrimEnd() + "\r\n";

    /// <summary>Whether the file is there and holds exactly the text; a file that cannot be read does not.</summary>
    private static bool Holds(string path, string text)
    {
        try
        {
            return File.Exists(path) && File.ReadAllText(path) == text;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// The files written into <paramref name="workingFolder"/> (AH-7.1): those that are missing or no longer hold
    /// axKit's text (AH-7.7), and every one when
    /// the folder's marker does not hold <paramref name="version"/> or <paramref name="rewrite"/> asks for it (a
    /// development build, whose guides change without its version). The marker holds the version on its first line
    /// and then the path of every file axKit wrote, one a line; it is written last, so that a write that failed half
    /// way is done again. A file an earlier axKit wrote and this one no longer has (an app that left the bundle) is
    /// deleted, by the marker's list alone: a file the marker does not name is the user's and is never read, changed
    /// or deleted. Each file and the marker are written whole or not at all (<see cref="SafeFile"/>), so that a write cut
    /// short leaves no half file. Returns the paths written, from the working folder; empty when everything was current.
    /// Throws <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> as a file's write does.
    /// </summary>
    public static IReadOnlyList<string> Write(string workingFolder, string version, bool rewrite = false)
    {
        var marker = Path.Combine(workingFolder, FolderName, VersionName);
        var before = File.Exists(marker) ? File.ReadAllLines(marker) : [];
        var current = !rewrite && before.Length > 0 && before[0].Trim() == version;
        var files = Files(version);
        var written = new List<string>();
        // The files axKit wrote before, by the marker's word. A marker of an early axKit held the version alone: then
        // nothing tells whose a file is, and every name of the list counts as axKit's, as it did then.
        var listed = before.Skip(1).Select(line => line.Trim()).Where(line => line.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var tellsWhose = before.Length == 0 || listed.Count > 0;
        var usersOwn = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, text) in files)
        {
            var path = Path.Combine(workingFolder, name);
            // A file of axKit's that is there but no longer holds axKit's text (changed by the user, by another
            // program or by Claude itself, which may write in its working folder) is written again: what Claude
            // answers from is always what this version of axKit wrote (AH-7.7).
            if (current && Holds(path, AsWritten(text)))
            {
                continue;
            }

            // A file that is there, that no marker says axKit wrote and that does not hold axKit's text is the user's
            // own, whatever its name (a CHANGELOG.md of a project the working folder was pointed at, a name this
            // version claims for the first time): never written over, and never put on the marker, so that it is never
            // deleted either (AH-7.1).
            if (tellsWhose && !listed.Contains(name) && File.Exists(path) && !Holds(path, AsWritten(text)))
            {
                usersOwn.Add(name);
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path)!); // Data written, ai-working-folder: the AI help's documents in its working folder.
            // Whole or not at all, so that a write cut short leaves no half guide or rule file for Claude to read; past
            // the file door, as ToolDoorTests judges this member: the program door holds the question it serves.
            SafeFile.WritePastDoor(path, AsWritten(text)); // Data written, ai-working-folder: the AI help's documents in its working folder.
            written.Add(name);
        }

        if (!current)
        {
            var names = files.Select(file => file.Path).Where(name => !usersOwn.Contains(name)).ToList();
            foreach (var old in before.Skip(1).Select(line => line.Trim()).Where(line => IsOurs(line) && !names.Contains(line, StringComparer.OrdinalIgnoreCase)))
            {
                File.Delete(Path.Combine(workingFolder, old)); // Data written, ai-working-folder: the AI help's documents in its working folder.
            }

            // The marker as File.WriteAllLines wrote it (a Windows line end after each line), whole or not at all: a
            // marker cut short would drop names, and a file it no longer names would count as the user's own.
            SafeFile.WritePastDoor(marker, string.Concat(new[] { version }.Concat(names).Select(line => line + "\r\n"))); // Data written, ai-working-folder: the AI help's documents in its working folder.
        }

        return written;
    }

    /// <summary>
    /// Whether a path a marker names is one axKit could have written: a Markdown file directly in the documentation
    /// folder, or one of the two rule files. A marker is a file in the user's folder and could hold anything; nothing
    /// outside these places is ever deleted on its word.
    /// </summary>
    public static bool IsOurs(string path) =>
        string.Equals(path, RulePath, StringComparison.OrdinalIgnoreCase)
        || string.Equals(path, AxKitToolsRule.RulePath, StringComparison.OrdinalIgnoreCase)
        || (string.Equals(Path.GetDirectoryName(path), FolderName, StringComparison.OrdinalIgnoreCase)
            && Path.GetFileName(path) is { Length: > 3 } name
            && name.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
            && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0);

    private static string? Embedded(string name)
    {
        using var stream = typeof(AiDocumentation).Assembly.GetManifestResourceStream(name);
        if (stream is null)
        {
            return null;
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
