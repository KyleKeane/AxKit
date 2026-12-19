using AxFile.Core;

namespace AxFile.Tests;

/// <summary>The watch of the folder shown (docs/axFile/SPEC.md AF-3.4), pure: its one line, and when the folder is read again.</summary>
public sealed class FolderChangesTests
{
    [Theory]
    [InlineData(new[] { "a.txt" }, new[] { "a.txt", "b.txt" }, "Folder changed, 1 new")]
    [InlineData(new[] { "a.txt" }, new[] { "a.txt", "b.txt", "c" }, "Folder changed, 2 new")]
    [InlineData(new[] { "a.txt", "b.txt" }, new[] { "a.txt" }, "Folder changed, 1 removed")]
    [InlineData(new[] { "a.txt", "b.txt", "c" }, new string[0], "Folder changed, 3 removed")]
    [InlineData(new[] { "a.txt" }, new[] { "b.txt" }, "Folder changed, 1 new, 1 removed")]
    [InlineData(new[] { "a.txt", "b.txt" }, new[] { "c.txt", "d.txt", "e.txt" }, "Folder changed, 3 new, 2 removed")]
    [InlineData(new string[0], new[] { "download.zip" }, "Folder changed, 1 new")]
    public void The_line_counts_what_came_and_went(string[] before, string[] after, string said)
    {
        Assert.Equal(said, FolderChanges.Said(FolderChanges.Compare(before, after)));
    }

    [Theory]
    [InlineData(new[] { "a.txt", "b.txt" }, new[] { "b.txt", "a.txt" })]
    [InlineData(new string[0], new string[0])]
    [InlineData(new[] { "Report.md" }, new[] { "report.md" })]
    public void Nothing_is_said_when_the_names_are_the_same(string[] before, string[] after)
    {
        var difference = FolderChanges.Compare(before, after);
        Assert.False(difference.Any);
        Assert.Null(FolderChanges.Said(difference));
    }

    [Fact]
    public void No_name_is_in_the_line()
    {
        var said = FolderChanges.Said(FolderChanges.Compare(["old name.txt"], ["new name.txt"]));
        Assert.DoesNotContain("name", said, StringComparison.Ordinal);
    }

    [Fact]
    public void A_burst_is_read_once_after_the_quiet_time()
    {
        var batch = new ChangeBatch();
        Assert.True(batch.Changed(0));
        Assert.False(batch.Changed(100));
        Assert.False(batch.Changed(300));

        // The timer started at 0 ends at 500; the last change came at 300, so it runs again for the rest.
        Assert.Equal(BatchStep.Wait, batch.QuietEnded(500, held: false));
        Assert.Equal(300, batch.WaitMs);
        Assert.Equal(BatchStep.Read, batch.QuietEnded(800, held: false));

        // Read once: nothing waits any more.
        Assert.False(batch.Waiting);
        Assert.False(batch.Freed(held: false));
    }

    [Fact]
    public void A_change_while_held_waits_and_is_read_once_when_free()
    {
        var batch = new ChangeBatch();
        Assert.True(batch.Changed(0));
        Assert.Equal(BatchStep.Nothing, batch.QuietEnded(500, held: true));
        Assert.True(batch.Waiting);

        // Still held at the next end of something: it waits on.
        Assert.False(batch.Freed(held: true));
        Assert.True(batch.Freed(held: false));
        Assert.False(batch.Freed(held: false));
    }

    [Fact]
    public void Free_does_not_read_while_the_quiet_time_runs()
    {
        var batch = new ChangeBatch();
        Assert.True(batch.Changed(0));
        Assert.False(batch.Freed(held: false));
        Assert.Equal(BatchStep.Read, batch.QuietEnded(500, held: false));
    }

    [Fact]
    public void A_timer_with_nothing_waiting_does_nothing()
    {
        var batch = new ChangeBatch();
        Assert.True(batch.Changed(0));
        batch.Forget();
        Assert.Equal(BatchStep.Nothing, batch.QuietEnded(500, held: false));
        Assert.False(batch.Freed(held: false));

        // The next change starts a timer again.
        Assert.True(batch.Changed(600));
    }

    [Fact]
    public void A_read_dropped_for_a_hold_waits_for_the_next_free()
    {
        var batch = new ChangeBatch();
        Assert.True(batch.Changed(0));
        Assert.Equal(BatchStep.Read, batch.QuietEnded(500, held: false));
        batch.Dropped();
        Assert.False(batch.Freed(held: true));
        Assert.True(batch.Freed(held: false));
    }

    [Fact]
    public void A_change_during_a_read_is_read_after_it()
    {
        var batch = new ChangeBatch();
        Assert.True(batch.Changed(0));
        Assert.Equal(BatchStep.Read, batch.QuietEnded(500, held: false));

        // A change comes while that read runs: its own quiet time, then held by the read, then read when it ends.
        Assert.True(batch.Changed(520));
        Assert.Equal(BatchStep.Nothing, batch.QuietEnded(1020, held: true));
        Assert.True(batch.Freed(held: false));
    }

    [Fact]
    public void The_quiet_time_is_the_specification_s()
    {
        Assert.Equal(500, ChangeBatch.QuietMs);
    }
}
