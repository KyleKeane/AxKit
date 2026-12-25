namespace AxKit.Core;

/// <summary>
/// Where the bundle keeps its files (docs/axKit/SPEC.md AX-5.1): one folder for the bundle, one file per app. Settings
/// in <c>%APPDATA%\AxKit\&lt;app&gt;.json</c>, logs in <c>%LOCALAPPDATA%\AxKit\logs</c>, downloaded updates in
/// <c>%LOCALAPPDATA%\AxKit\updates</c>. The files are named after the apps: <c>axChatCloud.json</c>, <c>axDown.log</c>.
/// </summary>
public static class AppPaths
{
    public static string SettingsFile(string app) => Path.Combine(SettingsFolder, app + ".json");

    /// <summary>The folder every settings file is in.</summary>
    public static string SettingsFolder { get; } =
        Path.Combine(Home(Environment.SpecialFolder.ApplicationData), "AxKit");

    /// <summary>
    /// The user's local application data folder itself (<c>%LOCALAPPDATA%</c>), or a test run's own home: where winget
    /// keeps a portable package's files, which axChatLocal's Install llama.cpp looks in, reading only.
    /// </summary>
    public static string LocalAppData => Home(Environment.SpecialFolder.LocalApplicationData);

    /// <summary>The folder of what axKit keeps for itself on this computer alone (the logs, the log of axKit Tools, axChatLocal's keys, the updates), which axKit Tools never reach (<see cref="ToolPaths"/>).</summary>
    public static string LocalFolder { get; } =
        Path.Combine(Home(Environment.SpecialFolder.LocalApplicationData), "AxKit");

    /// <summary>
    /// The folder of what the user writes with axKit and would want to keep, find, back up or sync: <c>axKit</c> in
    /// the user's Documents (docs/axKit/SPEC.md AX-5.11; the maintainer's decision of 2026-11-23). Settings, logs and
    /// what axKit keeps for itself stay under AppData; nothing here is needed for axKit to run, so deleting any of
    /// it breaks nothing. And AppData is the package's private folder in the Store's copy, which Windows removes
    /// with an uninstall: Documents is not. In a test run it is a Documents folder of the run's own home. Windows is
    /// asked for the Documents folder without a look at the disk (a folder that is redirected and away for the moment
    /// is still the user's), and <see cref="DocumentsFolderFor"/> says what counts when it names none.
    /// </summary>
    public static string UserFolder { get; } =
        AutomationEnvironment.Home is { } home
            ? Path.Combine(home, "Documents", "axKit")
            : Path.Combine(DocumentsFolderFor(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments, Environment.SpecialFolderOption.DoNotVerify),
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile, Environment.SpecialFolderOption.DoNotVerify)), "axKit");

    /// <summary>
    /// The Documents folder as Windows names it, or <c>Documents</c> in the profile folder when it names none
    /// (the empty answer would make <see cref="UserFolder"/> a path relative to whatever folder the process was
    /// started in). Pure.
    /// </summary>
    public static string DocumentsFolderFor(string documents, string profile) =>
        documents.Length > 0 ? documents : Path.Combine(profile, "Documents");

    /// <summary>The folder of the bundle's templates (docs/axTemplate/SPEC.md TP-2.1): a list of the item format, every item one template; <c>Templates</c> in <see cref="UserFolder"/>.</summary>
    public static string TemplatesRoot => Path.Combine(UserFolder, "Templates");

    /// <summary>axChatLocal's kept conversations (docs/axChatLocal/SPEC.md CH-5.3), one file each, encrypted for this Windows account: <c>axChatLocal\conversations</c> in <see cref="UserFolder"/>; nothing is written there while Options, Conversations, Keep conversations is off.</summary>
    public static string ChatConversationsFolder => Path.Combine(UserFolder, "axChatLocal", "conversations");

    /// <summary>
    /// axTask's top folder of lists when the user set none (docs/axKit/SPEC.md AX-5.11): <c>Tasks</c> in
    /// <see cref="UserFolder"/>; for someone whose lists are in <c>Documents\Tasks</c> already, the earlier default,
    /// and who has none in the new place, that folder still (an update moves it, <see cref="TakeOverUserFolders"/>;
    /// one that could not be moved stays in use). Asked of the disk at each use, so that it is asked after that move.
    /// </summary>
    public static string TasksFolder =>
        TasksFolderFor(UserFolder, Path.Combine(Path.GetDirectoryName(UserFolder)!, "Tasks"), Directory.Exists);

    /// <summary>
    /// The first start of a version that keeps the user's content in <see cref="UserFolder"/> (AX-5.11; the
    /// maintainer's choice of 2026-11-23, "Move both on update"): what the earlier defaults held moves in, by
    /// <see cref="TakeOverFolder"/>, the whole folder in one step, so that a start that could not move it (OneDrive
    /// or an older axTask holding a file) leaves it whole and in use, and moves it the next time. Nothing when the
    /// folder is no full path (Windows named no Documents folder and no profile).
    /// <c>Documents\Tasks</c> into <c>Tasks</c>, only when it holds axTask's lists (<see cref="IsTaskFolder"/>: the
    /// name is a common one) and axTask's settings do not name it as a folder the user chose; <c>Documents\axKit
    /// Claude</c> into <c>Claude</c>, unless AI help's settings name it. Claude Code finds its conversations by the
    /// folder's path, so axHelp starts a new conversation after the move; the folder's own files, its CLAUDE.md and
    /// its permissions, move with it. Never in a test run, whose folders are its own.
    /// </summary>
    public static void TakeOverUserFolders()
    {
        if (AutomationEnvironment.Home is not null || !Path.IsPathFullyQualified(UserFolder))
        {
            return;
        }

        var documents = Path.GetDirectoryName(UserFolder)!;
        var tasks = Path.Combine(documents, "Tasks");
        if (IsTaskFolder(tasks) && !NamesFolder(ReadOrNull(SettingsFile("axTask")), "folder", tasks))
        {
            TakeOverFolder(tasks, Path.Combine(UserFolder, "Tasks"));
        }

        var claude = Path.Combine(documents, "axKit Claude");
        if (Directory.Exists(claude) && !NamesFolder(ReadOrNull(AiHelpFile), "workingFolder", claude))
        {
            TakeOverFolder(claude, Path.Combine(UserFolder, "Claude"));
        }
    }

    /// <summary>Whether a folder holds axTask's lists: a <c>list.json</c> in it or in a folder of it, or a smart list (<c>.filter.json</c>).</summary>
    public static bool IsTaskFolder(string folder)
    {
        try
        {
            return Directory.Exists(folder)
                && (File.Exists(Path.Combine(folder, "list.json"))
                    || Directory.EnumerateFiles(folder, "*.filter.json").Any()
                    || Directory.EnumerateDirectories(folder).Any(list => File.Exists(Path.Combine(list, "list.json"))));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// Whether a settings file's text names <paramref name="folder"/> in its property <paramref name="name"/> (case and
    /// a last separator not minded); false for no text and a text that does not read. A text that names the property
    /// twice, capitals aside, counts as naming the folder, whatever its values: its app reads such a file as one that
    /// cannot be read (bundle AX-5.3), which folder was meant is not guessed, and so nothing is moved.
    /// </summary>
    public static bool NamesFolder(string? settingsText, string name, string folder)
    {
        if (string.IsNullOrWhiteSpace(settingsText))
        {
            return false;
        }

        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(settingsText, new System.Text.Json.JsonDocumentOptions { CommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (document.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object)
            {
                return false;
            }

            var members = document.RootElement.EnumerateObject().Where(member => string.Equals(member.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
            if (members.Count > 1)
            {
                return true;
            }

            return members.Count == 1
                && members[0].Value.ValueKind == System.Text.Json.JsonValueKind.String
                && members[0].Value.GetString() is { Length: > 0 } named
                && string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(named)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    private static string? ReadOrNull(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The rule of <see cref="TasksFolder"/>, pure: the new place, unless only the earlier one is there.</summary>
    public static string TasksFolderFor(string userFolder, string earlier, Func<string, bool> exists)
    {
        var now = Path.Combine(userFolder, "Tasks");
        return !exists(now) && exists(earlier) ? earlier : now;
    }

    /// <summary>The bundle's one list of recently closed files and folders, for the Window menu (AX-9.4).</summary>
    public static string RecentlyClosedFile { get; } =
        Path.Combine(Home(Environment.SpecialFolder.ApplicationData), "AxKit", "recently-closed.json");

    /// <summary>What the user has agreed to (AX-11.5, AX-11.5a): each access layer's first connection to a program, each update's terms, and every yes an app keeps (a folder, a repository, an action of a list, the files of Claude's working folder).</summary>
    public static string ConsentFile { get; } =
        Path.Combine(Home(Environment.SpecialFolder.ApplicationData), "AxKit", "consent.json");

    /// <summary>
    /// What AI help's last yes for each working folder covered (docs/axKit/ai-help.md AH-7.8): each obeyed file's path
    /// from the folder and hash, written after the agreement in <see cref="ConsentFile"/>. It decides nothing (AX-11.5a);
    /// it only lets the next question name what is new, changed or gone.
    /// </summary>
    public static string AiFolderFilesFile { get; } =
        Path.Combine(Home(Environment.SpecialFolder.ApplicationData), "AxKit", "ai-folder-files.json");

    /// <summary>The user's own sounds (AX-7.12): a WAV file named as a sound plays in its place (<c>Audio/CustomSounds</c>).</summary>
    public static string SoundsFolder { get; } = Path.Combine(SettingsFolder, "sounds");

    /// <summary>The settings of the whole bundle (AX-3.1): the update check at start, one switch for every app.</summary>
    public static string BundleSettingsFile { get; } =
        Path.Combine(Home(Environment.SpecialFolder.ApplicationData), "AxKit", "bundle.json");

    /// <summary>The user's own app keys (AX-8.18 rule 6): an app's name and its key, or none, over the defaults (<see cref="AppLaunchKeys"/>); one file for the bundle.</summary>
    public static string AppKeysFile { get; } =
        Path.Combine(Home(Environment.SpecialFolder.ApplicationData), "AxKit", "app-keys.json");

    /// <summary>The theme (docs/axKit/theme.md TH-1.1): a colour or "system" for every class of object the windows draw; one file for the bundle.</summary>
    public static string ThemeFile { get; } =
        Path.Combine(Home(Environment.SpecialFolder.ApplicationData), "AxKit", "theme.json");

    /// <summary>AI help (docs/axKit/ai-help.md AH-1.1): the switch, the folders Claude may read, the model; one file for the bundle.</summary>
    public static string AiHelpFile { get; } =
        Path.Combine(Home(Environment.SpecialFolder.ApplicationData), "AxKit", "ai-help.json");

    /// <summary>The access of axKit Tools (docs/axKit/mcp.md MC-6.1): the two switches, reading and opening, and running commands.</summary>
    public static string McpFile { get; } =
        Path.Combine(Home(Environment.SpecialFolder.ApplicationData), "AxKit", "mcp.json");

    /// <summary>
    /// axChatLocal's keys for its servers (docs/axChatLocal/SPEC.md CH-7.3): one file a connection, each kept with DPAPI for this
    /// Windows account (<see cref="UserSecret"/>), never in a settings file; never roamed, so under the local folder.
    /// </summary>
    public static string ChatKeysFolder { get; } = Path.Combine(LocalFolder, "axChatLocal-keys");

    /// <summary>Every call through axKit Tools, one line each (MC-6.6).</summary>
    public static string McpAuditFile { get; } = Path.Combine(LocalFolder, "mcp-audit.log");

    /// <summary>
    /// The folder of the files axKit writes for Claude Code to read at its start (the files below): <c>AxKit</c> in the
    /// user's temporary folder, a test run's own folder in a run. One rule for both kinds of copy: in the Store's copy
    /// a folder the package makes under AppData is the package's private one, which Claude Code, a program outside the
    /// package, does not see, while the temporary folder is the same folder for both (measured with a probe started as
    /// an entry of the package, docs/axKit/store-distribution.md 3.4). Each file names a program file of this computer,
    /// so it never roams, and each is written again before a start that names it when it is missing or holds another text,
    /// so that a cleaned temporary folder loses nothing. axKit Tools never reach it, as they never reach the two folders
    /// above (<see cref="ToolPaths"/>).
    /// </summary>
    public static string ClaudeCodeFilesFolder { get; } =
        Path.Combine(AutomationEnvironment.Home ?? Path.GetTempPath(), "AxKit");

    /// <summary>
    /// This AxKit.exe as an MCP server for Claude Code's <c>--mcp-config</c> (MC-6.9): written before a conversation
    /// that loads axKit Tools starts; in <see cref="ClaudeCodeFilesFolder"/>.
    /// </summary>
    public static string McpClaudeConfigFile { get; } =
        Path.Combine(ClaudeCodeFilesFolder, "claude-mcp.json");

    /// <summary>
    /// The settings file a question of AI help hands Claude Code with <c>--settings</c> (docs/axKit/ai-help.md
    /// AH-2.6): it turns the hooks off for that run. Written again before each question when it does not hold
    /// axKit's text; in <see cref="ClaudeCodeFilesFolder"/>.
    /// </summary>
    public static string ClaudeNoHooksFile { get; } =
        Path.Combine(ClaudeCodeFilesFolder, "claude-no-hooks.json");

    public static string LogsFolder { get; } = Path.Combine(LocalFolder, "logs");

    /// <summary>The log of events (docs/axKit/events.md section 9 point 5): times and kinds alone, written only while the bundle's switch is on (<see cref="Events.EventLogger"/>).</summary>
    public static string EventLogFile { get; } = Path.Combine(LogsFolder, "events.log");

    /// <summary>The user's reports as an axTask list (docs/axKit/reports.md RP-5.1): one item per report, sent or not.</summary>
    public static string ReportsFolder { get; } = Path.Combine(SettingsFolder, "reports");

    /// <summary>The reports' own settings (RP-6.3): the install's reporter id, and the blocklist last read.</summary>
    public static string ReportsFile { get; } =
        Path.Combine(Home(Environment.SpecialFolder.ApplicationData), "AxKit", "reports.json");

    public static string UpdatesFolder { get; } = Path.Combine(LocalFolder, "updates");

    /// <summary>The recordings of a console window's raw stream (axChatCloud's and axTerminal's Record), made when first asked for (<c>ConsoleForm</c>); a test run's own in a run.</summary>
    public static string RecordingsFolder { get; } = Path.Combine(LocalFolder, "recordings");

    /// <summary>The marker of the Store's copy's first start (<see cref="StoreFirstStart"/>, AX-13.4a): its existence says the background apps were started once for this install; its text, the version the apps without a startup task were last started for. Never read or written in a test run (<see cref="StoreFirstStart.Applies"/>).</summary>
    public static string StoreFirstStartFile { get; } = Path.Combine(LocalFolder, "store-first-start.done");

    /// <summary>Where install.ps1 puts the bundle (AX-2.1), and the program file there, which an update starts again.</summary>
    public static string InstallFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "AxKit");

    public static string InstalledExe => Path.Combine(InstallFolder, "AxKit.exe");

    /// <summary>
    /// The name of the mutex that keeps one process of a background app (axStart AS-1.2; axClip, axHelp)
    /// per home: <c>Local\AxKit.AxStart</c> for the user's, and with a mark of the run's folder for a test run
    /// (<see cref="AutomationEnvironment.Home"/>), so that the run's app and the user's own, which keeps running from
    /// sign-in, never take each other for a second start (the user's axHelp would otherwise make every test start end
    /// at once).
    /// </summary>
    public static string OneAtATime(string app) => RunMark is { } mark ? @"Local\AxKit." + app + "." + mark : @"Local\AxKit." + app;

    /// <summary>
    /// A mark of the test run this process belongs to, twelve hex digits from its folder
    /// (<see cref="AutomationEnvironment.Home"/>); null for the user's own processes. It keeps a run's mutexes and the
    /// pipes of axKit Tools apart from the user's (<see cref="OneAtATime"/>, <see cref="Mcp.McpPipeName"/>).
    /// </summary>
    public static string? RunMark => AutomationEnvironment.Home is { } home ? MarkOf(home) : null;

    /// <summary>The mark of a run's folder, the case not minded.</summary>
    public static string MarkOf(string home) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(home.ToUpperInvariant())), 0, 6);

    /// <summary>
    /// The first start after the rename (docs/axKit/SPEC.md AX-5.4, B-16): what Axit, the bundle's name up to 4.0.0,
    /// kept in <c>%APPDATA%\Axit</c> and <c>%LOCALAPPDATA%\Axit</c> moves into the AxKit folders, so that every app
    /// finds its settings, the recently closed list, the consents, the setting of axKit Tools, and the logs as they were.
    /// Never in a test run, whose folders are its own.
    /// </summary>
    public static void TakeOverOldFolders()
    {
        if (AutomationEnvironment.Home is not null)
        {
            return;
        }

        foreach (var folder in new[] { Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.LocalApplicationData })
        {
            var root = Environment.GetFolderPath(folder);
            TakeOverFolder(Path.Combine(root, "Axit"), Path.Combine(root, "AxKit"));
        }
    }

    /// <summary>
    /// Moves what <paramref name="oldFolder"/> holds into <paramref name="folder"/>; nothing when the old folder does
    /// not exist, or when either is no full path (a path relative to the folder the process was started in is never
    /// moved). When the new folder is not there, the old one becomes it in one step, whole or not at all: a new folder
    /// made first and filled entry by entry would, on a move stopped half way (a file in use), leave the user's lists in
    /// two folders, the new one already the one in use. When the new folder is there, entry by entry: a file it lacks
    /// is moved, a file it has stays, a subfolder is taken over the same way, and the old folder goes once it is
    /// empty. A start that could not move everything finishes the next time.
    /// </summary>
    public static void TakeOverFolder(string oldFolder, string folder)
    {
        if (!Path.IsPathFullyQualified(oldFolder) || !Path.IsPathFullyQualified(folder) || !Directory.Exists(oldFolder))
        {
            return;
        }

        try
        {
            if (!Directory.Exists(folder))
            {
                if (Path.GetDirectoryName(folder) is { Length: > 0 } parent)
                {
                    Directory.CreateDirectory(parent); // Data written, earlier-folders: an earlier folder's files moved to the new one.
                }

                Directory.Move(oldFolder, folder); // Data written, earlier-folders: an earlier folder's files moved to the new one.
                return;
            }

            foreach (var entry in Directory.GetFileSystemEntries(oldFolder))
            {
                var destination = Path.Combine(folder, Path.GetFileName(entry));
                if (Directory.Exists(entry))
                {
                    if (Directory.Exists(destination))
                    {
                        TakeOverFolder(entry, destination);
                    }
                    else
                    {
                        Directory.Move(entry, destination); // Data written, earlier-folders: an earlier folder's files moved to the new one.
                    }
                }
                else if (!File.Exists(destination))
                {
                    File.Move(entry, destination); // Data written, earlier-folders: an earlier folder's files moved to the new one.
                }
            }

            if (Directory.GetFileSystemEntries(oldFolder).Length == 0)
            {
                Directory.Delete(oldFolder); // Data written, earlier-folders: an earlier folder's files moved to the new one.
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Error($"{LogNames.Folder(oldFolder)} could not be moved into {LogNames.Folder(folder)}; it is tried again at the next start", ex);
        }
    }

    /// <summary>
    /// The folder the settings, the recently closed list and the logs live under: the user's, or a test run's own
    /// (<see cref="AutomationEnvironment.Home"/>), so that its windows neither read nor write the user's files
    /// (docs/axKit/automation.md); a run's folder counts only with the run's secret (security rule SR-35).
    /// </summary>
    private static string Home(Environment.SpecialFolder folder) =>
        AutomationEnvironment.Home ?? Environment.GetFolderPath(folder);
}
