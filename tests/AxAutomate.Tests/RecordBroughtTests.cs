using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>
/// A run of a snapshot brought into the checkout's workflow record (WorkflowRecord.Brought, docs/axKit/user-workflows.md
/// WF-6.8), which release.ps1 trusts through tools/window-passes.ps1 -Check: a result the checkout recorded at a newer
/// commit while the snapshot played stays, an older result never replaces a newer one, a pass still replaces an older
/// pass, a goal the record lacks is put in, a tie of one commit and one day keeps a failure held, and a result over
/// uncommitted work at the run's own commit gives way to the run's. The history is a stand-in: one line of commits, oldest first.
/// </summary>
[Trait("Holds", "workflows")]
public sealed class RecordBroughtTests
{
    private const string Label = "Calculate and reuse earlier answers";
    private const string Goal = "Calculate an expression";
    private const string Script = "tests/scripts/axCalc/01-basics.txt";

    /// <summary>The stand-in history: each commit comes after the ones before it in this line.</summary>
    private static readonly string[] History = ["a0000001", "b0000002", "c0000003"];

    /// <summary>Whether the first commit comes after the second in <see cref="History"/>, as the command line asks git (a commit with a + by the one before it; never a commit and itself).</summary>
    private static bool After(string held, string run)
    {
        var heldAt = Array.IndexOf(History, held.TrimEnd('+'));
        var runAt = Array.IndexOf(History, run.TrimEnd('+'));
        return heldAt >= 0 && runAt >= 0 && heldAt > runAt;
    }

    private static RecordedRun Ran(string result, string commit, string date = "2026-12-22") => new(result, "6.0.0", commit, date);

    private static IReadOnlyList<RecordedGoal> Holding(RecordedRun run) =>
        WorkflowRecord.With([], Label, Goal, Script, WorkflowRecord.Desktop, run);

    private static RecordedTier Tier(IReadOnlyList<RecordedGoal> record) => Assert.Single(record).Tiers[WorkflowRecord.Desktop];

    [Fact]
    public void A_result_the_checkout_recorded_at_a_newer_commit_stays()
    {
        // The checkout recorded c0000003 while the snapshot of b0000002 played: its result stays, last and pass.
        var record = Holding(Ran("passed", "c0000003"));
        var brought = WorkflowRecord.Brought(record, Label, Goal, Script, WorkflowRecord.Desktop, Ran("passed", "b0000002", "2026-12-23"), After);
        Assert.Equal("c0000003", Tier(brought).Last.Commit);
        Assert.Equal("c0000003", Tier(brought).Passed!.Commit);
    }

    [Fact]
    public void An_older_result_never_replaces_a_newer_one()
    {
        // A failure of an older commit brought in leaves the newer pass as it was.
        var record = Holding(Ran("passed", "c0000003"));
        var brought = WorkflowRecord.Brought(record, Label, Goal, Script, WorkflowRecord.Desktop, Ran("failed", "a0000001"), After);
        Assert.Equal(WorkflowRecord.Write(record), WorkflowRecord.Write(brought));

        // At the same commit, a result of a later day stays against one of an earlier day.
        var later = Holding(Ran("failed", "b0000002", "2026-12-23"));
        var earlier = WorkflowRecord.Brought(later, Label, Goal, Script, WorkflowRecord.Desktop, Ran("passed", "b0000002", "2026-12-22"), After);
        Assert.Equal("failed", Tier(earlier).Last.Result);
        Assert.Equal("2026-12-23", Tier(earlier).Last.Date);
    }

    /// <summary>
    /// A tie of one commit and one day (the record holds no time of day) is decided by the results: a failure the
    /// checkout holds stays against a pass brought in, which still becomes the pass; otherwise the run brought in wins.
    /// </summary>
    [Fact]
    public void A_tie_of_one_commit_and_one_day_keeps_a_failure_held_and_otherwise_takes_the_run()
    {
        var failed = Holding(Ran("failed", "b0000002"));
        var passedOver = WorkflowRecord.Brought(failed, Label, Goal, Script, WorkflowRecord.Desktop, Ran("passed", "b0000002"), After);
        Assert.Equal("failed", Tier(passedOver).Last.Result);
        Assert.Equal("b0000002", Tier(passedOver).Passed!.Commit);

        var notRun = WorkflowRecord.Brought(failed, Label, Goal, Script, WorkflowRecord.Desktop, Ran("not run", "b0000002"), After);
        Assert.Equal("failed", Tier(notRun).Last.Result);

        var passed = Holding(Ran("passed", "b0000002"));
        var failedOver = WorkflowRecord.Brought(passed, Label, Goal, Script, WorkflowRecord.Desktop, Ran("failed", "b0000002"), After);
        Assert.Equal("failed", Tier(failedOver).Last.Result);
        Assert.Equal("passed", Tier(failedOver).Passed!.Result);

        var againFailed = WorkflowRecord.Brought(failed, Label, Goal, Script, WorkflowRecord.Desktop, Ran("failed", "b0000002") with { Version = "6.0.1" }, After);
        Assert.Equal("6.0.1", Tier(againFailed).Last.Version);
    }

    [Fact]
    public void A_newer_result_replaces_an_older_one_and_a_pass_an_older_pass()
    {
        var record = Holding(Ran("passed", "a0000001"));
        var brought = WorkflowRecord.Brought(record, Label, Goal, Script, WorkflowRecord.Desktop, Ran("failed", "b0000002"), After);
        Assert.Equal("failed", Tier(brought).Last.Result);
        Assert.Equal("a0000001", Tier(brought).Passed!.Commit);

        // The checkout's last is a newer failure, its pass an older one: the last stays, the run's pass is the pass.
        var mixed = WorkflowRecord.With(Holding(Ran("passed", "a0000001")), Label, Goal, Script, WorkflowRecord.Desktop, Ran("failed", "c0000003"));
        var passed = WorkflowRecord.Brought(mixed, Label, Goal, Script, WorkflowRecord.Desktop, Ran("passed", "b0000002"), After);
        Assert.Equal("c0000003", Tier(passed).Last.Commit);
        Assert.Equal("failed", Tier(passed).Last.Result);
        Assert.Equal("b0000002", Tier(passed).Passed!.Commit);
    }

    [Fact]
    public void A_result_over_uncommitted_work_at_the_runs_commit_gives_way_and_a_goal_the_record_lacks_is_put_in()
    {
        var record = Holding(Ran("passed", "b0000002+"));
        var brought = WorkflowRecord.Brought(record, Label, Goal, Script, WorkflowRecord.Desktop, Ran("passed", "b0000002"), After);
        Assert.Equal("b0000002", Tier(brought).Last.Commit);
        Assert.Equal("b0000002", Tier(brought).Passed!.Commit);

        var added = WorkflowRecord.Brought(record, Label, "Empty the field", Script, WorkflowRecord.Desktop, Ran("passed", "a0000001"), After);
        Assert.Equal(2, added.Count);
        Assert.Equal("a0000001", added[1].Tiers[WorkflowRecord.Desktop].Last.Commit);
        // The other tier of a goal is left as it was.
        var nvda = WorkflowRecord.With(record, Label, Goal, Script, WorkflowRecord.Nvda, Ran("passed", "c0000003"));
        var kept = WorkflowRecord.Brought(nvda, Label, Goal, Script, WorkflowRecord.Desktop, Ran("failed", "a0000001"), After);
        Assert.Equal("c0000003", Assert.Single(kept).Tiers[WorkflowRecord.Nvda].Last.Commit);
    }
}
