using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>
/// The judge of the step <c>walk</c> (<see cref="CaretWalk"/>; docs/axKit/automation.md section 2): a press of Down or
/// Up moves the caret by one line onto the line that was next to it, a page key by its first press's lines, a letter to
/// the first line of its kind; between presses the caret stays on its line; what the window said is counted. And the
/// step is read, worded and refused as the other steps are.
/// </summary>
[Trait("Holds", "workflows")]
public sealed class CaretWalkTests
{
    /// <summary>A read of a text of <paramref name="count"/> lines "line 0" to "line N", the last 60 of them, the caret on <paramref name="caret"/>.</summary>
    private static WalkRead Read(long at, int caret, int count, int first = 0) =>
        new(at, caret, count, [.. Enumerable.Range(Math.Max(0, count - 60), Math.Min(60, count)).Select(i => "line " + (i + first))]);

    [Fact]
    public void A_read_is_taken_from_the_channels_answer()
    {
        var read = WalkRead.Of("{\"lines\":[\"a\",\"b\",\"c\"],\"caretLine\":41,\"count\":43}", 5);
        Assert.NotNull(read);
        Assert.Equal("b", read.CaretText);
        Assert.Null(read.LineAt(39));
        Assert.Null(WalkRead.Of("{\"error\":\"the focus is not in a text control\"}", 5));
    }

    [Fact]
    public void Down_onto_the_next_line_moves_as_it_should()
    {
        var walk = new CaretWalk(null);
        var press = walk.Pressed("down", 10, Read(0, 70, 100), Read(12, 71, 100));
        Assert.True(press.Moved);
        Assert.Equal(CaretWalk.ByText, press.Judged);
        Assert.Equal(0, walk.Failed);
    }

    [Fact]
    public void Down_that_reads_the_same_line_again_fails()
    {
        var walk = new CaretWalk(null);
        var press = walk.Pressed("down", 10, Read(0, 70, 100), Read(12, 70, 100));
        Assert.False(press.Moved);
        Assert.Equal(1, walk.Failed);
        Assert.Contains("line 70 to 70, 71 expected", walk.Report(new WalkPlan(330, 1, ["down"], null)), StringComparison.Ordinal);
    }

    [Fact]
    public void A_change_above_the_caret_between_the_two_reads_is_judged_by_the_text()
    {
        // Ten lines at the top let go (the conversation's cap) while the key was pressed: the caret's number falls
        // by ten, and it is on the line that was next to it all the same.
        var walk = new CaretWalk(null);
        var press = walk.Pressed("down", 10, Read(0, 70, 100), Read(12, 61, 90, first: 10));
        Assert.True(press.Moved);
        Assert.True(press.ChangeDuring);
    }

    [Fact]
    public void The_caret_moved_by_a_change_of_the_text_between_presses_fails()
    {
        var walk = new CaretWalk(null);
        var before = Read(0, 70, 100);
        var after = Read(12, 71, 100);
        walk.Saw(before);
        walk.Pressed("down", 10, before, after);
        walk.Saw(after);
        // The output arrives and the caret is put back where it was before the key.
        walk.Saw(Read(300, 70, 101));
        Assert.Single(walk.Wandered);
        Assert.Equal(1, walk.Failed);
        Assert.Contains("line 71 to 70 with no key", walk.Wandered[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Lines_added_at_the_end_leave_the_caret_on_its_line()
    {
        var walk = new CaretWalk(null);
        var before = Read(0, 70, 100);
        var after = Read(12, 71, 100);
        walk.Saw(before);
        walk.Pressed("down", 10, before, after);
        walk.Saw(after);
        walk.Saw(Read(300, 71, 104));
        Assert.Equal(0, walk.Failed);
        Assert.Contains("the text changed 1 times", walk.Report(new WalkPlan(330, 1, ["down"], null)), StringComparison.Ordinal);
    }

    [Fact]
    public void A_line_out_of_the_read_is_known_by_the_neighbours_learned()
    {
        // The caret is far above the last 60 lines: its line comes from the channel's focus, and the line after it is
        // known from an earlier read that held both.
        var walk = new CaretWalk(null);
        walk.Saw(Read(0, 30, 50));
        Assert.Null(Read(5, 30, 200).CaretText);
        var before = Read(5, 30, 200).WithFocus("{\"name\":\"Conversation\",\"role\":\"Text\",\"value\":\"line 30\"}");
        Assert.Equal("line 30", before.CaretText);
        Assert.True(walk.Pressed("down", 10, before, Read(12, 31, 201) with { Focused = "line 31" }) is { Judged: CaretWalk.ByText, Moved: true });
        Assert.False(walk.Pressed("down", 20, Read(15, 31, 201) with { Focused = "line 31" }, Read(22, 32, 202) with { Focused = "line 31" }).Moved);
    }

    [Fact]
    public void Without_a_known_line_a_press_is_judged_by_its_number_while_the_text_holds_still()
    {
        var walk = new CaretWalk(null);
        Assert.Equal(CaretWalk.ByNumber, walk.Pressed("up", 10, Read(0, 30, 200), Read(12, 29, 200)).Judged);
        Assert.Equal(CaretWalk.NotJudged, walk.Pressed("up", 20, Read(15, 29, 200), Read(22, 28, 201)).Judged);
    }

    [Fact]
    public void A_page_key_moves_by_its_first_press_lines_each_time()
    {
        var walk = new CaretWalk(null);
        Assert.Equal(CaretWalk.ByDirection, walk.Pressed("pagedown", 10, Read(0, 50, 100), Read(12, 70, 100)).Judged);
        Assert.True(walk.Pressed("pageup", 20, Read(15, 70, 100), Read(22, 50, 100)).Moved);
        Assert.True(walk.Pressed("pagedown", 30, Read(25, 50, 100), Read(32, 70, 100)).Moved);
        Assert.False(walk.Pressed("pagedown", 40, Read(35, 70, 100), Read(42, 71, 100)).Moved);
    }

    [Fact]
    public void A_letter_lands_on_the_first_line_that_starts_with_the_text()
    {
        var walk = new CaretWalk("line 8");
        Assert.True(walk.Pressed("c", 10, Read(0, 70, 100), Read(12, 80, 100)).Moved);
        Assert.False(walk.Pressed("c", 20, Read(15, 70, 100), Read(22, 81, 100)).Moved);
        Assert.True(walk.Pressed("shift+c", 30, Read(25, 90, 100), Read(32, 89, 100)).Moved);
    }

    /// <summary>
    /// The NVDA tier's read after a real key, as <c>Run.Walk</c> takes it: each sample the window's count of key-downs
    /// and a read, the first sample <see cref="CaretWalk.Handled"/> lets through judged; the press at 10 ms, the count
    /// <paramref name="takenBefore"/> before it.
    /// </summary>
    private static WalkPress PressedAfterKey(CaretWalk walk, string key, WalkRead before, int? takenBefore, params (int? Taken, WalkRead Read)[] samples)
    {
        var (_, after) = samples.First(sample => CaretWalk.Handled(takenBefore, sample.Taken, before, sample.Read, sample.Read.At - 10));
        return walk.Pressed(key, 10, before, after);
    }

    [Fact]
    public void A_key_the_window_took_late_is_judged_on_the_read_after_it()
    {
        // Script 103 with NVDA (2026-12-22): a reply line arrived while NVDA's hook still held the key, and the read
        // that saw it found the caret on its line; 47 ms after the press the caret was on the line above.
        var walk = new CaretWalk(null);
        var before = Read(0, 70, 100);
        var arrived = Read(20, 70, 101);
        Assert.False(CaretWalk.Handled(5, 5, before, arrived, 10));
        var press = PressedAfterKey(walk, "up", before, 5, (5, arrived), (6, Read(57, 69, 101)));
        Assert.True(press.Moved);
        Assert.Equal(CaretWalk.ByText, press.Judged);
        Assert.Equal(0, walk.Failed);
    }

    [Fact]
    public void A_key_the_window_took_that_moved_nothing_fails()
    {
        var walk = new CaretWalk(null);
        var press = PressedAfterKey(walk, "up", Read(0, 70, 100), 5, (5, Read(20, 70, 101)), (6, Read(40, 70, 101)));
        Assert.False(press.Moved);
        Assert.Equal(1, walk.Failed);
    }

    [Fact]
    public void A_key_the_window_took_that_moved_two_lines_fails()
    {
        var walk = new CaretWalk(null);
        var press = PressedAfterKey(walk, "up", Read(0, 70, 100), 5, (5, Read(20, 70, 101)), (6, Read(40, 68, 101)));
        Assert.False(press.Moved);
        Assert.Equal(68, press.To);
    }

    [Fact]
    public void A_key_the_window_never_took_is_judged_as_it_stands_after_the_longest_wait()
    {
        var walk = new CaretWalk(null);
        var before = Read(0, 70, 100);
        Assert.False(CaretWalk.Handled(5, 5, before, Read(20, 70, 100), CaretWalk.KeyWaitMs - 1));
        var press = PressedAfterKey(walk, "up", before, 5, (5, Read(20, 70, 100)), (5, Read(CaretWalk.KeyWaitMs + 10, 70, 100)));
        Assert.False(press.Moved);
    }

    [Fact]
    public void Without_a_count_the_read_waits_for_the_caret_and_not_for_the_text()
    {
        var before = Read(0, 70, 100);
        Assert.False(CaretWalk.Handled(null, null, before, Read(20, 70, 101), 10));
        Assert.True(CaretWalk.Handled(null, null, before, Read(40, 69, 101), 30));
        Assert.True(CaretWalk.Handled(5, null, before, Read(40, 69, 101), 30));
        var walk = new CaretWalk(null);
        Assert.True(PressedAfterKey(walk, "up", before, null, (null, Read(20, 70, 101)), (null, Read(57, 69, 101))).Moved);
    }

    [Fact]
    public void What_the_window_said_again_after_a_landing_is_counted()
    {
        var walk = new CaretWalk(null);
        var before = Read(0, 70, 100);
        walk.Saw(before);
        walk.Said([new Event(1, "say", "line 71 and more", false)], 5);
        walk.Pressed("down", 10, before, Read(12, 71, 100));
        walk.Said([new Event(2, "say", "line 71 and more", false), new Event(3, "value", "line 71", false)], 300);
        var report = walk.Report(new WalkPlan(330, 1, ["down"], null));
        Assert.Contains("the window said 2 things: 1 held a line a press had landed on before, 1 presses landed on a line said before them, 1 lines were said twice or more; 1 changes of the caret's line recorded", report, StringComparison.Ordinal);
    }

    [Fact]
    public void A_walk_step_is_read_with_its_pace_its_presses_and_its_keys()
    {
        var step = ScriptReader.Step("walk 400 20 c shift+c | claude:", 7);
        Assert.Equal("walk", step.Do);
        Assert.Equal("400", step.Value("ms"));
        Assert.Equal("20", step.Value("presses"));
        Assert.Equal("c shift+c | claude:", step.Value("keys"));
        Assert.Equal("walk 400 20 c shift+c | claude:", ScriptLines.Line(step));
        Assert.Equal("Press C, Shift+C 20 times in turn, one every 400 milliseconds, checking where each lands, each on a line that starts with claude:", StepText.Sentence(step));
        Assert.True(ScriptReader.IsInput("walk 330 100 down"));
        Assert.Contains("walk", ScriptLines.Known);
        Assert.Null(ScriptLines.BadNumber("walk 330 100 down"));
        Assert.Equal(new WalkPlan(400, 20, ["c", "shift+c"], "claude:").Lands, WalkPlan.Parse("400 20 c shift+c | claude:")!.Lands);
    }

    [Theory]
    [InlineData("walk")]
    [InlineData("walk 330 down")]
    [InlineData("walk 330 100")]
    [InlineData("walk 0 100 down")]
    [InlineData("walk 330 0 down")]
    [InlineData("walk 330 1001 down")]
    [InlineData("walk 330 100 enter")]
    [InlineData("walk 330 100 ctrl+end")]
    [InlineData("walk 330 10 c |")]
    public void A_walk_without_its_numbers_or_with_a_key_it_cannot_judge_is_refused_before_a_run(string line)
    {
        Assert.Contains($"\"{line}\"", ScriptLines.BadNumber(line), StringComparison.Ordinal);
        var workflow = ScriptReader.Parse(["start down", line], "w", @"C:\w.txt");
        Assert.NotNull(ScriptLines.CannotRun(workflow, nvda: false));
    }
}
