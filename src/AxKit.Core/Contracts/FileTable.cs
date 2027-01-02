namespace AxKit.Core.Contracts;

/// <summary>
/// A thing of an earlier axKit that release 6 deletes: the app that does, at its first start and without asking, and says so;
/// <paramref name="Holds"/> what goes, for a reader and never for the ear.
/// </summary>
public sealed record OldThingDeleted(AppId By, string FromVersion, string ToVersion, string Holds);

/// <summary>
/// The contract table of the files (src/AxKit.Core/notes/contracts.md): everything axKit keeps, once. Release 6 starts
/// fresh: by itself it reads, moves or deletes no file of an earlier axKit, with the one exception of
/// <see cref="OldDeleted"/>. The user can: a button on axSettings' page of what axKit keeps lists those files by name, asks,
/// and deletes them (the maintainer, 2027-01-01). A row changes only at the maintainer's yes.
/// </summary>
public static class FileTable
{
    /// <summary>The ending of a row whose files each keep the one they have.</summary>
    public const string TheirOwn = "their own";

    /// <summary>The ending of what is no file.</summary>
    public const string NoFile = "no file";

    public const string NotDecided = "not decided";

    public static readonly IReadOnlyList<FileRow> Rows =
    [
        // ---- All of axKit's ----
        new(FileId.Settings, "bundle.settings", null, FilePlace.Settings, "settings", KeptAs.PlainJson, ".json", DataClass.Personal,
            Held.No, ProgramWay.BySetting, KeptFor.UntilTheUserDeletes, "every setting of SettingTable"),
        new(FileId.Remembered, "bundle.remembered", null, FilePlace.ThisComputer, "remembered", KeptAs.PlainJson, ".json", DataClass.Personal,
            Held.No, ProgramWay.None, KeptFor.UntilCleared,
            "the windows' places, the recent lists, the views, done hidden, axOpen's counts of starts, axVault's order of plain entries"),
        // No program, AI or workflow writes it.
        new(FileId.Keys, "bundle.keys", null, FilePlace.Settings, "keys", KeptAs.PlainJson, ".json", DataClass.Settings,
            Held.No, ProgramWay.None, KeptFor.UntilTheUserDeletes, "the keys the user changed, and no other"),
        new(FileId.Theme, "bundle.theme", null, FilePlace.Settings, "theme", KeptAs.PlainJson, ".json", DataClass.Settings,
            Held.No, ProgramWay.None, KeptFor.UntilTheUserDeletes, "the colours"),
        new(FileId.Sounds, "bundle.sounds", null, FilePlace.Settings, "sounds", KeptAs.SharedFormat, ".wav", DataClass.NothingPersonal,
            Held.No, ProgramWay.None, KeptFor.UntilTheUserDeletes, "the user's own sounds, beside the list of the names"),
        // One older file is kept beside each.
        new(FileId.Logs, "bundle.logs", null, FilePlace.ThisComputer, "logs", KeptAs.PlainText, ".log", DataClass.Personal,
            Held.No, ProgramWay.None, KeptFor.Rolls, "each app's log, the log of events, the log of axKit Tools"),
        // Sealed as it is written: its writer cannot read it again. The plain record beside them holds the kind, the time, the number and why one waits.
        new(FileId.Reports, "bundle.reports", AppId.Network, FilePlace.Settings, "reports", KeptAs.SealedForAnother, NotDecided, DataClass.Personal,
            Held.WhileOpen, ProgramWay.None, KeptFor.UntilTheUserDeletes, "the user's reports, sent or waiting, and the install id"),
        new(FileId.UserFiles, "bundle.user-files", null, FilePlace.WhereTheUserChooses, null, KeptAs.SharedFormat, TheirOwn, DataClass.Personal,
            Held.WhileOpen, ProgramWay.AsAnyFile, KeptFor.UntilTheUserDeletes, "the user's documents, exports and recordings"),
        // A picture of a window that axHelp took is never one of them: it stays in memory (ConnectionId.TextReader).
        new(FileId.Temporary, "bundle.temporary", null, FilePlace.Elsewhere, null, KeptAs.Passing, TheirOwn, DataClass.Personal,
            Held.No, ProgramWay.None, KeptFor.AMoment,
            "a run's folder, a failed run's log, the clipboard's picture that axRead reads text from, the files a program is started with, the lines for a project's own list of what Git leaves out"),
        new(FileId.Upkeep, "bundle.upkeep", null, FilePlace.BesideItsFile, null, KeptAs.Passing, TheirOwn, DataClass.Personal,
            Held.No, ProgramWay.None, KeptFor.UntilTheUserDeletes, "the copy of a file that would not read, the mark of a first start, the program's older files, the one entry at sign-in"),
        new(FileId.BuiltInFlows, "bundle.flows", null, FilePlace.InTheProgram, null, KeptAs.Rows, NoFile, DataClass.NothingPersonal,
            Held.No, ProgramWay.None, KeptFor.WithTheProgram, "axKit's own workflows"),

        // ---- One app's ----
        new(FileId.AiStore, "ai.store", AppId.Ai, FilePlace.NotDecided, null, KeptAs.SealedZip, EndingOf(AppId.Ai), DataClass.Secret,
            Held.WhileOpen, ProgramWay.None, KeptFor.AsASettingSays, "the AIs, each with every lasting yes axAI itself keeps for it, the servers made by others, the local conversations, the servers' keys"),
        // axKit cannot seal it, and axAI says so.
        new(FileId.AiCloudConversations, "ai.cloud-conversations", AppId.Ai, FilePlace.Elsewhere, null, KeptAs.ItsMakers, TheirOwn, DataClass.Secret,
            Held.ByItsMaker, ProgramWay.None, KeptFor.ItsMakersChoice, "the conversations with Claude Code, in its own folder"),
        // Its name of today is a former app's, so none is given.
        new(FileId.AiModelPreset, "ai.model-preset", AppId.Ai, FilePlace.Settings, null, KeptAs.PlainText, ".ini", DataClass.NothingPersonal,
            Held.No, ProgramWay.None, KeptFor.UntilTheNext, "the options of the model's server on this computer"),
        new(FileId.FilePlaces, "file.places", AppId.File, FilePlace.Documents, "places", KeptAs.PlainJson, ".json", DataClass.Personal,
            Held.No, ProgramWay.None, KeptFor.UntilTheUserDeletes, "the bookmarks, in the order the user arranged; the names and paths of Open with"),
        new(FileId.HelpQuestionLog, "help.question-log", AppId.Help, FilePlace.ThisComputer, null, KeptAs.PlainText, ".log", DataClass.Personal,
            Held.No, ProgramWay.None, KeptFor.UntilCleared, "what the user asked axHelp, only while the setting is on"),
        new(FileId.Lists, "list.index", AppId.List, FilePlace.Documents, "Lists", KeptAs.ZipPlainOrSealed, EndingOf(AppId.List), DataClass.UserContent,
            Held.WhileOpen, ProgramWay.WindowOrFile, KeptFor.UntilTheUserDeletes, "one list: its items, sections, fields and settings, its history where that is on"),
        new(FileId.ListPlaces, "list.places", AppId.List, FilePlace.Documents, @"Lists\places", KeptAs.PlainJson, ".json", DataClass.Personal,
            Held.No, ProgramWay.None, KeptFor.UntilTheUserDeletes, "where each list is, the sections of the lists, the saved searches"),
        new(FileId.ListApprovalKey, "list.approval-key", AppId.List, FilePlace.BesideItsFile, null, KeptAs.SealedKey, TheirOwn, DataClass.Secret,
            Held.No, ProgramWay.None, KeptFor.UntilTheNext, "the maintainer's key for approving outside reports, its private half sealed"),
        // On this computer alone, so that another one starts with every connection shut. One that does not read: all shut.
        // After a restart the master password is asked before a connection can be used: until then, all shut.
        new(FileId.NetworkConnections, "network.connections", AppId.Network, FilePlace.ThisComputer, "connections", KeptAs.SealedZip, NotDecided, DataClass.Personal,
            Held.WhileOpen, ProgramWay.None, KeptFor.UntilCleared,
            "which connections are open, ten uses of each, the number of the words agreed to, the newest version known and when it was asked"),
        new(FileId.NetworkDownloads, "network.downloads", AppId.Network, FilePlace.ThisComputer, null, KeptAs.ItsMakers, TheirOwn, DataClass.NothingPersonal,
            Held.WhileOpen, ProgramWay.None, KeptFor.UntilTheNext, "an update that was downloaded; the local model, in Documents, until the user deletes it"),
        // On this computer alone: on another, or from a backup, everything starts with none.
        new(FileId.Permissions, "settings.permissions", AppId.Settings, FilePlace.ThisComputer, null, KeptAs.SealedZip, EndingOf(AppId.Settings), DataClass.Personal,
            Held.WhileOpen, ProgramWay.None, KeptFor.UntilTheUserDeletes, "the permissions that last, the agreements, the yes to each kept command line, the switches of each database of workflows"),
        // Unencrypted only while templates are all it holds (DatabaseTable.MayBeUnencrypted).
        new(FileId.VaultDatabases, "vault.databases", AppId.Vault, FilePlace.WhereTheUserChooses, null, KeptAs.ZipPlainOrSealed, EndingOf(AppId.Vault), DataClass.Secret,
            Held.WhileOpen, ProgramWay.None, KeptFor.UntilTheUserDeletes, "one database: its logins, user names and templates, its groups and its settings; nothing of axVault's is kept outside one"),
        new(FileId.VaultPlaces, "vault.places", AppId.Vault, FilePlace.Documents, null, KeptAs.PlainJson, ".json", DataClass.Personal,
            Held.No, ProgramWay.None, KeptFor.UntilTheUserDeletes, "where each database is, its title and its kind"),
        // Unencrypted at the user's own choice for each database (DatabaseShows.Discoverable); as one is hidden again, its titles go.
        new(FileId.VaultTitles, "vault.titles", AppId.Vault, FilePlace.ThisComputer, null, KeptAs.PlainJson, ".json", DataClass.Personal,
            Held.No, ProgramWay.None, KeptFor.UntilTheUserDeletes, "the titles of the entries in the databases the user made discoverable, and nothing else of them"),
        // Always encrypted, and the one place a workflow runs from. What the user switched on for one is no part of it
        // (WorkflowSwitchTable.KeptIn); a signature is, and counts in no copy (WorkflowStepTable.IsSigned).
        new(FileId.Workflows, "workflow.store", AppId.Workflow, FilePlace.Documents, null, KeptAs.SealedZip, EndingOf(AppId.Workflow), DataClass.UserContent,
            Held.WhileOpen, ProgramWay.None, KeptFor.UntilTheUserDeletes, "one database of workflows: its workflows, each with its signature where the user accepted its risks, and its drafts; there can be several"),
        // As VaultTitles: for the search and for axHelp's list while the database is locked.
        new(FileId.WorkflowTitles, "workflow.titles", AppId.Workflow, FilePlace.ThisComputer, null, KeptAs.PlainJson, ".json", DataClass.UserContent,
            Held.No, ProgramWay.None, KeptFor.UntilTheUserDeletes, "the names of the workflows in the databases the user made discoverable, and nothing else of them"),
        // A plain file never runs, the user's own too (the maintainer, 2027-01-01): it comes back in as a draft.
        new(FileId.SharedWorkflow, "workflow.shared", AppId.Workflow, FilePlace.WhereTheUserChooses, null, KeptAs.PlainZip, EndingOf(AppId.Workflow), DataClass.UserContent,
            Held.No, ProgramWay.AsAnyFile, KeptFor.UntilTheUserDeletes, "one workflow, for another person"),
        new(FileId.SharedUtility, "utilities.shared", AppId.Utilities, FilePlace.WhereTheUserChooses, null, KeptAs.PlainZip, EndingOf(AppId.Utilities), DataClass.UserContent,
            Held.No, ProgramWay.AsAnyFile, KeptFor.UntilTheUserDeletes, "one utility, for another person"),
    ];

    /// <summary>What of an earlier axKit is deleted unasked: one thing, and every other old file stays until the user has it cleaned up (the maintainer, 2027-01-01; SPEC AX-5.14).</summary>
    public static readonly IReadOnlyList<OldThingDeleted> OldDeleted =
        [new(AppId.Clipboard, "3.7.0", "5.10.0", "the clipboard history kept between runs, in axClipboard's old file of settings and in the copy beside it")];

    /// <summary>The files approved for after release 6, by name alone.</summary>
    public static readonly IReadOnlyList<string> LaterNames = ["network.routes", "utilities.own", "help.rules"];

    /// <summary>The row of a place.</summary>
    public static FileRow Of(FileId id) => Rows[(int)id];

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The files of release 6",
        ["File", "Owner", "Place", "Called", "Form", "Ending", "Class", "Held", "A program", "Kept", "Holds"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            row.Name,
            row.Owner is { } owner ? AppTable.Of(owner).Name : "axKit",
            TablePage.Words(row.Place),
            row.Path ?? "-",
            TablePage.Words(row.KeptAs),
            row.Ending,
            TablePage.Words(row.Class),
            TablePage.Words(row.Held),
            TablePage.Words(row.Program),
            TablePage.Words(row.KeptFor),
            row.Holds,
        ])) + "\nDeleted of an earlier axKit: "
        + string.Join("; ", OldDeleted.Select(one => $"{one.Holds}, {one.FromVersion} to {one.ToVersion}, by {AppTable.Of(one.By).Name}"))
        + ".\nAfter release 6, by name alone: " + string.Join(", ", LaterNames) + ".\n";

    private static string EndingOf(AppId app) => AppTable.Of(app).Ending!;
}
