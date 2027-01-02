namespace AxKit.Core.Contracts;

/// <summary>The numbers of release 6: limits, waiting times and sizes, each by what it is.</summary>
public enum NumberId
{
    // Every window.
    RecentFilesKept,
    RecentListLockSeconds,
    CopiedWords,
    CopiedCharacters,
    QuestionWordCharacters,
    NamedFileCharacters,
    LargestTextFileMegabytes,
    ResentKeySeconds,
    ResentKeyMarginMilliseconds,

    // The pieces.
    QuickRunMilliseconds,
    KeyWaitedMilliseconds,
    PrefixGapSeconds,
    RowOutlineShare,
    JumpsKept,
    UndoRunPauseSeconds,
    UndoCharacters,
    SelectionInFieldCharacters,

    // The event door and the sounds.
    SpeechGapMilliseconds,
    CutWordsAgainMilliseconds,
    NewWindowInFrontSeconds,
    NewWindowStillFocusSeconds,
    NewWindowWaitSeconds,
    WordsBeforeFrontKept,
    FocusLookSeconds,
    UserSoundSeconds,
    UserSoundMegabytes,
    ChordThings,
    ChordTones,
    ChordPeakFirst,
    ChordPeakLast,
    ChordSeconds,
    ChordKinds,
    ChordPauseSeconds,

    // Starting, and the hotkey service.
    StartWaitsForWindowSeconds,
    StartWaitsForAnswerSeconds,
    EndedCopySeconds,
    SignInStartSeconds,
    SelectionWaitSeconds,

    // The settings, the logs, what was agreed to.
    SettingsOpenTries,
    SettingsOpenPauseMilliseconds,
    SettingsSaveSeconds,
    AgreementsKept,
    EventLogMegabytes,
    LogLockMilliseconds,
    DiagnosticsLines,

    // Programs that reach axKit.
    AnnouncementsKept,
    RowsInOneRead,
    CharactersInOneRead,
    OutcomeListenSeconds,
    OutcomeQuietSeconds,
    TakenUpSeconds,
    RequestSeconds,
    ConnectorReadSeconds,
    ConnectorWaitSeconds,
    ClientSendSeconds,
    PipeRetryPauseSeconds,
    PipeFailuresInARow,
    AskerNameCharacters,
    AskedTextInFirstLine,
    DraftedReportCharacters,
    CommandNamesOffered,

    // One app's.
    ServerStopSeconds,
    ClaudeQuestionHours,
    ModelRoomForReply,
    ClipboardTextsKept,
    InstallerMinutes,
    UpdateMinutes,
    UpdateCheckAgainSeconds,
    ReportLogLines,
    ReportTitleCharacters,
    ReportActionsKept,
    ReportGapSeconds,
    ReportSendSeconds,
    ApprovalPassphraseCharacters,
    ApprovalKeyBits,
    ApprovalKeyRounds,
    ApprovalSaltBytes,
    ApprovalFingerprintDigits,
    TextSampleKilobytes,
    ReadableRunsMegabytes,
    PictureTextSeconds,
    ZipEntriesListed,
    SentCommandsKept,
    ShellSecretBits,
}

/// <summary>What a number counts or measures.</summary>
public enum Unit
{
    Milliseconds,
    Seconds,
    Minutes,
    Hours,
    Bits,
    Bytes,
    Kilobytes,
    Megabytes,
    Characters,
    Words,
    Lines,
    Rows,

    /// <summary>The repeated steps that make a key of a passphrase.</summary>
    Rounds,
    Tones,

    /// <summary>A count of what the row's own sentence names.</summary>
    Things,

    /// <summary>A part of one, as every share.</summary>
    ShareOfFullLoudness,
    ShareOfTheModelsRoom,
    ShareOfTheRowsHeight,
}

/// <summary>Who chose a number.</summary>
public enum ChosenBy
{
    /// <summary>The maintainer said it, or said yes to it.</summary>
    Maintainer,

    /// <summary>The assistant, mostly from the program before release 6. A later word of the maintainer wins.</summary>
    Assistant,
}

/// <summary>What a number can be of that is neither an app nor a row of <see cref="PieceTable"/>.</summary>
public enum SharedPart
{
    EveryWindow,

    /// <summary>The one way to a sound and to the screen reader.</summary>
    EventDoor,

    /// <summary>The start of an app, and what a second start hands over.</summary>
    Starting,

    /// <summary>The process that holds the keys of every program.</summary>
    HotkeyService,
    SettingsStore,
    Logs,

    /// <summary>axKit Tools: the windows' pipes to programs, and the connector.</summary>
    Tools,
}

/// <summary>What a number is of: one app, one piece or one shared part, never two of them.</summary>
public sealed record NumberOf
{
    public NumberOf(AppId app) => App = app;

    public NumberOf(PieceId piece) => Piece = piece;

    public NumberOf(SharedPart part) => Part = part;

    public AppId? App { get; }

    public PieceId? Piece { get; }

    public SharedPart? Part { get; }

    /// <summary>Its name, for the page.</summary>
    public string Words =>
        App is { } app ? AppTable.Of(app).Name
        : Piece is { } piece ? PieceTable.Of(piece).Name
        : TablePage.Words(Part!.Value);
}

/// <summary>
/// One number. <paramref name="Bounds"/> is one sentence: what it limits, and what happens there. <paramref name="ChangedBy"/>
/// is the setting that changes it, null where none does; a number that a setting starts on stands in the setting's row alone.
/// </summary>
public sealed record NumberRow(
    NumberId Id,
    decimal Number,
    Unit Unit,
    NumberOf Of,
    ChosenBy By,
    string Bounds,
    SettingId? ChangedBy = null);

/// <summary>
/// The contract table of the numbers (src/AxKit.Core/notes/contracts.md): the limits, waiting times and sizes release 6
/// keeps. Code and pages name a row and never repeat its number. What was measured, and why a number is what it is where
/// that was found by measuring, stands in spec/measurement-results.json. A number the maintainer chose changes only at
/// their yes.
/// </summary>
public static class NumberTable
{
    /// <summary>Every number once, in the order of <see cref="NumberId"/>.</summary>
    public static IReadOnlyList<NumberRow> Rows { get; } =
    [
        // ---- Every window ----
        new(NumberId.RecentFilesKept, 10m, Unit.Things, new(SharedPart.EveryWindow), ChosenBy.Maintainer,
            "The most a recent list holds: the files opened or saved under a name, and what a window held as it closed, each once and the newest first."),
        new(NumberId.RecentListLockSeconds, 0.5m, Unit.Seconds, new(SharedPart.EveryWindow), ChosenBy.Assistant,
            "The longest a closing window waits for its turn at the recent list, which several windows write; after it the window writes nothing, logs that and closes."),
        new(NumberId.CopiedWords, 4m, Unit.Words, new(SharedPart.EveryWindow), ChosenBy.Assistant,
            "The most words said of a text that was copied or cut, the first ones, before how many more there are."),
        new(NumberId.CopiedCharacters, 60m, Unit.Characters, new(SharedPart.EveryWindow), ChosenBy.Assistant,
            "The most characters said of a text that was copied or cut, so that a long address or token is never read out whole."),
        new(NumberId.QuestionWordCharacters, 100m, Unit.Characters, new(SharedPart.EveryWindow), ChosenBy.Assistant,
            "The longest word said before a question (SettingId.QuestionWord); the rest is cut, and that is said."),
        new(NumberId.NamedFileCharacters, 120m, Unit.Characters, new(SharedPart.EveryWindow), ChosenBy.Assistant,
            "The longest name axKit gives a file after the user's words, never cut inside a character of two units."),
        new(NumberId.LargestTextFileMegabytes, 32m, Unit.Megabytes, new(PieceId.EditorWindow), ChosenBy.Maintainer,
            "The largest text a window of this type opens; a larger one is refused with its exact size."),
        new(NumberId.ResentKeySeconds, 1m, Unit.Seconds, new(SharedPart.EveryWindow), ChosenBy.Assistant,
            "The time within which the same Enter, Backspace or Delete in a text, with no other key between, is the repeat of a held key and does nothing."),
        new(NumberId.ResentKeyMarginMilliseconds, 100m, Unit.Milliseconds, new(SharedPart.EveryWindow), ChosenBy.Assistant,
            "What is added to Windows' own repeat delay, which counts in place of ResentKeySeconds where the two together are longer."),

        // ---- The pieces ----
        new(NumberId.QuickRunMilliseconds, 200m, Unit.Milliseconds, new(PieceId.List), ChosenBy.Assistant,
            "The longest gap between two keys of one quick run, and the quiet after which the run is over and the row the list rests on is said."),
        new(NumberId.KeyWaitedMilliseconds, 50m, Unit.Milliseconds, new(PieceId.List), ChosenBy.Assistant,
            "The age of a key's message above which the key waited for the window, so that the list says its row itself: the 30 ms between a held arrow's repeats and one tick of Windows' clock, rounded up."),
        new(NumberId.PrefixGapSeconds, 1m, Unit.Seconds, new(PieceId.List), ChosenBy.Assistant,
            "The longest gap between two letters that are looked for together in a list."),
        new(NumberId.RowOutlineShare, 0.125m, Unit.ShareOfTheRowsHeight, new(PieceId.List), ChosenBy.Assistant,
            "The thickness of the outline on the row where the focus will land, while the keyboard is elsewhere."),
        new(NumberId.JumpsKept, 100m, Unit.Lines, new(PieceId.ReadOnlyText), ChosenBy.Maintainer,
            "The most lines jumped from that Backspace can step back through."),
        new(NumberId.UndoRunPauseSeconds, 1m, Unit.Seconds, new(PieceId.SeveralLines), ChosenBy.Maintainer,
            "The pause that ends a run of typing or of deleting, which one Undo takes back."),
        new(NumberId.UndoCharacters, 4_000_000m, Unit.Characters, new(PieceId.SeveralLines), ChosenBy.Assistant,
            "The most changed text the undo of an editor holds, the oldest step going first; a window of items keeps every step until it closes, since under a limit a program's steps would push the user's own out of reach."),
        new(NumberId.SelectionInFieldCharacters, 200m, Unit.Characters, new(PieceId.FieldWithList), ChosenBy.Assistant,
            "The most of a selected text that is brought into the field: its first line that holds anything, white space as single spaces, control and format characters taken out, cut between whole characters."),

        // ---- The event door and the sounds ----
        new(NumberId.SpeechGapMilliseconds, 300m, Unit.Milliseconds, new(SharedPart.EventDoor), ChosenBy.Assistant,
            "The time between two announcements that wait; what comes closer together is joined into one."),
        new(NumberId.CutWordsAgainMilliseconds, 250m, Unit.Milliseconds, new(SharedPart.EventDoor), ChosenBy.Assistant,
            "The wait after the last repeat of a held Enter before what it cut off is said again."),
        new(NumberId.NewWindowInFrontSeconds, 1m, Unit.Seconds, new(SharedPart.EventDoor), ChosenBy.Assistant,
            "How long a window must have been in front before its first words are said."),
        new(NumberId.NewWindowStillFocusSeconds, 0.7m, Unit.Seconds, new(SharedPart.EventDoor), ChosenBy.Assistant,
            "How long the focus must have stood still before the first words of a window that came to the front are said."),
        new(NumberId.NewWindowWaitSeconds, 3m, Unit.Seconds, new(SharedPart.EventDoor), ChosenBy.Assistant,
            "The longest the first words of a window that came to the front wait, whatever the focus does."),
        new(NumberId.WordsBeforeFrontKept, 4m, Unit.Things, new(SharedPart.EventDoor), ChosenBy.Assistant,
            "The most announcements kept, the newest ones, before a window was ever in front."),
        new(NumberId.FocusLookSeconds, 0.1m, Unit.Seconds, new(SharedPart.EventDoor), ChosenBy.Assistant,
            "The time between two looks at whether the focus stands still."),
        new(NumberId.UserSoundSeconds, 60m, Unit.Seconds, new(SharedPart.EventDoor), ChosenBy.Assistant,
            "The longest sound file of the user's own that is played; for a longer one, or one that is no WAV file of a common form, the built-in sound plays and the log says why."),
        new(NumberId.UserSoundMegabytes, 64m, Unit.Megabytes, new(SharedPart.EventDoor), ChosenBy.Assistant,
            "The largest sound file of the user's own, refused by its length before any of it is read."),
        new(NumberId.ChordThings, 5m, Unit.Things, new(AppId.Ai), ChosenBy.Maintainer,
            "The most things running in the background that the chord tells apart."),
        new(NumberId.ChordTones, 6m, Unit.Tones, new(AppId.Ai), ChosenBy.Maintainer,
            "The most tones of a chord: one thing plays two, and each further one adds a tone."),
        new(NumberId.ChordPeakFirst, 0.22m, Unit.ShareOfFullLoudness, new(AppId.Ai), ChosenBy.Maintainer,
            "The loudest point of the chord for one thing."),
        new(NumberId.ChordPeakLast, 0.30m, Unit.ShareOfFullLoudness, new(AppId.Ai), ChosenBy.Maintainer,
            "The loudest point, about, of the chord for the most things."),
        new(NumberId.ChordSeconds, 4.6m, Unit.Seconds, new(AppId.Ai), ChosenBy.Maintainer,
            "The length of a chord."),
        new(NumberId.ChordKinds, 4m, Unit.Things, new(AppId.Ai), ChosenBy.Maintainer,
            "The chords there are, of which the same one never plays twice running."),
        new(NumberId.ChordPauseSeconds, 2m, Unit.Seconds, new(AppId.Ai), ChosenBy.Maintainer,
            "The quiet after a chord before the next one."),

        // ---- Starting, and the hotkey service ----
        new(NumberId.StartWaitsForWindowSeconds, 3m, Unit.Seconds, new(SharedPart.Starting), ChosenBy.Assistant,
            "The longest a second start waits for the window of the copy that runs."),
        new(NumberId.StartWaitsForAnswerSeconds, 5m, Unit.Seconds, new(SharedPart.Starting), ChosenBy.Assistant,
            "The longest a second start waits for that window's answer."),
        new(NumberId.EndedCopySeconds, 3m, Unit.Seconds, new(SharedPart.Starting), ChosenBy.Assistant,
            "The longest a start waits for a copy it ended to let go; after it the user is told that the app could not be ended and was not started again."),
        new(NumberId.SignInStartSeconds, 10m, Unit.Seconds, new(SharedPart.HotkeyService), ChosenBy.Assistant,
            "The longest a start at sign-in or after an update waits for the process before it, which may be ending; after it the start ends and holds no key."),
        new(NumberId.SelectionWaitSeconds, 1.5m, Unit.Seconds, new(SharedPart.HotkeyService), ChosenBy.Assistant,
            "The longest a hotkey waits for the selection of the program in front; after it the window opens with nothing taken."),

        // ---- The settings, the logs, what was agreed to ----
        new(NumberId.SettingsOpenTries, 3m, Unit.Things, new(SharedPart.SettingsStore), ChosenBy.Assistant,
            "The further tries at a settings file that another program holds, before it counts as unread and is never written over."),
        new(NumberId.SettingsOpenPauseMilliseconds, 100m, Unit.Milliseconds, new(SharedPart.SettingsStore), ChosenBy.Assistant,
            "The pause before each further try at a settings file."),
        new(NumberId.SettingsSaveSeconds, 2m, Unit.Seconds, new(SharedPart.SettingsStore), ChosenBy.Assistant,
            "The longest a save of a setting waits for another window's; after it the change lasts until the window closes, which is said once."),
        new(NumberId.AgreementsKept, 1000m, Unit.Things, new(SharedPart.SettingsStore), ChosenBy.Assistant,
            "The most agreements kept that are for one exact thing, such as a command line or a workflow as it stood, the oldest going first; one for a program or a folder is never counted nor pushed out."),
        new(NumberId.EventLogMegabytes, 1m, Unit.Megabytes, new(SharedPart.Logs), ChosenBy.Assistant,
            "The size at which the log of events becomes the one older file, in place of the one before."),
        new(NumberId.LogLockMilliseconds, 500m, Unit.Milliseconds, new(SharedPart.Logs), ChosenBy.Assistant,
            "The longest a line waits for its turn at the log of axKit Tools; after it the line goes to the app's own log and the call goes on, and a turn whose holder ended is taken."),
        new(NumberId.DiagnosticsLines, 200m, Unit.Lines, new(SharedPart.Logs), ChosenBy.Assistant,
            "The lines of the log that Copy diagnostics takes, the last ones, redacted and none from a window of a protected app."),

        // ---- Programs that reach axKit ----
        new(NumberId.AnnouncementsKept, 50m, Unit.Things, new(SharedPart.Tools), ChosenBy.Assistant,
            "The most of what a window said that is kept for a program to read, from the first call answered while the access is on."),
        new(NumberId.RowsInOneRead, 5000m, Unit.Rows, new(SharedPart.Tools), ChosenBy.Assistant,
            "The most rows of a list that one read gives, with the whole count beside them."),
        new(NumberId.CharactersInOneRead, 1_000_000m, Unit.Characters, new(SharedPart.Tools), ChosenBy.Assistant,
            "The most of a text that one read gives, with a mark that it was cut."),
        new(NumberId.OutcomeListenSeconds, 2.5m, Unit.Seconds, new(SharedPart.Tools), ChosenBy.Assistant,
            "The longest the answer to a command listens for what the window says."),
        new(NumberId.OutcomeQuietSeconds, 0.7m, Unit.Seconds, new(SharedPart.Tools), ChosenBy.Assistant,
            "The quiet after which the answer to a command stops listening."),
        new(NumberId.TakenUpSeconds, 10m, Unit.Seconds, new(SharedPart.Tools), ChosenBy.Assistant,
            "The longest a request waits for the window to take it up; after it the request is given up and never carried out later, and the answer says that nothing was done."),
        new(NumberId.RequestSeconds, 20m, Unit.Seconds, new(SharedPart.Tools), ChosenBy.Assistant,
            "The longest a request to an app may take in all, but for one that waits on the user's answer; one taken up and not finished by then is answered as not known, never as not done."),
        new(NumberId.ConnectorReadSeconds, 10m, Unit.Seconds, new(SharedPart.Tools), ChosenBy.Assistant,
            "The longest the connector waits for a read; a request that went and has no answer by then is not known, and only of one that never went does the connector say that nothing was done."),
        new(NumberId.ConnectorWaitSeconds, 25m, Unit.Seconds, new(SharedPart.Tools), ChosenBy.Assistant,
            "The longest the connector waits for a run or for the start of an app, longer than a window may take, so that nothing is started twice."),
        new(NumberId.ClientSendSeconds, 2m, Unit.Seconds, new(SharedPart.Tools), ChosenBy.Assistant,
            "The time a client has to send its request once it is connected, so that one that sends nothing cannot hold the window's pipe."),
        new(NumberId.PipeRetryPauseSeconds, 2m, Unit.Seconds, new(SharedPart.Tools), ChosenBy.Assistant,
            "The longest of the growing pauses before a window's pipe to programs is made again after a fault."),
        new(NumberId.PipeFailuresInARow, 20m, Unit.Things, new(SharedPart.Tools), ChosenBy.Assistant,
            "The most failures in a row of a window's pipe; after one more the window serves no pipe, and goes on itself."),
        new(NumberId.AskerNameCharacters, 40m, Unit.Characters, new(SharedPart.Tools), ChosenBy.Assistant,
            "The most that is said of the name of the program that asks."),
        new(NumberId.AskedTextInFirstLine, 200m, Unit.Characters, new(SharedPart.Tools), ChosenBy.Assistant,
            "The most of a run's text, or of what a command would act on, in the first line of its question, which then says how much more there is; the text to read gives all of it."),
        new(NumberId.DraftedReportCharacters, 4000m, Unit.Characters, new(SharedPart.Tools), ChosenBy.Assistant,
            "The longest report a program may draft, judged by the window that shows the form and not by the connector alone."),
        new(NumberId.CommandNamesOffered, 5m, Unit.Things, new(SharedPart.Tools), ChosenBy.Assistant,
            "The most commands a refusal names whose name is like the one that was asked for and is not there."),

        // ---- One app's ----
        new(NumberId.ServerStopSeconds, 2m, Unit.Seconds, new(AppId.Ai), ChosenBy.Maintainer,
            "The time a server has to end by itself once its input is closed, before it is ended with everything it started."),
        new(NumberId.ClaudeQuestionHours, 28m, Unit.Hours, new(AppId.Ai), ChosenBy.Maintainer,
            "How long, about, a permission question of Claude Code waits for the user, by a setting of Claude Code's own."),
        new(NumberId.ModelRoomForReply, 0.25m, Unit.ShareOfTheModelsRoom, new(AppId.Ai), ChosenBy.Maintainer,
            "What stays free for the reply when a conversation is sent without its oldest exchanges."),
        new(NumberId.ClipboardTextsKept, 200m, Unit.Things, new(AppId.Clipboard), ChosenBy.Maintainer,
            "The most copied texts the history holds."),
        new(NumberId.InstallerMinutes, 15m, Unit.Minutes, new(AppId.Network), ChosenBy.Assistant,
            "The longest axKit waits for an outside program's installer, which is never ended; no second install starts before it has ended."),
        new(NumberId.UpdateMinutes, 10m, Unit.Minutes, new(AppId.Network), ChosenBy.Assistant,
            "The longest an update of axKit may take before it counts as failed, and the version that runs stays."),
        new(NumberId.UpdateCheckAgainSeconds, 2m, Unit.Seconds, new(AppId.Network), ChosenBy.Assistant,
            "The pause before the one further try of a check for updates that reached nothing."),
        new(NumberId.ReportLogLines, 20m, Unit.Lines, new(AppId.Network), ChosenBy.Assistant,
            "The most lines of the log in a report, which in its plain form are the errors of the last day alone."),
        new(NumberId.ReportTitleCharacters, 80m, Unit.Characters, new(AppId.Network), ChosenBy.Assistant,
            "The longest title of a report, which is the first line of its words."),
        new(NumberId.ReportActionsKept, 20m, Unit.Things, new(AppId.Network), ChosenBy.Assistant,
            "The last actions a window remembers for a report, each with its time."),
        new(NumberId.ReportGapSeconds, 30m, Unit.Seconds, new(AppId.Network), ChosenBy.Assistant,
            "The shortest time between two reports of one installation, so that a stuck key cannot send many."),
        new(NumberId.ReportSendSeconds, 10m, Unit.Seconds, new(AppId.Network), ChosenBy.Assistant,
            "The longest one send of a report may take."),
        new(NumberId.ApprovalPassphraseCharacters, 12m, Unit.Characters, new(AppId.List), ChosenBy.Assistant,
            "The shortest passphrase for approving outside reports, typed twice as it is made."),
        new(NumberId.ApprovalKeyBits, 3072m, Unit.Bits, new(AppId.List), ChosenBy.Assistant,
            "The length of the RSA key that signs an approval."),
        new(NumberId.ApprovalKeyRounds, 600_000m, Unit.Rounds, new(AppId.List), ChosenBy.Assistant,
            "The rounds of PBKDF2 with SHA-256 that make a key of the passphrase, which seals the private half by AES-GCM with the public half as its associated data."),
        new(NumberId.ApprovalSaltBytes, 16m, Unit.Bytes, new(AppId.List), ChosenBy.Assistant,
            "The length of the random salt of those rounds."),
        new(NumberId.ApprovalFingerprintDigits, 16m, Unit.Characters, new(AppId.List), ChosenBy.Assistant,
            "The hex digits said of the approval key, the first of the SHA-256 of its modulus and exponent, in groups of four."),
        new(NumberId.TextSampleKilobytes, 8m, Unit.Kilobytes, new(AppId.Read), ChosenBy.Assistant,
            "How much of a file of no known kind is looked at to tell whether it is text, which has no zero byte and few control characters."),
        new(NumberId.ReadableRunsMegabytes, 32m, Unit.Megabytes, new(AppId.Read), ChosenBy.Maintainer,
            "How much of an unknown or damaged file is searched for the readable text inside it."),
        new(NumberId.PictureTextSeconds, 30m, Unit.Seconds, new(AppId.Read), ChosenBy.Maintainer,
            "The longest the text of a picture is waited for, in axHelp too; after it the page stays as it is."),
        new(NumberId.ZipEntriesListed, 1000m, Unit.Lines, new(AppId.Read), ChosenBy.Maintainer,
            "The most entries shown of a zip, before one line that says how many more there are."),
        new(NumberId.SentCommandsKept, 50m, Unit.Things, new(AppId.Terminal), ChosenBy.Maintainer,
            "The most commands sent that a window remembers, each once and the newest first, in memory alone."),
        new(NumberId.ShellSecretBits, 128m, Unit.Bits, new(AppId.Terminal), ChosenBy.Assistant,
            "The length of the random secret, new at each start of a shell, by which the window knows the shell's own marks."),
    ];

    /// <summary>The row of a number.</summary>
    public static NumberRow Of(NumberId id) => Rows[(int)id];

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The numbers of release 6",
        ["Number of", "Number", "Unit", "App or piece", "What it bounds", "Chosen by", "Changed by"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            TablePage.Words(row.Id),
            row.Number.ToString(System.Globalization.CultureInfo.InvariantCulture),
            TablePage.Words(row.Unit),
            row.Of.Words,
            row.Bounds,
            TablePage.Words(row.By),
            row.ChangedBy is { } setting ? SettingTable.Of(setting).Name : "-",
        ]));
}
