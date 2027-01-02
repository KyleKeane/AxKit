namespace AxKit.Core.Contracts;

/// <summary>What one step of a workflow can do. A step is exactly one of these, and what is none of them is no step.</summary>
public enum WorkflowStepId
{
    OpenAnAppOfAxKit,
    Wait,
    Check,
    Note,
    CloseItsOwnWindow,

    /// <summary>A command in a window of axKit, by its name.</summary>
    CommandInAWindow,

    /// <summary>The user gives a word or chooses a file as the run reaches the step. Never a secret: that step stops (<see cref="PermissionId.FlowSecret"/>).</summary>
    AskForAWordOrAFile,
    CallAUtility,

    /// <summary>It puts a text on the clipboard.</summary>
    CopyToTheClipboard,
    PlayASound,

    /// <summary>A command line that is the same at every run.</summary>
    CommandLine,

    /// <summary>A web address that is the same at every run.</summary>
    WebAddress,

    /// <summary>An event to a program on this computer, the sound engine first: a name of a fixed list, with numbers or choices.</summary>
    EventToAReceiver,

    /// <summary>A command line with a text filled in, whether it was selected, typed or came out of an earlier step.</summary>
    FilledCommandLine,

    /// <summary>A web address with a text filled in, from wherever it came.</summary>
    FilledWebAddress,

    /// <summary>A script that stands in a file outside the database.</summary>
    ScriptKeptElsewhere,

    /// <summary>It ends the screen reader and starts it again.</summary>
    StartTheScreenReaderAgain,
    EndTheScreenReader,
    EndAProcessOfAxKit,
    DeleteForGood,
}

/// <summary>How much a step asks. The maintainer's four levels (2027-01-01).</summary>
public enum StepLevel
{
    NeverAsks = 1,

    /// <summary>Asks once, and the yes is remembered until that step changes or the user takes it back.</summary>
    AsksOnce,

    /// <summary>Asks at every run, as the step is reached, shown whole in its last form and starting on a deny.</summary>
    AsksEveryTime,

    /// <summary>Asks at every run with a grave alert and its own gesture.</summary>
    AsksGravely,
}

/// <summary>Whether the signature of a workflow, "Accept the risks" in axWorkflow, lets a step run unasked.</summary>
public enum Signing
{
    /// <summary>The step asks nothing, so there is nothing to sign.</summary>
    NothingToSign,
    Covers,

    /// <summary>Only with an agreement of its own, with its own warning, given before the password.</summary>
    ByItsOwnAgreement,
    Never,
}

/// <summary>
/// One kind of step. <paramref name="Name"/> is its name as docs/axKit/apps-of-6/axWorkflow.md lists it;
/// <paramref name="Reason"/> says why it stands on its level, for a reader and never for the ear;
/// <paramref name="Permission"/> is the row of <see cref="PermissionTable"/> it is asked under, null where it asks nothing;
/// <paramref name="FilledIn"/> whether a text is put into it at the run; <paramref name="Built"/> false is the rule alone: no
/// workflow of release 6 can have such a step. <paramref name="UsersRunAlone"/>: its level is that of a run that is the
/// user's own; in any other it is asked every time, whatever is switched on.
/// </summary>
public sealed record WorkflowStepRow(
    WorkflowStepId Id,
    string Name,
    StepLevel Level,
    Signing Signing,
    PermissionId? Permission,
    string Reason,
    bool FilledIn = false,
    bool Built = true,
    bool UsersRunAlone = false);

/// <summary>Who started a run, as far as a signature counts. For the switches of a database axHelp's run is the user's (<see cref="RunStartedBy"/>); here it is not.</summary>
public enum SignedStart
{
    /// <summary>The user's own hands: in axWorkflow, in its search, in axOpen's place of the workflows.</summary>
    UsersHands,

    /// <summary>From axHelp: a workflow it named, or a row of its list.</summary>
    Help,
    AnAi,
    AProgram,
}

/// <summary>
/// Whether a signature counts in a run started so, and why. <paramref name="Run"/> is whose run it is for everything else, a
/// yes that is remembered among it; null is nobody's whose yes counts.
/// </summary>
public sealed record SignedStartRow(SignedStart Id, bool Counts, RunStartedBy? Run, string Reason);

/// <summary>
/// The signature of one workflow, kept in the encrypted file of its database. <paramref name="Steps"/> is the mark of every step
/// as it was signed; <paramref name="FilledInToo"/> whether the agreement for the steps with a text filled in was given.
/// </summary>
public sealed record WorkflowSignature(string Steps, bool FilledInToo = false);

/// <summary>
/// A run as its step is reached. <paramref name="Steps"/> is the mark of every step as it stands now;
/// <paramref name="InItsPlace"/> whether the database is the very one the workflow was signed in, on this computer, and not a
/// copy or one brought back from a backup; <paramref name="Remembered"/> whether the user's yes to this very step is kept;
/// <paramref name="AisRunsUnasked"/> whether the switch of that name is on for the database
/// (<see cref="WorkflowSwitchId.AisRunsUnasked"/>).
/// </summary>
public sealed record StepNow(
    string Steps, SignedStart StartedBy, bool InItsPlace, bool Remembered = false, WorkflowSignature? Signature = null, bool AisRunsUnasked = false);

/// <summary>
/// The steps of a workflow in four levels, and what a signature covers (src/AxKit.Core/notes/contracts.md). The question
/// stands at the step itself, never at the start of the run, and what was shown is what runs, letter for letter: nothing is
/// filled in, worked out or read again after the yes. On a no the run stops there and says which steps were done. A
/// signature has no time limit; the master password is typed at every signing. A row changes only at the maintainer's yes.
/// </summary>
public static class WorkflowStepTable
{
    public static readonly IReadOnlyList<WorkflowStepRow> Rows =
    [
        new(WorkflowStepId.OpenAnAppOfAxKit, "Open an app", StepLevel.NeverAsks, Signing.NothingToSign, null, "The app asks for what it does itself."),
        new(WorkflowStepId.Wait, "Wait", StepLevel.NeverAsks, Signing.NothingToSign, null, "It changes nothing."),
        new(WorkflowStepId.Check, "Check what was said", StepLevel.NeverAsks, Signing.NothingToSign, null, "It changes nothing."),
        new(WorkflowStepId.Note, "Note", StepLevel.NeverAsks, Signing.NothingToSign, null, "It changes nothing."),
        new(WorkflowStepId.CloseItsOwnWindow, "Close a window it opened", StepLevel.NeverAsks, Signing.NothingToSign, null, "The workflow opened the window."),
        // FlowOpenWindows and FlowLateTarget still ask for a window the user opened: this level is the step's own.
        new(WorkflowStepId.CommandInAWindow, "Do a command", StepLevel.NeverAsks, Signing.NothingToSign, null, "It stays inside that window's permissions, which ask for themselves."),
        // The level of these two is the assistant's (2027-01-01): no stricter one fits them.
        new(WorkflowStepId.AskForAWordOrAFile, "Ask for a word or a file", StepLevel.NeverAsks, Signing.NothingToSign, null, "The step is itself a question, and the user's own hands answer it. What a later step does with the answer is asked there."),
        new(WorkflowStepId.CallAUtility, "Call a utility", StepLevel.NeverAsks, Signing.NothingToSign, null, "A value in and a value out: it touches nothing outside."),
        // The user's own run copies without asking (the maintainer, 2026-12-31). Of a run of an AI's, a text on the clipboard
        // is asked every time, as its other copies are.
        new(WorkflowStepId.CopyToTheClipboard, "Put a text on the clipboard", StepLevel.NeverAsks, Signing.NothingToSign, PermissionId.Clipboard, "The user's own start of the run is the yes.", UsersRunAlone: true),
        new(WorkflowStepId.PlayASound, "Play a sound", StepLevel.NeverAsks, Signing.NothingToSign, null, "It changes nothing."),

        new(WorkflowStepId.CommandLine, "Run a command line", StepLevel.AsksOnce, Signing.Covers, PermissionId.FlowCommand, "It can do anything, and is the same line that was read and agreed to."),
        new(WorkflowStepId.WebAddress, "Open a web address", StepLevel.AsksOnce, Signing.Covers, PermissionId.FlowCommand, "It goes to the network, and is the same address that was read and agreed to."),
        // The sending comes after release 6, with the connection to the engine (ConnectionTable.LaterNames).
        new(WorkflowStepId.EventToAReceiver, "Send an event to a receiver", StepLevel.AsksOnce, Signing.Covers, null, "A name of a fixed list with numbers or choices, never free text, to one receiver on this computer.", Built: false),

        new(WorkflowStepId.FilledCommandLine, "Run a command line with a text filled in", StepLevel.AsksEveryTime, Signing.ByItsOwnAgreement, PermissionId.FlowFilledIn, "It can do anything, and the text in it can be anything.", FilledIn: true),
        new(WorkflowStepId.FilledWebAddress, "Open a web address with a text filled in", StepLevel.AsksEveryTime, Signing.ByItsOwnAgreement, PermissionId.FlowFilledIn, "An address can carry the text in it to whoever owns the site.", FilledIn: true),
        // No signature covers it (the assistant's reading): the file can change, and the signature would not end.
        new(WorkflowStepId.ScriptKeptElsewhere, "Run a script kept elsewhere", StepLevel.AsksEveryTime, Signing.Never, PermissionId.FlowFilledIn, "Its content can change while the workflow stays the same."),

        new(WorkflowStepId.StartTheScreenReaderAgain, "Start the screen reader again", StepLevel.AsksGravely, Signing.Never, PermissionId.FlowEndsReader, "It ends first, and if it does not come back the user hears nothing."),
        new(WorkflowStepId.EndTheScreenReader, "End the screen reader", StepLevel.AsksGravely, Signing.Never, PermissionId.FlowEndsReader, "Without it the user hears nothing."),
        new(WorkflowStepId.EndAProcessOfAxKit, "End a process of axKit's", StepLevel.AsksGravely, Signing.Never, PermissionId.FlowEndsReader, "What its windows hold unsaved is lost."),
        new(WorkflowStepId.DeleteForGood, "Delete for good", StepLevel.AsksGravely, Signing.Never, PermissionId.FlowEndsReader, "Nothing brings it back."),
    ];

    /// <summary>A signature counts for the user's own hands alone. That axHelp's run is none of them is the assistant's reading.</summary>
    public static readonly IReadOnlyList<SignedStartRow> Starts =
    [
        new(SignedStart.UsersHands, true, RunStartedBy.TheUser, "The user who accepted the risks starts it."),
        new(SignedStart.Help, false, RunStartedBy.TheUser, "axHelp can name another workflow than the user meant."),
        new(SignedStart.AnAi, false, RunStartedBy.AnAi, "An AI accepts no risk for the user."),
        new(SignedStart.AProgram, false, null, "A program accepts no risk for the user."),
    ];

    /// <summary>The row of a kind of step.</summary>
    public static WorkflowStepRow Of(WorkflowStepId id) => Rows[(int)id];

    public static SignedStartRow Of(SignedStart id) => Starts[(int)id];

    /// <summary>
    /// Whether the signature counts in this run at all: the workflow is exactly as it was signed, where it was signed, and
    /// started by the user's hands. That it counts on no other computer and in no file from a backup is the assistant's reading.
    /// </summary>
    public static bool IsSigned(StepNow now) =>
        now.Signature is { } signature && signature.Steps == now.Steps && now.InItsPlace && Of(now.StartedBy).Counts;

    /// <summary>
    /// Whether a yes that outlasts one run counts in this one: in the user's own, and in an AI's only while the switch for its
    /// runs is on (the maintainer's two groups, 2027-01-01). Nobody else's start has one.
    /// </summary>
    public static bool AYesCounts(StepNow now) => Of(now.StartedBy).Run switch
    {
        RunStartedBy.TheUser => true,
        RunStartedBy.AnAi => now.AisRunsUnasked,
        _ => false,
    };

    /// <summary>What a step of a kind is told. One that has no row here never runs.</summary>
    public static Verdict Read(WorkflowStepId id, StepNow now) =>
        Rows.FirstOrDefault(row => row.Id == id) is { } row ? Read(row, now) : Verdict.Refused;

    /// <summary>
    /// The answers of the question a step asks as the run reaches it, those of its permission
    /// (<see cref="PermissionTable.AnswersTo"/>): in a run where no lasting yes counts, the denies and the one run. Empty where it is not asked.
    /// </summary>
    public static IReadOnlyList<RequestAnswer> AnswersTo(WorkflowStepRow row, StepNow now)
    {
        if (Read(row, now) != Verdict.Asked || row.Permission is not { } permission)
        {
            return [];
        }

        var asked = PermissionTable.Of(permission);
        var answers = PermissionTable.AnswersTo(asked, asked.Asks[0]);
        return AYesCounts(now) ? answers : [.. answers.Where(answer => answer <= RequestAnswer.AllowOnce)];
    }

    /// <summary>What a step of this row is told as the run reaches it. It is asked unless something here plainly says that it goes.</summary>
    public static Verdict Read(WorkflowStepRow row, StepNow now)
    {
        if (!row.Built)
        {
            return Verdict.Refused;
        }

        var covered = IsSigned(now) && (row.Signing == Signing.Covers || (row.Signing == Signing.ByItsOwnAgreement && now.Signature!.FilledInToo));
        return row.Level switch
        {
            StepLevel.NeverAsks => row.UsersRunAlone && Of(now.StartedBy).Run != RunStartedBy.TheUser ? Verdict.Asked : Verdict.Goes,
            StepLevel.AsksOnce => (now.Remembered && AYesCounts(now)) || covered ? Verdict.Goes : Verdict.Asked,
            StepLevel.AsksEveryTime => covered ? Verdict.Goes : Verdict.Asked,
            _ => Verdict.Asked,
        };
    }

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The steps of a workflow in four levels",
        ["Step", "Level", "Asks", "A signature", "Asked under", "A text is filled in", "In a run that is not the user's own", "Why", "Built"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            row.Name,
            ((int)row.Level).ToString(),
            TablePage.Words(row.Level),
            TablePage.Words(row.Signing),
            row.Permission is { } permission ? PermissionTable.Of(permission).Name : "-",
            row.FilledIn ? "yes" : "no",
            row.UsersRunAlone ? "asked every time" : "the same",
            row.Reason,
            row.Built ? "yes" : "not built",
        ]));

    /// <summary>Who may start a signed run, as a page of Markdown.</summary>
    public static string StartsPage() => TablePage.Of(
        "Who starts a run in which a signature counts",
        ["Started by", "It counts", "Otherwise the run of", "Why"],
        Starts.Select(row => (IReadOnlyList<string>)[TablePage.Words(row.Id), row.Counts ? "yes" : "no", row.Run is { } run ? TablePage.Words(run) : "nobody", row.Reason]));
}
