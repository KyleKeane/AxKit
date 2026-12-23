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

    /// <summary>The closed table of screen readers' names, with and without ".exe" and in any case; a near name is not a match (PR-3.3).</summary>
    [Theory]
    [InlineData("nvda", true)]
    [InlineData("nvda.exe", true)]
    [InlineData("NVDA", true)]
    [InlineData("jfw", true)]
    [InlineData("JFW.EXE", true)]
    [InlineData("Narrator", true)]
    [InlineData("narrator.exe", true)]
    [InlineData("NARRATOR", true)]
    [InlineData("nvda_helper", false)]
    [InlineData("nvdaControllerClient", false)]
    [InlineData("notepad", false)]
    [InlineData("", false)]
    public void A_screen_readers_process_name_is_known_by_the_table(string name, bool expected)
    {
        Assert.Equal(expected, ProcessEnd.IsScreenReader(name));
    }

    /// <summary>The question for a screen reader's process has its sentence first; any other is unchanged (PR-3.3).</summary>
    [Fact]
    public void The_question_for_a_screen_reader_says_so_first()
    {
        Assert.Equal("This is the screen reader: speech stops when it ends. Anything unsaved in it is lost.", ProcessEnd.QuestionText(true));
        Assert.Equal("Anything unsaved in it is lost.", ProcessEnd.QuestionText(false));
        Assert.StartsWith(ProcessEnd.ScreenReaderSentence, ProcessEnd.QuestionText(true));
    }

    /// <summary>The question for several has the screen reader's sentence first only when one is selected; otherwise it is as it was (PR-3.3a).</summary>
    [Fact]
    public void The_question_for_several_says_so_first_when_one_is_a_screen_reader()
    {
        var plain = new[] { new ProcessRow(4, "notepad", 0, null), new ProcessRow(5, "calc", 0, null) };
        Assert.Equal("Anything unsaved in them is lost.\nnotepad (process 4), calc (process 5)", ProcessEnd.QuestionTextOfSeveral(plain));
        var with = new[] { plain[0], new ProcessRow(6, "NVDA.exe", 0, null) };
        Assert.Equal(
            "One of these is the screen reader: speech stops when it ends. Anything unsaved in them is lost.\nnotepad (process 4), NVDA.exe (process 6)",
            ProcessEnd.QuestionTextOfSeveral(with));
    }

    /// <summary>A tree holds a screen reader when it is the root or started by it, however far down; another tree does not (PR-3.3).</summary>
    [Fact]
    public void A_tree_that_holds_a_screen_reader_is_known()
    {
        var noon = new DateTime(2026, 12, 23, 12, 0, 0);
        DateTime? Started(int id) => noon.AddMinutes(id);
        // 1 started 2, which started 3 (nvda); 9 is nobody's.
        var parents = new Dictionary<int, int> { [2] = 1, [3] = 2 };
        int? Parent(int id) => parents.TryGetValue(id, out var parent) ? parent : null;
        var shell = new ProcessRow(1, "cmd", 0, null);
        var middle = new ProcessRow(2, "tool", 0, null);
        var reader = new ProcessRow(3, "nvda", 0, null);
        var stranger = new ProcessRow(9, "notepad", 0, null);
        ProcessRow[] all = [shell, middle, reader, stranger];
        Assert.True(ProcessEnd.TreeHoldsScreenReader(shell, all, Parent, Started));
        Assert.True(ProcessEnd.TreeHoldsScreenReader(reader, all, Parent, Started));
        Assert.False(ProcessEnd.TreeHoldsScreenReader(stranger, all, Parent, Started));
        Assert.False(ProcessEnd.TreeHoldsScreenReader(reader with { Name = "notepad" }, [shell, middle, reader with { Name = "notepad" }, stranger], Parent, Started) );
    }
}
