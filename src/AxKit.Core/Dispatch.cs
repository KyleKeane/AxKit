using System.Text.Json;
using AxKit.Core.Events;

namespace AxKit.Core;

/// <summary>What a command line starts: an app's verb (<see cref="Dispatch.AxChatCloud"/> and the rest, or
/// <see cref="Dispatch.Bundle"/>), the arguments that app gets, and an error text when the command line names a path
/// that does not exist.</summary>
public sealed record Launch(string App, string[] Arguments, string? Error = null);

/// <summary>
/// An app of the bundle: <paramref name="Name"/> is its name as shown and spoken ("axChatCloud", "axJSON", lower-case "ax"
/// so that a screen reader says it as a word), which stands in every title of its windows ("notes.md, axDown, C:\work\notes.md")
/// and names its Start menu entry; <paramref name="Verb"/> starts it (AX-1.1); <paramref name="Project"/> is the name
/// of its code (the folder src/AxChatCloud, the class AxChatCloudApp, the icon AxChatCloud.ico), which keeps the C# spelling.
/// <paramref name="Group"/> is its place among the apps (AX-9.2: the Window menu's lists keep the groups together with a
/// separator between them); <paramref name="Opens"/> what it opens from a path; <paramref name="ShowIn"/> whether every
/// window's Show current folder in submenu offers it (AX-9.10). Every list of apps in the windows reads these, so a new
/// app is in the Window menu, axFile's Open with axKit apps and access layers, the Show in submenus and Recently closed by its line in <see cref="Dispatch.Apps"/>.
/// The properties below are for the scripts (docs/axKit/app-kit.md AK-4.1): the installer reads them through
/// <c>AxKit.exe apps</c> (<see cref="Dispatch.Listing"/>), tools/make-icon.ps1 and run.ps1 off this file.
/// </summary>
public sealed record App(string Name, string Verb, string Project, AppGroup Group, Opens Opens, bool ShowIn = false)
{
    /// <summary>The Start menu entry's description (AX-2.2): the name, a comma, what the app is.</summary>
    public string Description { get; init; } = "";

    /// <summary>The icon's letters and colour, which tools/make-icon.ps1 draws into src/AxKit/&lt;Project&gt;.ico.</summary>
    public AppIcon Icon { get; init; } = new("Ax", 31, 78, 121);

    /// <summary>What File Explorer's Open with axKit submenu offers the app on (AX-2.3), when it is not <see cref="Opens"/>.</summary>
    public Opens? Explorer { get; init; }

    /// <summary>The file types the submenu's file entry is shown on; every file when empty.</summary>
    public IReadOnlyList<string> Types { get; init; } = [];

    /// <summary>The file types the app is a program for under Windows' Open with (AX-2.3, B-9), with the type name Windows shows for them; <c>*</c> is every file.</summary>
    public IReadOnlyList<string> OpenWith { get; init; } = [];

    public string TypeName { get; init; } = "";

    /// <summary>
    /// The type of the app's window (docs/axKit/framework.md; its <c>type</c> in docs/axKit/components.json, which
    /// <c>ComponentsTests</c> holds this to), for the sound of a window opening (docs/axKit/SPEC.md AX-7.11a): a start
    /// plays it before the window is made, and so takes the type from here. The navigator unless said, the type
    /// tools/new-app.ps1 gives a new app; axTemplate's is its browser's (its launcher, a start of its own, is a hotkey
    /// window, <see cref="WindowOpening"/>).
    /// </summary>
    public WindowType? Window { get; init; } = WindowType.Navigator;

    /// <summary>
    /// Whether the app keeps one window and a start with a path hands the path to it and ends (axMedia, axPreview;
    /// docs/axKit/SPEC.md AX-7.2): such a start opens no window of its own, and the window that takes the path plays the
    /// sound of a window opening as it comes to the front (<see cref="WindowOpening.AtStart"/>).
    /// </summary>
    public bool KeepsOneWindow { get; init; }

    /// <summary>
    /// Whether the app runs in the background from sign-in (axStart, axClip; docs/axStart/SPEC.md AS-1.3): the
    /// installer's value under the Run key, and the package's startup task (tools/make-manifest.ps1).
    /// </summary>
    public bool AtSignIn { get; init; }

    /// <summary>
    /// Whether the app has a process that runs in the background as the <see cref="AtSignIn"/> apps do, started
    /// with <c>&lt;verb&gt; --hidden</c>, without a Store entry of its own and so without a startup task of the
    /// package: axTemplate's launcher (docs/axTemplate/SPEC.md TP-1.4; the maintainer's word of 2026-11-23: its hotkey
    /// is on for everyone after an installation and after an update). The installer starts it and its first run
    /// writes the Run key, as for the others; in the Store's copy it is started with them
    /// (<see cref="StoreFirstStart"/>, docs/axKit/SPEC.md AX-13.4b).
    /// </summary>
    public bool InBackground { get; init; }

    /// <summary>
    /// Whether the Store's package has a Start menu entry for the app (docs/axKit/SPEC.md AX-13.2): the Store allows
    /// eight per package and no hidden one (measured 2026-11-09), so these are the maintainer's eight; every other app
    /// is reached by its console command, by a file of its kind, by the Window menu's Apps or Access layers and from axFile.
    /// </summary>
    public bool StoreEntry { get; init; }

    /// <summary>
    /// Whether a template has a check of its own for the app (docs/axTemplate/SPEC.md TP-2.2, TP-5.2): an app whose
    /// window has a field or a text a template is put into, or whose forms are where text is written. The one place
    /// that says it: <see cref="TemplateStore.AppsWithField"/> is the names of these apps, in the order of <see cref="Dispatch.Apps"/>.
    /// </summary>
    public bool TemplateCheck { get; init; }

    /// <summary>
    /// The program an access layer works through ("Claude Code"), empty for a standalone app (AX-11.1): an app that
    /// starts or talks to a program axKit does not include is an access layer, in <see cref="AppGroup.Programs"/>, <see cref="AppGroup.Ai"/> or <see cref="AppGroup.Utilities"/>.
    /// </summary>
    public string AccessLayerFor { get; init; } = "";

    public bool IsAccessLayer => AccessLayerFor.Length > 0;

    /// <summary>
    /// Whether the app starts or talks to a program as it opens or soon after (Claude Code, a shell, KeePassXC,
    /// llama.cpp's server, MCP servers): every access layer, since that is what one is (AX-11.1). Opening one is an
    /// act (docs/axKit/mcp.md MC-3.1): its menu items are marked act, and <c>axkit_open</c> and a menu item in a run
    /// through axKit Tools ask the user first (MC-6.5a, MC-7), since what a new window does is its own process's,
    /// past every door of the run that opened it.
    /// </summary>
    public bool RunsAProgram => IsAccessLayer;

    /// <summary>
    /// What the app's window holds that a program could not simply read from the user's files, as one sentence ("This
    /// window holds passwords."), for a sensitive app (<see cref="Sensitive"/>) and for no other; null for a standard app (docs/axKit/mcp.md MC-4.6; the
    /// maintainer's decision of 2026-12-02, docs/axKit/road-to-6.md: content unlocked by a secret the user typed, or
    /// content that lives only in memory). A sensitive app's door of axKit Tools is never opened by a file, by "for
    /// all" or by a tool: only by the user, with the command in its window's Session menu, until that window closes or
    /// hides, Windows locks, the app forgets what it held (axPass's lock, another database, an unlock) or the user
    /// closes the door there. Nothing of its content enters axKit's recent actions, a report or AI help, whatever the
    /// door's state: a notice is recorded by fixed words (<c>Notice.Recorded</c>, else
    /// <see cref="RecentActions.UnnamedNotice"/>), a command that is an entry of a list of the user's things by its
    /// number (<see cref="RecentActions.LabelOrEntryNumber"/>), the focus by its kind and place, the window by the app's
    /// name alone (<see cref="AxKitWindows.KeptTitle(App, string)"/>), its log by no line in a report or diagnostics
    /// (<c>ReportPrivacy.LogLinesOf</c>), its start line by the count of its arguments
    /// (<see cref="CommandLineText.ForStartLine"/>), Recently closed by the app alone
    /// (<see cref="RecentlyClosed.PathKept"/>), and the log of axKit Tools writes a refusal by its kind
    /// (<c>McpAudit.Result</c>), and axHelp's screenshot key takes no picture of its windows (docs/axHelp/SPEC.md
    /// HE-3.1a), and Windows leaves its windows out of every picture of the screen unless its window says otherwise,
    /// as axChatLocal's does (<c>AxKitForm.LeftOutOfScreenPictures</c>, docs/axKit/SPEC.md AX-11.14). A new app is asked
    /// this one question at its birth (PrivateWindowsTests).
    /// </summary>
    public string? Holds { get; init; }

    /// <summary>
    /// Whether the app is sensitive: what its window holds is of the class <see cref="DataClass.Secret"/>
    /// (<see cref="Data"/>), or it has the window's words for it (<see cref="Holds"/>). Either one is enough, so that an
    /// app that states only one of the two is never taken for a standard app; in <see cref="Dispatch.Apps"/> the two
    /// always go together (<c>PrivateWindowsTests</c>).
    /// </summary>
    public bool Sensitive => Holds is not null || Data?.Class == DataClass.Secret;

    /// <summary>
    /// The secret a standard app holds in memory for a moment or while it runs, as words ("the approval passphrase and
    /// key while a report is signed"); null for an app that holds none and for a sensitive app, whose whole content is
    /// secret (<see cref="Sensitive"/>). It makes the app ask Windows to leave its memory out of a crash report
    /// (<see cref="LeavesMemoryOutOfCrashReport"/>, docs/axKit/SPEC.md AX-11.14a) and changes nothing else: the app
    /// stays a standard app for axKit Tools, reports and pictures of the screen.
    /// </summary>
    public string? SecretInMemory { get; init; }

    /// <summary>
    /// Whether the app's process asks Windows to leave its memory out of a crash report (security rules SR-85 and SR-124,
    /// AX-11.14a): a sensitive app, or one that states the secret it holds in memory. Such an app's <c>Run</c> calls
    /// <see cref="CrashReport.LeaveHeapOut"/> as its first statement; <c>CrashReportTests</c> holds the code to this
    /// line.
    /// </summary>
    public bool LeavesMemoryOutOfCrashReport => Sensitive || SecretInMemory is not null;

    /// <summary>AI help's refusal where AI help is not offered in the app's windows (axChatLocal); null where it is offered.</summary>
    public string? NoAiHelp { get; init; }

    /// <summary>The sentence the report form adds in the app's windows (axChatLocal's: nothing of the conversation is in it); null for none.</summary>
    public string? Report { get; init; }

    /// <summary>
    /// The App the app's agreements are kept under in the consent file when it is not <see cref="Name"/>: the name it
    /// had when the user agreed, kept byte for byte so that no yes is asked again after a rename (AX-11.5; axChatCloud
    /// keeps <see cref="Consent.ChatCloudApp"/>, "axClaude"). Null for every other app.
    /// </summary>
    public string? ConsentName { get; init; }

    /// <summary>The App the app's agreements are kept under (AX-11.5, AX-11.5a): <see cref="ConsentName"/>, else <see cref="Name"/>. What is said in the reminder is the name, never this.</summary>
    public string ConsentApp => ConsentName ?? Name;

    /// <summary>
    /// What the app's window holds and its class, one row of the table of each app's kind of data
    /// (docs/axKit/apps.md shows it; PrivateWindowsTests holds that every app states it and that the sensitive apps
    /// are the ones of the class <see cref="DataClass.Secret"/>). Null only for an app whose author has not decided.
    /// </summary>
    public AppData? Data { get; init; }

    /// <summary>
    /// The app's name wherever the user meets it (AX-11.2): the name alone for a standalone app, "axChatCloud, access layer
    /// for Claude Code" for an access layer. Window titles, menus, About and the installer's entries use this, never
    /// <see cref="Name"/> alone.
    /// </summary>
    public string Title => IsAccessLayer ? $"{Name}, {Dispatch.AccessLayer} for {AccessLayerFor}" : Name;

    /// <summary>
    /// What the app's own Start menu entry is named, "axKit" and its title: install.ps1's shortcut and the Store
    /// package's entry (tools/make-manifest.ps1) write these words themselves, held to this by <c>InventoryTests</c>;
    /// axStart leaves an entry of this name out of its list, where the app has its own row (docs/axStart/SPEC.md AS-2.1).
    /// </summary>
    public string StartMenuName => $"axKit {Title}";
}

/// <summary>
/// A verb and a name an app had before it took its present ones (docs/axKit/SPEC.md AX-1.1a): <paramref name="Verb"/>
/// still starts the app, <paramref name="Name"/> is still read as the app's, and <paramref name="Now"/> is the present
/// verb of the app it now is. One line of <see cref="Dispatch.Former"/> each.
/// </summary>
public sealed record FormerApp(string Verb, string Name, string Now)
{
    /// <summary>
    /// Whether the name keeps its console command beside the app's own (<c>axClaude.cmd</c>, the Store's alias
    /// <c>axClaude.exe</c>; AX-1.1a): true where the release before still installed it, so that a command the user
    /// typed keeps working; false for a name whose command was given up already (axDescribe's, since 5.7.0), so that
    /// none comes back.
    /// </summary>
    public bool KeepsCommand { get; init; }
}

/// <summary>The class of what an app's window holds; the class decides the rules (docs/axKit/road-to-6.md section 4, decision 4 of the afternoon).</summary>
public enum DataClass
{
    /// <summary>Content that is or may be a secret: unlocked by a secret the user typed, or kept in memory alone. The sensitive apps (<see cref="App.Sensitive"/>).</summary>
    Secret,

    /// <summary>The user's own documents and records, and what a program under an access layer shows: files, a shell's output, a repository, a conversation Claude Code holds.</summary>
    Personal,

    /// <summary>What the user wrote for the app itself: lists, templates, workflows.</summary>
    UserContent,

    /// <summary>The app's own settings alone.</summary>
    Settings,

    /// <summary>Nothing the user wrote or keeps.</summary>
    NothingPersonal,
}

/// <summary>What an app's window holds, in a few words, and its class (<see cref="App.Data"/>).</summary>
public sealed record AppData(DataClass Class, string What);

/// <summary>An app's icon: two letters in white on a rounded square of the colour.</summary>
public sealed record AppIcon(string Letters, int Red, int Green, int Blue);

/// <summary>The groups of the apps, in the Window menu's order (AX-9.2): the standalone apps' groups, then the access layers (AX-11.3).</summary>
public enum AppGroup
{
    // Each group takes one block of four function keys (AX-8.18 rule 6, the maintainer's ask of 2026-11-23), so that
    // a group holds at most four apps: the standalone apps on Ctrl+F1 to F4, F5 to F8 and F9 to F12, the access layers
    // on Ctrl+Shift+F1 to F4 and F5 to F8.

    /// <summary>Getting around the computer: the launcher, the files, the clipboard, the templates (Ctrl+F1 to F4).</summary>
    GettingAround,

    /// <summary>Documents and media: the editors, the viewer, the player (Ctrl+F5 to F8).</summary>
    Documents,

    /// <summary>Tools: tasks, the calculator, the processes, the automations (Ctrl+F9 to F12).</summary>
    Tools,

    /// <summary>The access layers over a program axKit does not include (AX-11.1): the shells, KeePassXC (Ctrl+Shift+F1 to F4).</summary>
    Programs,

    /// <summary>The AI access layers (AX-11.1): axChatCloud, axChatLocal, and the other agents to come (Ctrl+Shift+F5 to F8; the maintainer, 2026-11-23: "make the ai function keys be there own group").</summary>
    Ai,

    /// <summary>The access layers that are utilities: axHelp, axMCP (Ctrl+Shift+F9 to F12; the maintainer, 2026-11-23: "axhelp and axMCP are probably more in the utilities").</summary>
    Utilities,
}

/// <summary>What an app opens from a path: a file's app given a folder is refused, a folder's app given a file gets the file's folder.</summary>
public enum Opens
{
    Nothing,
    Folders,
    Files,
    FilesAndFolders,
}

/// <summary>
/// Decides which app <c>AxKit.exe</c> starts (docs/axKit/SPEC.md AX-1). The first argument may be a verb naming one of
/// <see cref="Apps"/>; without one, a folder goes to AxChatCloud and a file to AxDown, AxJSON or AxMedia by its kind; an
/// option (<c>--project</c>, a bare <c>--</c>) or no argument at all means AxChatCloud (B-8). <c>--help</c> and
/// <c>--version</c> alone are answered by the bundle itself. Pure code: it only looks at the arguments and asks the
/// file system whether a path is a folder or a file.
/// </summary>
public static class Dispatch
{
    public const string AxChatCloud = "chatcloud";
    public const string AxDown = "down";
    public const string AxJSON = "json";
    public const string AxTerminal = "terminal";
    public const string AxFile = "file";
    public const string AxMedia = "media";
    public const string AxPreview = "preview";
    public const string AxStart = "start";
    public const string AxProcess = "process";
    public const string AxTask = "task";
    public const string AxPass = "pass";
    public const string AxCalc = "calc";
    public const string AxClip = "clip";
    public const string AxMCP = "mcpclient";
    public const string AxHelp = "help";
    public const string AxAutomate = "automate";
    public const string AxTemplate = "template";
    public const string AxChatLocal = "chatlocal";

    /// <summary>
    /// axTask's start in its form alone, Add a task (docs/axTask/SPEC.md TK-10): the argument after axTask's verb that
    /// axStart's key from anywhere gives (docs/axStart/SPEC.md AS-4.4), named here since an app never refers to another.
    /// </summary>
    public const string TaskQuickAdd = "--quick-add";

    /// <summary>
    /// The verbs and names apps were released under before they took their present ones (AX-1.1a), each with the
    /// present verb of the app it now is: axDescribe, merged into axHelp, and axClaude, renamed axChatCloud. Not
    /// apps: no list of the windows, no page and no key table reads this. A former verb starts the app
    /// (<see cref="Decide"/>, <see cref="OfVerb"/>), so that a sign-in start, a shortcut, a script, an older
    /// window's Update and restart or a habit that says it keeps working; a former name is the app's wherever a name is
    /// read back from the user's files (<see cref="ByName"/>: the app keys, the recently closed list, a template's
    /// check) and from a console command's name in the Store's copy (<see cref="VerbOfProgramName"/>). The installer
    /// and the package keep the console command of a former name whose row says so (<see cref="FormerApp.KeepsCommand"/>:
    /// axClaude's, not axDescribe's), and the installer removes the Start menu entry of every former name
    /// (<see cref="ListingJson"/>, <c>formerCommands</c> and <c>formerNames</c>).
    /// </summary>
    public static readonly IReadOnlyList<FormerApp> Former =
    [
        new("describe", "axDescribe", AxHelp),
        new("claude", "axClaude", AxChatCloud) { KeepsCommand = true },
    ];

    /// <summary>Not an app: the executable answers <c>--help</c> and <c>--version</c>, or reports <see cref="Launch.Error"/>.</summary>
    public const string Bundle = "axkit";

    /// <summary>Not an app: the broker of axKit Tools, started by an MCP client and speaking to it on standard input and output (docs/axKit/mcp.md MC-1.1).</summary>
    public const string Mcp = "mcp";

    /// <summary>Not an app: the apps of <see cref="Apps"/> as JSON on standard output, for install.ps1 (AX-1.4, AX-2.3).</summary>
    public const string Listing = "apps";

    /// <summary>A group's name in running text, the F1 texts' and the documents' (AX-9.2): "getting around", "documents and media".</summary>
    public static string GroupName(AppGroup group) => group switch
    {
        AppGroup.GettingAround => "getting around",
        AppGroup.Documents => "documents and media",
        AppGroup.Tools => "tools",
        AppGroup.Programs => "programs",
        AppGroup.Ai => "AI",
        _ => "utilities",
    };

    /// <summary>The keyword of every access layer's title (AX-11.2): "axChatCloud, access layer for Claude Code".</summary>
    public const string AccessLayer = "access layer";

    /// <summary>
    /// The apps, in the order every list of the windows shows them, by group (AX-9.2), the standalone apps
    /// first and the access layers last (AX-11.3, a test keeps it so): one line here puts an
    /// app in the Window menu, axFile's Open with axKit apps and access layers, the Show in submenus and Recently closed, and with its properties in
    /// the installer's Start menu, File Explorer and Open with entries and the icon script. tools/new-app.ps1 writes a
    /// new app's line; each entry starts with <c>new("name", Verb, "Project", ...</c> on a line of its own, which the
    /// scripts read (tools/apps.ps1).
    /// </summary>
    public static readonly IReadOnlyList<App> Apps =
    [
        new("axStart", AxStart, "AxStart", AppGroup.GettingAround, Opens.Nothing)
        {
            Data = new(DataClass.Personal, "the apps, the user's own app keys and the windows closed lately, with the paths they held"),
            Description = "axStart, a program launcher behind a hotkey", Icon = new("As", 150, 90, 20), AtSignIn = true, StoreEntry = true, Window = WindowType.Hotkey,
        },
        new("axFile", AxFile, "AxFile", AppGroup.GettingAround, Opens.FilesAndFolders, ShowIn: true)
        {
            Data = new(DataClass.Personal, "the names of files and folders, which axKit Tools are there to read"),
            Description = "axFile, a file manager for one folder", Icon = new("Af", 90, 50, 130), StoreEntry = true, Window = WindowType.Navigator,
        },
        new("axClip", AxClip, "AxClip", AppGroup.GettingAround, Opens.Nothing)
        {
            Data = new(DataClass.Secret, "the clipboard's history, which can hold a password, in memory alone"),
            Description = "axClip, a clipboard history behind a hotkey", Icon = new("Ab", 160, 50, 50), AtSignIn = true, StoreEntry = true, Window = WindowType.Hotkey,
            Holds = "This window holds the clipboard's history.",
        },
        new("axTemplate", AxTemplate, "AxTemplate", AppGroup.GettingAround, Opens.Nothing)
        {
            Data = new(DataClass.UserContent, "the templates the user wrote to paste"),
            Description = "axTemplate, your templates, put in anywhere", Icon = new("Ae", 80, 80, 120), InBackground = true, Window = WindowType.Navigator,
        },
        new("axDown", AxDown, "AxDown", AppGroup.Documents, Opens.Files)
        {
            Data = new(DataClass.Personal, "a document the user opened in it"),
            Description = "axDown, a plain editor for Markdown and text files", Icon = new("Ad", 31, 110, 70), StoreEntry = true, Window = WindowType.Editor, TemplateCheck = true,
            OpenWith = [.. MarkdownOutline.Extensions, ".txt"], TypeName = "Text document (axDown)",
        },
        new("axJSON", AxJSON, "AxJSON", AppGroup.Documents, Opens.Files)
        {
            Data = new(DataClass.Personal, "a document the user opened in it"),
            Description = "axJSON, an editor for JSON files", Icon = new("Aj", 120, 70, 20), Window = WindowType.Editor, TemplateCheck = true,
            Types = [".json"], OpenWith = [".json"], TypeName = "JSON document (axJSON)",
        },
        new("axPreview", AxPreview, "AxPreview", AppGroup.Documents, Opens.Files)
        {
            Data = new(DataClass.Personal, "a document the user opened in it"),
            Description = "axPreview, a read-only viewer for text files", Icon = new("Ap", 70, 70, 140), Window = WindowType.Editor, KeepsOneWindow = true,
            OpenWith = ["*"], TypeName = "File (axPreview)",
        },
        new("axMedia", AxMedia, "AxMedia", AppGroup.Documents, Opens.FilesAndFolders)
        {
            Data = new(DataClass.Personal, "the media files of a folder and the player"),
            Description = "axMedia, a player for sound and video files", Icon = new("Am", 20, 100, 110), Explorer = Opens.Files, Window = WindowType.Navigator, KeepsOneWindow = true,
            Types = [.. MediaFiles.SoundExtensions, .. MediaFiles.VideoExtensions], OpenWith = [.. MediaFiles.SoundExtensions, .. MediaFiles.VideoExtensions],
            TypeName = "Media file (axMedia)",
        },
        new("axTask", AxTask, "AxTask", AppGroup.Tools, Opens.Folders)
        {
            Data = new(DataClass.UserContent, "the user's task lists, which axKit Tools read and add to on purpose (MC-8); a passphrase field is secret by its control"),
            Description = "axTask, tasks and lists", Icon = new("Ak", 30, 120, 80), StoreEntry = true, Window = WindowType.Navigator, TemplateCheck = true,
            SecretInMemory = "the approval passphrase and key while a report is signed, and a list action's hidden field",
        },
        new("axCalc", AxCalc, "AxCalc", AppGroup.Tools, Opens.Nothing)
        {
            Data = new(DataClass.NothingPersonal, "sums"),
            Description = "axCalc, a calculator with a history", Icon = new("Ac", 90, 100, 30), Window = WindowType.Conversation, TemplateCheck = true,
        },
        new("axProcess", AxProcess, "AxProcess", AppGroup.Tools, Opens.Nothing)
        {
            Data = new(DataClass.NothingPersonal, "the running processes, the services and the startup programs, as Windows tells any program"),
            Description = "axProcess, the processes, services and startup programs", Icon = new("Ar", 120, 40, 90), Window = WindowType.Navigator,
        },
        new("axAutomate", AxAutomate, "AxAutomate", AppGroup.Tools, Opens.Folders)
        {
            Data = new(DataClass.UserContent, "the workflows and their runs"),
            Description = "axAutomate, workflows that drive the windows of axKit", Icon = new("Aa", 80, 80, 120), Window = WindowType.Navigator,
        },
        new("axTerminal", AxTerminal, "AxTerminal", AppGroup.Programs, Opens.Folders, ShowIn: true)
        {
            Data = new(DataClass.Personal, "a shell's commands and output, which hold whatever a command prints"),
            AccessLayerFor = "your shell", Description = "axTerminal, access layer for your shell: PowerShell, Command Prompt or Git Bash as a transcript", Icon = new("At", 40, 40, 40), StoreEntry = true, Window = WindowType.Conversation, TemplateCheck = true,
            SecretInMemory = "a passphrase or token sent without recording (AT-3.4), and a shell's own command line, which can hold a token",
        },
        new("axPass", AxPass, "AxPass", AppGroup.Programs, Opens.Files)
        {
            Data = new(DataClass.Secret, "a KeePass database's entries, while the master password the user typed holds it open"),
            AccessLayerFor = "KeePassXC", Description = "axPass, access layer for KeePassXC: a KeePass password database", Icon = new("Aw", 20, 40, 100), Window = WindowType.Navigator, TemplateCheck = true,
            Types = [".kdbx"], OpenWith = [".kdbx"], TypeName = "KeePass database (axPass)",
            Holds = "This window holds passwords.",
        },
        new("axChatCloud", AxChatCloud, "AxChatCloud", AppGroup.Ai, Opens.Folders, ShowIn: true)
        {
            Data = new(DataClass.Personal, "Claude Code's conversation, which Claude Code sends to Anthropic itself"),
            AccessLayerFor = "Claude Code", Description = "axChatCloud, access layer for Claude Code: its conversation as plain text", Icon = new("Ax", 31, 78, 121), StoreEntry = true, Window = WindowType.Conversation, TemplateCheck = true,
            ConsentName = Consent.ChatCloudApp,
        },
        new("axChatLocal", AxChatLocal, "AxChatLocal", AppGroup.Ai, Opens.Nothing)
        {
            Data = new(DataClass.Secret, "a private conversation with a language model on this computer or the local network, and a server's key"),
            Description = "axChatLocal, access layer for language model servers: a conversation with a language model on this computer or your local network, heard as it is written", AccessLayerFor = "language model servers", Icon = new("Ai", 40, 100, 90), Window = WindowType.Conversation,
            Holds = "This window holds a private conversation with a language model on this computer or your local network.",
            NoAiHelp = "AI help is not offered in axChatLocal: what this window holds stays on this computer",
            Report = "Nothing of the conversation is in this report: axChatLocal adds its commands and the titles of its notices alone.",
        },
        new("axHelp", AxHelp, "AxHelp", AppGroup.Utilities, Opens.Nothing)
        {
            Data = new(DataClass.Personal, "a conversation with Claude in axChatCloud's window, and a screenshot the user took into it"),
            Description = "axHelp, access layer for Claude Code: your conversation with Claude and a screenshot into it, from anywhere, behind two hotkeys", AccessLayerFor = "Claude Code", Icon = new("Ah", 60, 90, 150), AtSignIn = true, StoreEntry = true, Window = WindowType.Hotkey,
        },
        new("axMCP", AxMCP, "AxMCP", AppGroup.Utilities, Opens.Folders)
        {
            Data = new(DataClass.Personal, "the MCP servers the user added and what their tools answer"),
            Description = "axMCP, access layer for MCP servers: the tools, resources and prompts of any MCP server on this computer, started and run by hand", AccessLayerFor = "MCP servers", Icon = new("Mc", 70, 60, 110), Window = WindowType.Navigator, TemplateCheck = true,
            SecretInMemory = "the values of an MCP server's environment variables and its command line, which can be tokens",
        },
    ];

    /// <summary>
    /// What <c>AxKit.exe apps</c> prints (AX-1.4): one JSON object per app of <see cref="Apps"/>, in its order, with the
    /// installer's words for File Explorer's submenu ("folders", "files"). install.ps1 builds its Start menu entries,
    /// commands, submenu entries and Open with registrations from it, so the installer keeps no list of its own.
    /// <c>formerCommands</c> are the app's former names that keep a console command (<see cref="FormerCommandsOf"/>,
    /// AX-1.1a): install.ps1 writes a command under each, tools/make-manifest.ps1 keeps each as an alias of the package.
    /// <c>formerNames</c> are all its former names (<see cref="FormerNamesOf"/>): install.ps1 removes the Start menu
    /// entry each had.
    /// </summary>
    public static string ListingJson() => JsonSerializer.Serialize(
        Apps.Select(app => new
        {
            name = app.Name,
            title = app.Title,
            accessLayer = app.IsAccessLayer,
            verb = app.Verb,
            project = app.Project,
            description = app.Description,
            explorer = (app.Explorer ?? app.Opens) switch
            {
                Opens.Folders => new[] { "folders" },
                Opens.Files => ["files"],
                Opens.FilesAndFolders => ["folders", "files"],
                _ => [],
            },
            types = app.Types,
            openWith = app.OpenWith,
            typeName = app.TypeName,
            atSignIn = app.AtSignIn,
            storeEntry = app.StoreEntry,
            formerCommands = FormerCommandsOf(app),
            formerNames = FormerNamesOf(app),
        }),
        new JsonSerializerOptions { WriteIndented = true });

    /// <summary>The app of a present verb, exactly as the constants spell it (a former verb is no app's here).</summary>
    public static App Of(string verb) => Apps.First(app => app.Verb == verb);

    /// <summary>
    /// The app of a verb in any case, null for a word no app has: an app's present verb, or a verb it had before
    /// (<see cref="Former"/>, AX-1.1a), which gives the app it now is. Whoever needs the present verb takes
    /// <see cref="App.Verb"/> of the answer, never the word it asked with.
    /// </summary>
    public static App? OfVerb(string? verb) =>
        Apps.FirstOrDefault(app => string.Equals(app.Verb, verb, StringComparison.OrdinalIgnoreCase))
        ?? Former.Where(former => string.Equals(former.Verb, verb, StringComparison.OrdinalIgnoreCase)).Select(former => Of(former.Now)).FirstOrDefault();

    /// <summary>
    /// The names an app had before its present one (<see cref="Former"/>, AX-1.1a), in the table's order: the Start
    /// menu entries the installer removes, a template's check.
    /// </summary>
    public static IReadOnlyList<string> FormerNamesOf(App app) => [.. FormersOf(app).Select(former => former.Name)];

    /// <summary>
    /// The former names of <see cref="FormerNamesOf"/> whose row keeps a console command (<see cref="FormerApp.KeepsCommand"/>,
    /// AX-1.1a): the commands the installer writes and the aliases the package keeps beside the app's own.
    /// </summary>
    public static IReadOnlyList<string> FormerCommandsOf(App app) => [.. FormersOf(app).Where(former => former.KeepsCommand).Select(former => former.Name)];

    /// <summary>The rows of <see cref="Former"/> of the app, in the table's order.</summary>
    private static IEnumerable<FormerApp> FormersOf(App app) => Former.Where(former => former.Now == app.Verb);

    /// <summary>The names of the sensitive apps (<see cref="App.Sensitive"/>) for a sentence: "axPass, axClip and axChatLocal" with <paramref name="last"/> "and", in the list's order.</summary>
    public static string SensitiveNames(string last)
    {
        var names = Apps.Where(app => app.Sensitive).Select(app => app.Name).ToList();
        return names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + $" {last} " + names[^1];
    }

    /// <summary>
    /// The app of a name as shown and spoken ("axDown", any case), null for a name no app has; the one place a name is
    /// matched against <see cref="Apps"/> (axAutomate's SensitiveSteps matches the same way over the lists its callers
    /// give it, so that its tests can add an app). A name an app had before (<see cref="Former"/>, AX-1.1a: "axClaude", "axDescribe")
    /// gives the app it now is, so that what the user's files hold under it (app-keys.json, recently-closed.json) and an
    /// older window's title still name it.
    /// </summary>
    public static App? ByName(string name) =>
        Apps.FirstOrDefault(app => string.Equals(app.Name, name, StringComparison.OrdinalIgnoreCase))
        ?? Former.Where(former => string.Equals(former.Name, name, StringComparison.OrdinalIgnoreCase)).Select(former => Of(former.Now)).FirstOrDefault();

    /// <summary>
    /// The path an app is started on from a file or a folder in hand (AX-9.10, axFile AF-4.9): the path itself when the
    /// app opens its kind, the folder of a file for an app that opens folders only, null for a folder given to an app
    /// that opens files only, or for an app that opens nothing.
    /// </summary>
    public static string? PathFor(App app, string path, bool isFolder) => (app.Opens, isFolder) switch
    {
        (Opens.FilesAndFolders, _) or (Opens.Folders, true) or (Opens.Files, false) => path,
        (Opens.Folders, false) => System.IO.Path.GetDirectoryName(path),
        _ => null,
    };

    public const string Usage = """
        Usage: AxKit [chatcloud|down|json|terminal|file|media|preview|start|process|task|pass|calc|clip|mcpclient|help|automate|template|chatlocal] [arguments]

          AxKit chatcloud [<folder>] ...  axChatCloud, the front end for Claude Code (AxKit chatcloud --help lists its options)
          AxKit claude [<folder>] ...  the same: the verb before, which still works
          AxKit down [<file>]          axDown, the text editor
          AxKit json [<file>]          axJSON, the JSON editor
          AxKit terminal [<folder>]    axTerminal, a shell in the folder as a transcript
          AxKit file [<folder or file>] axFile, the file manager, on the folder (a file selected in its folder)
          AxKit media [<file or folder>...] [--add]  axMedia, the player: the file with its folder's sound and video files after it, or a folder's; --add appends to the open window's queue
          AxKit preview [<file>]       axPreview, the read-only viewer, on the file (the open axPreview window takes it)
          AxKit start [--hidden]       axStart, the program launcher: its search field, or with --hidden running until its hotkey
          AxKit process                axProcess, the processes, services and startup programs
          AxKit task [<folder>]        axTask, tasks and lists as a folder of small files
          AxKit pass [<database>]      axPass, a KeePass password database
          AxKit calc                   axCalc, the calculator
          AxKit clip [--hidden]        axClip, the clipboard history: its search field, or with --hidden running until its hotkey
          AxKit mcpclient [<folder>]   axMCP, the MCP servers Claude Code knows and your own: their tools, resources and prompts, run by hand
          AxKit help [--hidden | <picture>]  axHelp, your conversation with Claude from anywhere: its hotkeys; a picture file put into the conversation (AxKit describe is the same)
          axKit automate [<folder>]   axAutomate, workflows that drive the windows of axKit
          axKit template              axTemplate, your templates, put in anywhere
          axKit chatlocal             axChatLocal, a conversation with a language model on this computer or your local network, heard as it is written
          AxKit <folder>               the same as AxKit chatcloud <folder>
          AxKit <file>                 the same as AxKit down <file>, AxKit json <file> for a .json file, AxKit pass <file> for a .kdbx file, or AxKit media <file> for a sound or video file
          AxKit                        axChatCloud on the current folder
          AxKit mcp                    the server of axKit Tools, for an MCP client to start (axKit menu, axKit Tools)
          AxKit apps                   the apps as JSON on standard output, for the installer and other scripts
          --help, --version           this text, or the version

        The installed console commands axkit, axChatCloud, axdown, axjson, axterminal, axfile, axmedia, axpreview, axstart, axprocess, axtask, axpass, axcalc, axclip, axmcp, axhelp, axAutomate, axTemplate and axChatLocal stand for AxKit, AxKit chatcloud, AxKit down, AxKit json, AxKit terminal, AxKit file, AxKit media, AxKit preview, AxKit start, AxKit process, AxKit task, AxKit pass, AxKit calc, AxKit clip, AxKit mcpclient, AxKit help, AxKit automate, AxKit template and AxKit chatlocal; axclaude, the command before axChatCloud, still stands for AxKit chatcloud.
        """;

    /// <summary>Whether an argument asks for the usage text: the forms Windows and Unix programs take (the apps' hosts read it too).</summary>
    public static bool IsHelpFlag(string argument) => argument is "--help" or "-h" or "-?" or "/?";

    /// <summary>
    /// The editor a file opens in (AX-1.2; axFile's Open in editor AF-1.3, axPreview's Edit AP-1.4):
    /// axJSON's verb for a .json file, axDown's for any other.
    /// </summary>
    public static string EditorOf(string path) =>
        Path.GetExtension(path).Equals(".json", StringComparison.OrdinalIgnoreCase) ? AxJSON : AxDown;

    /// <summary>The file types the two editors open (their Open with lists), so that a viewer knows what is text whatever its bytes say.</summary>
    public static IEnumerable<string> EditorExtensions => Apps.Where(app => app.Verb is AxDown or AxJSON).SelectMany(app => app.OpenWith);

    /// <summary>
    /// The verb of a console command's name (AX-13.2): the Store's package starts every app's command (<c>axDown.exe</c>)
    /// through one entry, and Windows gives the process the command's own path as the first word of its command line,
    /// so the name says which app was meant. A former name's command (<c>axClaude.exe</c>, AX-1.1a) gives the present
    /// verb of the app it now is (<see cref="ByName"/>). Null for <c>axkit</c>, <c>AxKit</c> and any other name.
    /// </summary>
    public static string? VerbOfProgramName(string? programPath)
    {
        if (string.IsNullOrEmpty(programPath))
        {
            return null;
        }

        return ByName(Path.GetFileNameWithoutExtension(programPath))?.Verb;
    }

    /// <summary>
    /// The arguments with the verb the Store's package means put first (docs/axKit/SPEC.md AX-13.2): the console
    /// command's name when the process was started through one (<paramref name="programPath"/>, the command line's
    /// first word, <see cref="VerbOfProgramName"/>), else the package entry's (<paramref name="applicationId"/>,
    /// <see cref="PackageIdentity.ApplicationId"/>: the entry "AxDown" means down; tools/make-manifest.ps1 names the
    /// entries after the projects). Nothing changes for the entry "AxKit", the first entry, which carries every
    /// command and the file types of the apps without an entry and lets <see cref="Decide"/> read the arguments as
    /// outside the package; nor when the arguments already begin with a verb, a present or a former one
    /// (<see cref="OfVerb"/>), or a word of the bundle's, since Windows may pass the entry's own parameters as well.
    /// </summary>
    public static string[] WithApplicationVerb(string[] args, string? applicationId, string? programPath = null)
    {
        if (args.Length > 0)
        {
            var first = args[0];
            if (OfVerb(first) is not null
                || IsHelpFlag(first) || first == "--version"
                || string.Equals(first, Mcp, StringComparison.OrdinalIgnoreCase)
                || string.Equals(first, Listing, StringComparison.OrdinalIgnoreCase))
            {
                return args;
            }
        }

        var verb = VerbOfProgramName(programPath)
            ?? (string.IsNullOrEmpty(applicationId) ? null : Apps.FirstOrDefault(app => app.Project == applicationId)?.Verb);
        return verb is null ? args : [verb, .. args];
    }

    /// <summary>
    /// The app a process of this program was started for, read off its whole command line as a start reads its
    /// arguments (<see cref="WithApplicationVerb"/>): the console command's name in the first word (<c>axPass.exe</c>),
    /// else the verb after the program (<c>AxKit.exe pass</c>), a present or a former one (<see cref="OfVerb"/>). Null
    /// when neither says it: a start with no verb, a file's or a folder's start (which <see cref="Decide"/> reads from
    /// the disk), a package entry whose verb Windows does not put on the command line. For axHelp's picture
    /// (docs/axHelp/SPEC.md HE-3.1a), which refuses a window whose app is told by neither this nor its title.
    /// </summary>
    public static App? AppOfCommandLine(string? commandLine)
    {
        var words = CommandLineWords(commandLine);
        if (words.Count == 0)
        {
            return null;
        }

        var arguments = WithApplicationVerb([.. words.Skip(1)], null, words[0]);
        return arguments.Length > 0 ? OfVerb(arguments[0]) : null;
    }

    /// <summary>A command line as its words: separated by spaces or tabs, a part in double quotes keeping its spaces; empty for none. Enough for a program path and a verb; no backslash rules.</summary>
    public static IReadOnlyList<string> CommandLineWords(string? commandLine)
    {
        var words = new List<string>();
        if (string.IsNullOrWhiteSpace(commandLine))
        {
            return words;
        }

        var word = new System.Text.StringBuilder();
        var quoted = false;
        var inWord = false;
        foreach (var c in commandLine)
        {
            if (c == '"')
            {
                quoted = !quoted;
                inWord = true;
            }
            else if ((c == ' ' || c == '\t') && !quoted)
            {
                if (inWord)
                {
                    words.Add(word.ToString());
                    word.Clear();
                    inWord = false;
                }
            }
            else
            {
                word.Append(c);
                inWord = true;
            }
        }

        if (inWord)
        {
            words.Add(word.ToString());
        }

        return words;
    }

    /// <summary>
    /// The app a command line starts and the arguments it gets (AX-1.1 to AX-1.3). A first word that is an app's verb,
    /// its present one or one it had before (<see cref="OfVerb"/>, AX-1.1a: <c>claude</c> starts axChatCloud,
    /// <c>describe</c> axHelp), in any case, starts that app under its present verb with the rest of the arguments.
    /// </summary>
    public static Launch Decide(string[] args)
    {
        if (args.Length == 0)
        {
            return new Launch(AxChatCloud, args);
        }

        var first = args[0];
        if (OfVerb(first) is { } named)
        {
            return new Launch(named.Verb, args[1..]);
        }

        if (IsHelpFlag(first) || first == "--version")
        {
            return new Launch(Bundle, args);
        }

        if (string.Equals(first, Mcp, StringComparison.OrdinalIgnoreCase))
        {
            return new Launch(Mcp, args[1..]);
        }

        if (string.Equals(first, Listing, StringComparison.OrdinalIgnoreCase))
        {
            return new Launch(Listing, args[1..]);
        }

        if (first.StartsWith("--", StringComparison.Ordinal))
        {
            // An AxChatCloud option such as --project, or the bare -- that starts a new conversation.
            return new Launch(AxChatCloud, args);
        }

        if (Directory.Exists(first))
        {
            return new Launch(AxChatCloud, args);
        }

        if (File.Exists(first))
        {
            // AX-1.2: a .json file is AxJSON's, a KeePass database axPass's, a sound or video file AxMedia's, any other file AxDown's.
            if (EditorOf(first) == AxJSON)
            {
                return new Launch(AxJSON, args);
            }

            if (Path.GetExtension(first).Equals(".kdbx", StringComparison.OrdinalIgnoreCase))
            {
                return new Launch(AxPass, args);
            }

            return new Launch(MediaFiles.IsMedia(first) ? AxMedia : AxDown, args);
        }

        return new Launch(Bundle, args, $"There is no folder or file at {first}.");
    }
}
