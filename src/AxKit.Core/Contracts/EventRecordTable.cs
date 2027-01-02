namespace AxKit.Core.Contracts;

/// <summary>What one event carries, and the marks the door sets on it.</summary>
public enum RecordField
{
    Format,
    Count,
    Time,
    Moment,
    App,
    Window,
    Kind,
    Group,
    Path,
    Consent,
    Source,
    Asker,
    Sound,
    SoundState,
    Words,
    Interrupt,
    Manner,
    From,
    NeverLeaves,
    RecordedAs,
    Lines,
    ProtectedApp,
    WithheldNow,
    PutAway,
    ReadableNow,
    RecordsWords,

    // The marks: the door works them out of the fields, and nothing behind it works one out again.
    Ai,
    Privacy,
    ProgramsMayRead,
    ReportKeeps,
    Withheld,
}

/// <summary>When an event has a field.</summary>
public enum PresentWhen
{
    Always,

    /// <summary>Wherever there is something to say of it.</summary>
    WhereThereIsOne,
    WithWords,

    /// <summary>With a sound that lasts, and as a window opens.</summary>
    WithALastingSound,

    /// <summary>On the view made for a reader outside the window, and on that alone.</summary>
    OnAnOutsideView,
}

/// <summary>One field. <paramref name="Outside"/>: a view for a program outside axKit has a place for it.</summary>
public sealed record RecordFieldRow(RecordField Id, PresentWhen When, string Holds, bool Outside, bool Confirmed = false);

/// <summary>What produced an event, one step of its path: the path is one or more, in order.</summary>
public enum PathStep
{
    Hands,
    Fixed,
    Rule,
    Retrieval,
    ModelLocal,
    ModelCloud,
    Program,
    Door,
    Workflow,
    Windows,

    /// <summary>No step: the place has not said.</summary>
    Unsorted,
}

/// <summary>One step. <paramref name="AsAnAis"/>: words it wrote are marked as an AI's, since one wrote them or may have.</summary>
public sealed record PathStepRow(PathStep Id, string Meaning, bool AsAnAis, bool Confirmed = false);

/// <summary>What of the user's covers what was done.</summary>
public enum ConsentKind
{
    Own,
    Asked,
    Session,
    Stored,
    Lock,
    Password,
    None,

    /// <summary>The place has not said.</summary>
    Unsorted,
}

/// <summary>One consent. <paramref name="MayLeave"/>: an event that carries it may go to a program the user named for events.</summary>
public sealed record ConsentRow(ConsentKind Id, string Meaning, bool MayLeave, bool Confirmed = false);

/// <summary>How private an event is, the strictest first.</summary>
public enum EventPrivacy
{
    /// <summary>A protected app's.</summary>
    Protected,

    /// <summary>Its words never leave the window, or something withheld is open in it.</summary>
    Private,
    Plain,
}

/// <summary>What the last actions of a report may keep of an event.</summary>
public enum ReportKeeps
{
    Words,

    /// <summary>The shorter words in their place (<see cref="RecordField.RecordedAs"/>).</summary>
    Recorded,
    Nothing,
}

/// <summary>The marks of one event that say who may be given it, as the door set them; no reader works one out again.</summary>
public sealed record EventMarks(EventPrivacy Privacy, bool ProgramsMayRead, ReportKeeps ReportKeeps);

/// <summary>Who is given an event, a closed list.</summary>
public enum RecordReader
{
    /// <summary>axKit's own, which plays the sound and has the words said.</summary>
    Handler,

    /// <summary>A program that reads what an open window said, through axKit's connector.</summary>
    ReadingProgram,

    /// <summary>The last actions in a report the user sends.</summary>
    Report,

    /// <summary>A program on this computer the user named for events, by rules of their own.</summary>
    Route,
}

/// <summary>
/// One reader. <paramref name="InThisRelease"/> is false for what is built after release 6, and until then it is given
/// nothing. <paramref name="OnlyWhatProgramsMayRead"/>: it is given nothing without the mark that programs may read it.
/// </summary>
public sealed record RecordReaderRow(
    RecordReader Id,
    string Given,
    bool InThisRelease,
    EventPrivacy StrictestGiven,
    bool UnsortedToo,
    bool OnlyWhatProgramsMayRead,
    bool Confirmed = false);

/// <summary>
/// What one event holds, what produced it, where it may go, and which consent lets it leave its window. Copies of the
/// design in docs/axKit/events.md, sections 11, 12 and 14, none confirmed (the maintainer, 2027-01-01). Ten steps and
/// eight consents, both lists closed (the maintainer, 2026-12-25). Which kinds there are, and what a program hears of
/// each, stand in <see cref="EventTable"/>.
/// </summary>
public static class EventRecordTable
{
    /// <summary>What no event holds, whoever reads it, so that no filter has to find it.</summary>
    public static readonly IReadOnlyList<string> NeverHeld =
    [
        "a word of an outside program's protocol",
        "a secret, or one character of it",
        "a path, a title or a name beyond what its words say",
        "the content of a field",
        "a picture",
        "a key the user pressed",
    ];

    public static readonly IReadOnlyList<RecordFieldRow> Fields =
    [
        new(RecordField.Format, PresentWhen.Always, "The number of the format, 1. A new field does not change it, a changed meaning does.", Outside: true),
        new(RecordField.Count, PresentWhen.Always, "A count of this process's events, from 1.", Outside: true),
        new(RecordField.Time, PresentWhen.Always, "When it was raised, in the world's time, with milliseconds.", Outside: true),
        new(RecordField.Moment, PresentWhen.Always, "The turn of the window's thread: a sound and the words that belong to it have the same.", Outside: true),
        new(RecordField.App, PresentWhen.Always, "The app.", Outside: true),
        new(RecordField.Window, PresentWhen.WhereThereIsOne, "The window that raised it; none before its window exists.", Outside: true),
        new(RecordField.Kind, PresentWhen.Always, "The kind, a row of EventTable.", Outside: true),
        new(RecordField.Group, PresentWhen.Always, "The group of its kind.", Outside: true),
        new(RecordField.Path, PresentWhen.Always, "What produced it: the steps from what started it to the event, in order.", Outside: true),
        new(RecordField.Consent, PresentWhen.Always, "What of the user's covers it.", Outside: true),
        new(RecordField.Source, PresentWhen.WhereThereIsOne, "What started it, read off the first step of the path and never raised apart; none while the path is not sorted.", Outside: true),
        new(RecordField.Asker, PresentWhen.WhereThereIsOne, "For what a request from outside caused: the door it came by, never the name it gave.", Outside: true),
        new(RecordField.Sound, PresentWhen.WhereThereIsOne, "The sound, a row of SoundTable, whether or not its setting is on.", Outside: true),
        new(RecordField.SoundState, PresentWhen.WithALastingSound, "Its start or its stop; which chord and how many things run; the type of the window that opens.", Outside: true),
        new(RecordField.Words, PresentWhen.WhereThereIsOne, "The words, as the place wrote them.", Outside: true),
        new(RecordField.Interrupt, PresentWhen.WithWords, "Whether the words cut off what is being said.", Outside: true),
        new(RecordField.Manner, PresentWhen.WithWords, "How they are said: in the window's turn, ahead of what comes next, at once on a control, or from behind.", Outside: true),
        new(RecordField.From, PresentWhen.WithWords, "Who wrote the words: one step of the same list.", Outside: true),
        new(RecordField.NeverLeaves, PresentWhen.WhereThereIsOne, "That the words never leave the window, whatever is on.", Outside: false),
        new(RecordField.RecordedAs, PresentWhen.WhereThereIsOne, "The shorter words the last actions keep in their place.", Outside: false),
        new(RecordField.Lines, PresentWhen.WhereThereIsOne, "For a reply that is spoken, the lines of the conversation it is.", Outside: false),
        new(RecordField.ProtectedApp, PresentWhen.Always, "Whether the window's app is a protected app.", Outside: false),
        new(RecordField.WithheldNow, PresentWhen.Always, "Whether something no program may read is open in the window.", Outside: false),
        new(RecordField.PutAway, PresentWhen.Always, "Whether the window is hidden, so that a reader can keep silent for it.", Outside: true),
        new(RecordField.ReadableNow, PresentWhen.Always, "Whether programs may read the window now.", Outside: false),
        new(RecordField.RecordsWords, PresentWhen.Always, "Whether the window keeps its words for a report.", Outside: false),

        new(RecordField.Ai, PresentWhen.Always, "That an AI wrote the words or asked for the act, or may have. Nothing goes out without it.", Outside: true),
        new(RecordField.Privacy, PresentWhen.Always, "Protected, private or plain.", Outside: true),
        new(RecordField.ProgramsMayRead, PresentWhen.Always, "Whether a program that reads what the window said is handed the words.", Outside: false),
        new(RecordField.ReportKeeps, PresentWhen.Always, "What a report may keep of it: the words, the shorter ones, or nothing.", Outside: false),
        new(RecordField.Withheld, PresentWhen.OnAnOutsideView, "That words were said and were taken out of this view.", Outside: true),
    ];

    public static readonly IReadOnlyList<PathStepRow> Steps =
    [
        new(PathStep.Hands, "The user's own key, choice in a menu, or typed text.", AsAnAis: false),
        new(PathStep.Fixed, "axKit's own code and tables: a fixed sentence, a timer, a watch.", AsAnAis: false),
        new(PathStep.Rule, "A rule read a sentence into a command or an answer, with no model.", AsAnAis: false),
        new(PathStep.Retrieval, "Text found by a search of documents, which is the document's.", AsAnAis: false),
        new(PathStep.ModelLocal, "A language model on this computer, or on the local network the user named.", AsAnAis: true),
        new(PathStep.ModelCloud, "A language model reached over the network through a program.", AsAnAis: true),
        new(PathStep.Program, "A program under a window that is no AI, such as a shell.", AsAnAis: false),
        new(PathStep.Door, "A program at an outside door, whatever it calls itself: what stands behind it cannot be known.", AsAnAis: true),
        new(PathStep.Workflow, "A workflow's run.", AsAnAis: false),
        new(PathStep.Windows, "Windows, or another program's act that axKit watches.", AsAnAis: false),
        new(PathStep.Unsorted, "The place has not said. Inside axKit it counts as the user's hands, and it goes to no program named for events.", AsAnAis: false),
    ];

    public static readonly IReadOnlyList<ConsentRow> Consents =
    [
        new(ConsentKind.Own, "The user's own act, which needs none.", MayLeave: true),
        new(ConsentKind.Asked, "The user answered a question for this very act.", MayLeave: true),
        new(ConsentKind.Session, "An answer given for the session covers it.", MayLeave: true),
        new(ConsentKind.Stored, "A permission that is kept covers it.", MayLeave: true),
        new(ConsentKind.Lock, "What the user agreed to as they locked a workflow covers it.", MayLeave: true),

        // The read is axHelp's, a protected app, so nothing of it leaves whatever this said.
        new(ConsentKind.Password, "The master password, typed in axHelp, covers a read of an unlocked database there.", MayLeave: false),
        new(ConsentKind.None, "Nothing was asked and nothing covers it: what a program does by itself.", MayLeave: true),
        new(ConsentKind.Unsorted, "The place has not said.", MayLeave: false),
    ];

    public static readonly IReadOnlyList<RecordReaderRow> Readers =
    [
        new(RecordReader.Handler, "The whole event, first and at once.", InThisRelease: true, StrictestGiven: EventPrivacy.Protected, UnsortedToo: true, OnlyWhatProgramsMayRead: false),
        new(RecordReader.ReadingProgram, "What the window said, while the window lets programs read it; of a kind, no more than EventTable says.", InThisRelease: true, StrictestGiven: EventPrivacy.Plain, UnsortedToo: true, OnlyWhatProgramsMayRead: true),
        new(RecordReader.Report, "The last actions, as the mark of the event says: its shorter words where it has them, else its words; nothing of a private event, of a protected app's, or from a window that keeps none.", InThisRelease: true, StrictestGiven: EventPrivacy.Plain, UnsortedToo: true, OnlyWhatProgramsMayRead: false),
        new(RecordReader.Route, "What the user's rules name of it and nothing else; of a private event its kind and its sound, and that words were taken out.", InThisRelease: false, StrictestGiven: EventPrivacy.Private, UnsortedToo: false, OnlyWhatProgramsMayRead: false),
    ];

    public static RecordFieldRow Of(RecordField id) => Fields[(int)id];

    public static PathStepRow Of(PathStep id) => Steps[(int)id];

    public static ConsentRow Of(ConsentKind id) => Consents[(int)id];

    public static RecordReaderRow Of(RecordReader id) => Readers[(int)id];

    /// <summary>Whether an event is an AI's: a step of its path, or who wrote its words, is one judged so.</summary>
    public static bool IsAnAis(IEnumerable<PathStep> path, PathStep? from) =>
        path.Any(step => Of(step).AsAnAis) || (from is { } writer && Of(writer).AsAnAis);

    /// <summary>
    /// What a report may keep of an event, the one place that says it: nothing of one that is not plain nor from a window that
    /// does not keep its words, the shorter words wherever there are some, and else the words.
    /// </summary>
    public static ReportKeeps KeptInAReport(EventPrivacy privacy, bool recordsWords, bool hasRecordedAs) =>
        privacy != EventPrivacy.Plain || !recordsWords ? ReportKeeps.Nothing
        : hasRecordedAs ? ReportKeeps.Recorded
        : ReportKeeps.Words;

    /// <summary>
    /// Whether anything of an event may be given to a reader: nothing to one that is not built yet, nothing of an event
    /// more private than it is given, to a program that reads what a window said nothing without the mark that programs may
    /// read it, to a report nothing where its mark says so, and to a program named for events nothing whose path or consent
    /// is not said.
    /// </summary>
    public static bool MayReach(RecordReaderRow reader, EventMarks marks, IReadOnlyList<PathStep> path, ConsentKind consent) =>
        reader.InThisRelease
        && marks.Privacy >= reader.StrictestGiven
        && (marks.ProgramsMayRead || !reader.OnlyWhatProgramsMayRead)
        && (reader.Id != RecordReader.Report || marks.ReportKeeps != ReportKeeps.Nothing)
        && (reader.UnsortedToo || (!path.Contains(PathStep.Unsorted) && Of(consent).MayLeave));

    /// <summary>The fields as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "What one event carries",
        ["Field", "When", "What it holds", "In a view for a program outside", "Confirmed"],
        Fields.Select(row => (IReadOnlyList<string>)[TablePage.Words(row.Id), TablePage.Words(row.When), row.Holds, YesNo(row.Outside), YesNo(row.Confirmed)]))
        + "\nNo event holds " + string.Join("; ", NeverHeld) + ".\n";

    /// <summary>What produced an event, as a page of Markdown.</summary>
    public static string StepsPage() => TablePage.Of(
        "What produced an event",
        ["Step", "What it is", "Marked as an AI's", "Confirmed"],
        Steps.Select(row => (IReadOnlyList<string>)[TablePage.Words(row.Id), row.Meaning, YesNo(row.AsAnAis), YesNo(row.Confirmed)]));

    /// <summary>The consents as a page of Markdown.</summary>
    public static string ConsentsPage() => TablePage.Of(
        "The consents an event carries",
        ["Consent", "What it is", "It may leave the window", "Confirmed"],
        Consents.Select(row => (IReadOnlyList<string>)[TablePage.Words(row.Id), row.Meaning, YesNo(row.MayLeave), YesNo(row.Confirmed)]));

    /// <summary>Where an event may go, as a page of Markdown.</summary>
    public static string ReadersPage() => TablePage.Of(
        "Where an event may go",
        ["Reader", "What it is given", "In release 6", "The most private it is given", "One that is not sorted too", "Only what programs may read", "Confirmed"],
        Readers.Select(row => (IReadOnlyList<string>)
        [
            TablePage.Words(row.Id),
            row.Given,
            YesNo(row.InThisRelease),
            TablePage.Words(row.StrictestGiven),
            YesNo(row.UnsortedToo),
            YesNo(row.OnlyWhatProgramsMayRead),
            YesNo(row.Confirmed),
        ]));

    private static string YesNo(bool value) => value ? "yes" : "no";
}
