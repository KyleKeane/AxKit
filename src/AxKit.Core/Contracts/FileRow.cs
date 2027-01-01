namespace AxKit.Core.Contracts;

/// <summary>Every place in which axKit keeps something, each one row of <see cref="FileTable"/>, in its order.</summary>
public enum FileId
{
    // All of axKit's.
    Settings,
    Remembered,
    Keys,
    Theme,
    Sounds,
    Logs,
    Reports,
    UserFiles,
    Temporary,
    Upkeep,
    BuiltInFlows,

    // One app's.
    AiStore,
    AiCloudConversations,
    AiModelPreset,
    FilePlaces,
    HelpQuestionLog,
    Lists,
    ListPlaces,
    ListApprovalKey,
    NetworkConnections,
    NetworkDownloads,
    Permissions,
    VaultDatabases,
    VaultTemplates,
    VaultBackups,
    VaultPlaces,
    Workflows,
    SharedWorkflow,
    SharedUtility,
}

/// <summary>Where a thing is kept.</summary>
public enum FilePlace
{
    /// <summary>axKit's folder in the roaming part of the user's AppData.</summary>
    Settings,

    /// <summary>axKit's folder in the local part, which never leaves this computer.</summary>
    ThisComputer,

    /// <summary>The folder axKit in the user's Documents.</summary>
    Documents,
    WhereTheUserChooses,

    /// <summary>Beside the file it belongs to.</summary>
    BesideItsFile,

    /// <summary>Where the program that keeps it has it, or where a run needs it for a moment.</summary>
    Elsewhere,

    /// <summary>Compiled into AxKit.exe: no file.</summary>
    InTheProgram,
    NotDecided,
}

/// <summary>The form a thing is kept in, the whole of it.</summary>
public enum KeptAs
{
    /// <summary>One file of plain JSON.</summary>
    PlainJson,

    /// <summary>Plain text, a line for each entry.</summary>
    PlainText,

    /// <summary>One file, a zip of JSON files.</summary>
    PlainZip,

    /// <summary>The same zip sealed whole: it opens with the master password alone.</summary>
    SealedZip,

    /// <summary>The same zip, plain or sealed as the user chose.</summary>
    ZipPlainOrSealed,

    /// <summary>One sealed file for each thing, which nobody on this computer can open again.</summary>
    SealedForAnother,

    /// <summary>A private key under a passphrase of its own.</summary>
    SealedKey,

    /// <summary>A format others read and write too, as it is.</summary>
    SharedFormat,

    /// <summary>In the form of the program that keeps it.</summary>
    ItsMakers,

    /// <summary>Several passing files, each in the form its use asks for.</summary>
    Passing,

    /// <summary>Rows in the program.</summary>
    Rows,
    NotDecided,
}

/// <summary>Whether a window holds the thing against every other writer while it has it open.</summary>
public enum Held
{
    No,

    /// <summary>From the opening to the closing. A window that only reads holds nothing.</summary>
    WhileOpen,
    ByItsMaker,
}

/// <summary>The one way by which a program may reach it, always under the permissions.</summary>
public enum ProgramWay
{
    None,

    /// <summary>A setting at a time, by its name, in a window.</summary>
    BySetting,

    /// <summary>A plain one: through the window that holds it, as a file while none does. A sealed one never.</summary>
    WindowOrFile,

    /// <summary>As any file of the user's, but under an unsaved change of theirs.</summary>
    AsAnyFile,
}

/// <summary>How long it is kept.</summary>
public enum KeptFor
{
    UntilTheUserDeletes,

    /// <summary>Until the command that clears it.</summary>
    UntilCleared,

    /// <summary>As the setting for it says (<see cref="SettingId.AiKeepFor"/>).</summary>
    AsASettingSays,

    /// <summary>The newest few; an older one goes by itself.</summary>
    NewestFew,

    /// <summary>Until it is full, and then the older half once more.</summary>
    Rolls,

    /// <summary>Until the next one or the next start takes its place.</summary>
    UntilTheNext,

    /// <summary>For the moment of its use.</summary>
    AMoment,
    ItsMakersChoice,

    /// <summary>As long as this version of axKit.</summary>
    WithTheProgram,
}

/// <summary>
/// One place. <paramref name="Name"/> is its id as text; <paramref name="Owner"/> the one app that writes it, null for
/// axKit as a whole; <paramref name="Path"/> what it is called under its place, null where the name is the user's, its
/// maker's or not chosen; <paramref name="Ending"/> the one ending of its files, or one of the three words of
/// <see cref="FileTable"/>; <paramref name="Holds"/> what is in it, for a reader and never for the ear.
/// </summary>
public sealed record FileRow(
    FileId Id,
    string Name,
    AppId? Owner,
    FilePlace Place,
    string? Path,
    KeptAs KeptAs,
    string Ending,
    DataClass Class,
    Held Held,
    ProgramWay Program,
    KeptFor KeptFor,
    string Holds);
