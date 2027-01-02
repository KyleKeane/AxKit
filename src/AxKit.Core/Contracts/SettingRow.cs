using System.Globalization;

namespace AxKit.Core.Contracts;

/// <summary>Every setting of release 6, each one row of <see cref="SettingTable"/>, in its order.</summary>
public enum SettingId
{
    // All of axKit.
    AiSwitch,
    NetworkSwitch,
    QuestionWord,
    FontFamily,
    FontSize,
    FontBold,
    ThemeOn,
    Colours,
    WordWrap,
    SayNewLine,
    HeadingSound,
    EntrySounds,
    WindowSound,
    TaskbarFlash,
    SayWhyRefused,
    EventLog,
    DetailedLog,
    KeepRecent,
    SessionEnd,
    UnlockChoice,
    StartWithWindows,
    AppKeys,
    Chimes,
    WorkingMusic,
    LineTicks,
    BehindCall,
    StatusWords,
    HeadingSigns,
    LinesKept,
    LogLinesThatLeave,

    // One app's own.
    AiSpeakReplies,
    AiSpeakToolCalls,
    AiSpeakWhileReading,
    AiSilentWords,
    AiAllowedUnaskedWords,
    AiBackgroundSound,
    AiBackgroundChords,
    AiSayBackground,
    AiShowThinking,
    AiKeepConversations,
    AiKeepFor,
    AiDefaultChat,
    AiTimeStamps,
    AiModelFirewall,
    ClipboardRecord,
    EditSayLineNumbers,
    FileShowHidden,
    FileShowPeriodNames,
    FileSayEachFile,
    FileRowSays,
    FileStartIn,
    FilePlayingSpeed,
    HelpQuestionLog,
    HelpRunsBuiltIn,
    ListNewList,
    ListFolder,
    ListQuickAddList,
    OpenCountStarts,
    ReadTellChanges,
    SettingsProcessSays,
    SettingsProcessOrder,
    TerminalShell,
    TerminalSpeakOutput,
    TerminalTimeStamps,
    VaultGiveBack,
    VaultSearchSays,
    VaultDefaultDatabase,
    WorkflowStepSays,
}

/// <summary>Whose value a setting has.</summary>
public enum Inherits
{
    /// <summary>A switch of all of axKit, above every value of every app. Two alone.</summary>
    Switch,

    /// <summary>One value for all of axKit, which no app replaces.</summary>
    OneForAll,

    /// <summary>
    /// axKit's value, and an app may have its own in its place. On the app's page in axSettings the first choice is "as
    /// axKit", with axKit's value, and the values come after it: for a yes or no, On and Off.
    /// </summary>
    AppMayReplace,

    /// <summary>One app's own, or one of each app named; axKit has no value for it.</summary>
    AppsOwn,
}

/// <summary>What a program may do with a setting, by its name, in a window that is open to it.</summary>
public enum ProgramMay
{
    Nothing,
    Read,

    /// <summary>Read it, and ask to change it, one question for each change (<see cref="PermissionId.Setting"/>).</summary>
    AskToChange,
}

/// <summary>What sort of value a setting starts on.</summary>
public enum StartsAs
{
    On,
    Off,

    /// <summary>One of the row's options, by its id.</summary>
    Option,

    /// <summary>Every option.</summary>
    All,
    Number,
    Text,

    /// <summary>A place under the user's Documents.</summary>
    Folder,

    /// <summary>None chosen, or an empty list.</summary>
    None,

    /// <summary>As Windows has it.</summary>
    AsWindows,
}

/// <summary>The value a setting starts on: its sort, and the value as text where the sort alone does not say it.</summary>
public sealed record StartValue
{
    public static readonly StartValue On = new(StartsAs.On, null);

    public static readonly StartValue Off = new(StartsAs.Off, null);

    public static readonly StartValue All = new(StartsAs.All, null);

    public static readonly StartValue None = new(StartsAs.None, null);

    public static readonly StartValue AsWindows = new(StartsAs.AsWindows, null);

    private StartValue(StartsAs sort, string? value)
    {
        Sort = sort;
        Value = value;
    }

    public StartsAs Sort { get; }

    public string? Value { get; }

    /// <summary>The value in words, for the page.</summary>
    public string Words => Value ?? TablePage.Words(Sort);

    public static StartValue Option(string id) => new(StartsAs.Option, id);

    public static StartValue Text(string text) => new(StartsAs.Text, text);

    public static StartValue Folder(string path) => new(StartsAs.Folder, path);

    public static StartValue Number(int number) => new(StartsAs.Number, number.ToString(CultureInfo.InvariantCulture));

    /// <summary>Whether a value of this sort is one of a kind of value.</summary>
    public bool Fits(ValueKind kind) => kind switch
    {
        ValueKind.YesNo => Sort is StartsAs.On or StartsAs.Off,
        ValueKind.Choice => Sort is StartsAs.Option or StartsAs.None,
        ValueKind.Duration => Sort is StartsAs.Option,
        ValueKind.Choices => Sort is StartsAs.All or StartsAs.None,
        ValueKind.Number => Sort is StartsAs.Number or StartsAs.AsWindows,
        ValueKind.Text => Sort is StartsAs.Text,
        ValueKind.Words => Sort is StartsAs.None,
        ValueKind.Path => Sort is StartsAs.Folder,
        ValueKind.Look => Sort is StartsAs.AsWindows,
        _ => false,
    };
}

/// <summary>An app in which a setting starts on a value of its own.</summary>
public sealed record StartIn(AppId App, StartValue First);

/// <summary>
/// One setting. <paramref name="Name"/> is its name in the file of settings; <paramref name="Apps"/> the apps it is of,
/// empty for all of them; <paramref name="Options"/> the ids of what can be chosen, empty where the kind has none or
/// where they are the user's own things (their conversations, their lists); <paramref name="HandsAlone"/> marks one that
/// is the user's hands' alone for good, since it grants something, names a program or is a protected app's;
/// <paramref name="HelpAsksUnder"/> the permission under which axHelp may ask for a change, null where it may not: it
/// asks for what a program may ask for, and beside that for Start with Windows alone. Its words and its sentence are
/// rows of the tables of words.
/// </summary>
public sealed record SettingRow(
    SettingId Id,
    string Name,
    IReadOnlyList<AppId> Apps,
    Inherits Inherits,
    ValueKind Kind,
    StartValue First,
    ProgramMay Program,
    bool HandsAlone,
    IReadOnlyList<string>? Options = null,
    IReadOnlyList<StartIn>? FirstIn = null,
    PermissionId? HelpAsksUnder = null)
{
    public IReadOnlyList<string> Options { get; init; } = Options ?? [];

    public IReadOnlyList<StartIn> FirstIn { get; init; } = FirstIn ?? [];

    /// <summary>
    /// Whether the menu of every window turns it off, beside axSettings: the two switches, and turning one on again is in
    /// axSettings alone (the maintainer, 2026-12-31).
    /// </summary>
    public bool OffInEveryWindowsMenu => Inherits == Inherits.Switch;
}
