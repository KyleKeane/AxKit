using AxProcess.Core;

namespace AxProcess.Tests;

/// <summary>
/// Ending a process (docs/axProcess/SPEC.md PR-3.3, PR-3.3a), from data: whether a tree holds the asking process, the
/// one sentence of each outcome of an end, and the sentence of several ended at once. The end itself is the window's.
/// </summary>
public sealed class ProcessEndTests
{
    /// <summary>End process tree on a process that started this window is refused with its own words (PR-3.3).</summary>
    [Fact]
    public void A_tree_that_holds_the_asking_process_is_known_by_walking_the_parents()
    {
        // 40 started 30, which started 20, which started 10; 50 is nobody's.
        var parents = new Dictionary<int, int> { [10] = 20, [20] = 30, [30] = 40 };
        int? Parent(int id) => parents.TryGetValue(id, out var parent) ? parent : null;
        // Each started a minute before the one it started: 40 first, 10 last.
        var noon = new DateTime(2026, 11, 27, 12, 0, 0);
        DateTime? Started(int id) => noon.AddMinutes(-id);
        Assert.True(ProcessEnd.StartedBy(10, 20, Parent, Started));
        Assert.True(ProcessEnd.StartedBy(10, 40, Parent, Started));
        Assert.False(ProcessEnd.StartedBy(10, 50, Parent, Started));
        Assert.False(ProcessEnd.StartedBy(30, 10, Parent, Started));
        // A process is not started by itself.
        Assert.False(ProcessEnd.StartedBy(10, 10, Parent, Started));
        // Ids Windows gave out again can run in a circle: the walk ends.
        var circle = new Dictionary<int, int> { [1] = 2, [2] = 3, [3] = 1 };
        Assert.False(ProcessEnd.StartedBy(1, 9, id => circle[id], _ => null));
        Assert.True(ProcessEnd.StartedBy(1, 3, id => circle[id], _ => null));

        // The process that started 20 has ended, and its id, 30, is another process's now, started after 20. That
        // one started nothing here, and neither did what started it: the walk ends.
        DateTime? Reused(int id) => id == 30 ? noon.AddMinutes(5) : Started(id);
        Assert.True(ProcessEnd.StartedBy(10, 20, Parent, Reused));
        Assert.False(ProcessEnd.StartedBy(10, 30, Parent, Reused));
        Assert.False(ProcessEnd.StartedBy(10, 40, Parent, Reused));
        // Where Windows gives no time the id counts, the careful way: the tree is not ended.
        Assert.True(ProcessEnd.StartedBy(10, 40, Parent, _ => null));
        Assert.True(ProcessEnd.StartedBy(10, 40, Parent, id => id == 30 ? null : Started(id)));

        // The start times are on the wall clock, which can be set back a little between two starts. A parent that
        // reads younger than its child by a few seconds is still its parent: in doubt the refusal stands. More than
        // the doubt, and it is another process under an old id.
        DateTime? Corrected(int id) => id == 30 ? Started(20) + TimeSpan.FromSeconds(3) : Started(id);
        Assert.True(ProcessEnd.StartedBy(10, 40, Parent, Corrected));
        DateTime? FarOff(int id) => id == 30 ? Started(20) + ProcessEnd.ClockDoubt + TimeSpan.FromSeconds(1) : Started(id);
        Assert.False(ProcessEnd.StartedBy(10, 40, Parent, FarOff));

        Assert.Equal("explorer started this window, so ending it with the processes it started would end axProcess too. End process ends explorer alone", ProcessEnd.HoldsThisWindow("explorer"));
        Assert.Equal("Not every process setup started could be ended: 2 could not, Access is denied", ProcessEnd.NotAllEnded("setup", ["Access is denied.", "Access is denied."]));
        Assert.Equal("Not every process setup started could be ended", ProcessEnd.NotAllEnded("setup", []));
    }

    /// <summary>Each outcome of an end has its one sentence (PR-3.3); a tree that holds this window is never "has already ended".</summary>
    [Fact]
    public void Every_outcome_of_an_end_has_its_one_sentence()
    {
        Assert.Equal("Ended notepad", ProcessEnd.Said("notepad", new EndResult(EndOutcome.Ended)));
        Assert.Equal("notepad has already ended", ProcessEnd.Said("notepad", new EndResult(EndOutcome.AlreadyEnded)));
        Assert.Equal(ProcessEnd.HoldsThisWindow("explorer"), ProcessEnd.Said("explorer", new EndResult(EndOutcome.HoldsThisWindow)));
        Assert.Equal(ProcessEnd.NotAllEnded("setup", ["Access is denied."]), ProcessEnd.Said("setup", new EndResult(EndOutcome.NotAllEnded, ["Access is denied."])));
        Assert.Equal(ProcessEnd.NotAllEnded("setup", []), ProcessEnd.Said("setup", new EndResult(EndOutcome.NotAllEnded)));
        Assert.Equal("Could not end lsass: access is denied. It may need administrator rights", ProcessEnd.Said("lsass", new EndResult(EndOutcome.Denied)));
        Assert.Equal("Could not end tool: The handle is invalid.", ProcessEnd.Said("tool", new EndResult(EndOutcome.Failed, ["The handle is invalid."])));

        // Only an end that ended counts as ended among several.
        Assert.All(Enum.GetValues<EndOutcome>(), outcome => Assert.Equal(outcome == EndOutcome.Ended, new EndResult(outcome).Ended));
    }

    /// <summary>Several ended at once are one sentence, with the sentence of each that was not (PR-3.3a).</summary>
    [Fact]
    public void Several_ended_are_one_sentence()
    {
        Assert.Equal("Ended 3 processes", ProcessEnd.SaidOfSeveral(3, 3, []));
        Assert.Equal(
            "Ended 1 of 3 processes. notepad has already ended. Could not end lsass: access is denied. It may need administrator rights",
            ProcessEnd.SaidOfSeveral(1, 3, [ProcessEnd.Said("notepad", new EndResult(EndOutcome.AlreadyEnded)), ProcessEnd.Said("lsass", new EndResult(EndOutcome.Denied))]));
    }
}
