namespace AxProcess.Core;

/// <summary>What an end of a process came to (SPEC.md PR-3.3).</summary>
public enum EndOutcome
{
    /// <summary>Ended, with its tree when the tree was asked for.</summary>
    Ended,

    /// <summary>Gone before the end, or its ID is another program's now.</summary>
    AlreadyEnded,

    /// <summary>Windows' own end of a tree refused it, since the tree holds this window: nothing was ended.</summary>
    HoldsThisWindow,

    /// <summary>Windows could not end every process of the tree; <see cref="EndResult.Reasons"/> are its reasons.</summary>
    NotAllEnded,

    /// <summary>Windows refused the end: access is denied.</summary>
    Denied,

    /// <summary>Another failure, with Windows' message as the one reason.</summary>
    Failed,
}

/// <summary>The outcome of an end, with Windows' reasons for <see cref="EndOutcome.NotAllEnded"/> and its message for <see cref="EndOutcome.Failed"/>.</summary>
public sealed record EndResult(EndOutcome Outcome, IReadOnlyList<string>? Reasons = null)
{
    public bool Ended => Outcome == EndOutcome.Ended;
}

/// <summary>
/// The decisions and the words of ending a process (SPEC.md PR-3.3, PR-3.3a), pure: whether the tree asked for holds
/// this window itself, which Windows' own end of a tree refuses, the one sentence of each outcome, and the sentence
/// of several ended at once. A tree that holds this window is never said as "has already ended" of a process that is
/// running, and one not wholly ended is never an error nobody catches. The end itself is the window's, on a
/// background task.
/// </summary>
public static class ProcessEnd
{
    /// <summary>End process on axProcess's own process: refused in the question's place (PR-3.3).</summary>
    public const string ThisWindow = "That is this window: close it with Alt+F4";

    /// <summary>Several selected with axProcess's own process among them: nothing is asked (PR-3.3a).</summary>
    public const string ThisWindowAmongSelected = "This window is among the selected: deselect it first, or close it with Alt+F4";

    /// <summary>The first sentence of the question for a screen reader's process, or for a tree that holds one (PR-3.3): its end leaves the user without speech in the question's own window.</summary>
    public const string ScreenReaderSentence = "This is the screen reader: speech stops when it ends.";

    /// <summary>The process names of screen readers, compared without case and without ".exe": NVDA, JAWS, Narrator (PR-3.3).</summary>
    public static readonly IReadOnlyList<string> ScreenReaderNames = ["nvda", "jfw", "Narrator"];

    /// <summary>Whether <paramref name="name"/> is a screen reader's process name: one of <see cref="ScreenReaderNames"/>, without case and without ".exe"; a near name ("nvda_helper") is not.</summary>
    public static bool IsScreenReader(string name)
    {
        var bare = name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
        return ScreenReaderNames.Any(each => string.Equals(each, bare, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Whether the tree of <paramref name="root"/> holds a screen reader's process: the root itself, or a process of
    /// <paramref name="all"/> that <see cref="StartedBy"/> the root. Only the screen readers' processes are walked.
    /// </summary>
    public static bool TreeHoldsScreenReader(ProcessRow root, IEnumerable<ProcessRow> all, Func<int, int?> parentOf, Func<int, DateTime?> startedOf) =>
        IsScreenReader(root.Name) || all.Any(each => IsScreenReader(each.Name) && StartedBy(each.Id, root.Id, parentOf, startedOf));

    /// <summary>The text of the question of End process (PR-3.3): the screen reader's sentence first when <paramref name="screenReader"/>, then "Anything unsaved in it is lost."</summary>
    public static string QuestionText(bool screenReader) =>
        screenReader ? $"{ScreenReaderSentence} {AnythingUnsaved}" : AnythingUnsaved;

    /// <summary>The first sentence of the question for several selected processes when one is a screen reader's (PR-3.3a).</summary>
    public const string ScreenReaderAmongSentence = "One of these is the screen reader: speech stops when it ends.";

    /// <summary>The text of the question of End processes (PR-3.3a): the sentence first when one of <paramref name="rows"/> is a screen reader's, then the loss and each process by name and ID on a line of its own after it.</summary>
    public static string QuestionTextOfSeveral(IReadOnlyList<ProcessRow> rows)
    {
        var names = string.Join(", ", rows.Select(row => $"{row.Name} (process {row.Id})"));
        var text = $"Anything unsaved in them is lost.\n{names}";
        return rows.Any(row => IsScreenReader(row.Name)) ? $"{ScreenReaderAmongSentence} {text}" : text;
    }

    /// <summary>The loss every question of ending one process names.</summary>
    public const string AnythingUnsaved = "Anything unsaved in it is lost.";

    /// <summary>The one sentence said after an end of the process <paramref name="name"/> (PR-3.3).</summary>
    public static string Said(string name, EndResult result) => result.Outcome switch
    {
        EndOutcome.Ended => $"Ended {name}",
        EndOutcome.AlreadyEnded => $"{name} has already ended",
        EndOutcome.HoldsThisWindow => HoldsThisWindow(name),
        EndOutcome.NotAllEnded => NotAllEnded(name, result.Reasons ?? []),
        EndOutcome.Denied => $"Could not end {name}: access is denied. It may need administrator rights",
        _ => $"Could not end {name}: {result.Reasons?.FirstOrDefault()}",
    };

    /// <summary>
    /// The one sentence after several processes were ended (PR-3.3a): "Ended 3 processes", or "Ended 2 of 3
    /// processes." followed by the sentence of each that could not be ended.
    /// </summary>
    public static string SaidOfSeveral(int ended, int asked, IReadOnlyList<string> notEnded) =>
        notEnded.Count == 0 ? $"Ended {ended} processes" : $"Ended {ended} of {asked} processes. {string.Join(". ", notEnded)}";

    /// <summary>
    /// Whether <paramref name="process"/> was started by <paramref name="ancestor"/>, itself or through the
    /// processes between: its parent, that one's parent and so on, each asked of <paramref name="parentOf"/>
    /// (Windows keeps the id of the process that started each one; null where it cannot be asked). An id met twice
    /// ends the walk: Windows gives an ended process's id to a new one, so the ids can run in a circle.
    ///
    /// The id alone does not say who started a process: the one that did may have ended, and its id gone to a process
    /// started later, which would then stand as an ancestor and have End process tree refused on it wrongly. A process
    /// is started by one that was there before it, so each step of the walk asks <paramref name="startedOf"/> for both
    /// times, and the walk ends at a parent that started after its child: that is another process under an old id.
    /// Where a time cannot be asked (null) the id counts, the careful way: End process tree is refused, and End process
    /// still ends the one process.
    ///
    /// The times are Windows' start times, read on the wall clock, and the clock can be set back between two starts:
    /// then a real parent reads as younger than its child. When in doubt the careful refusal stands: a parent counts
    /// as another process under an old id only when it started more than <see cref="ClockDoubt"/> after its child.
    /// The limit: a clock set back by more than that between the starts of a real ancestor and its child still makes
    /// the ancestor a stranger, and End process tree is then not refused for it.
    /// </summary>
    public static bool StartedBy(int process, int ancestor, Func<int, int?> parentOf, Func<int, DateTime?> startedOf)
    {
        var seen = new HashSet<int> { process };
        var child = process;
        for (var at = parentOf(process); at is { } id && seen.Add(id); at = parentOf(id))
        {
            if (startedOf(id) is { } parentStarted && startedOf(child) is { } childStarted && parentStarted - childStarted > ClockDoubt)
            {
                return false;
            }

            if (id == ancestor)
            {
                return true;
            }

            child = id;
        }

        return false;
    }

    /// <summary>How much younger than its child a parent may read and still count as its parent: the wall clock's small steps (a time server's correction) are in doubt, and doubt keeps the refusal.</summary>
    public static readonly TimeSpan ClockDoubt = TimeSpan.FromSeconds(5);

    /// <summary>End process tree on a process that started this window: said in place of the question, since ending that tree would end the window that asks.</summary>
    public static string HoldsThisWindow(string name) =>
        $"{name} started this window, so ending it with the processes it started would end axProcess too. End process ends {name} alone";

    /// <summary>
    /// A tree of which Windows could not end every process: how many it refused, with the first reason it gave.
    /// The process itself and the others are ended or not as the list, read again, shows.
    /// </summary>
    public static string NotAllEnded(string name, IReadOnlyList<string> reasons) =>
        reasons.Count == 0
            ? $"Not every process {name} started could be ended"
            : $"Not every process {name} started could be ended: {reasons.Count} could not, {reasons[0].TrimEnd('.')}";
}
