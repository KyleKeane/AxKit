using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// A model's Markdown made plain (<see cref="MarkdownPlain"/>; axChatCloud's stream-mode.md SM-4.5, axChatLocal's SPEC.md
/// CH-4.2): the rules, each on its own. Moved here with the class from axChatCloud's ClaudeCodeMarkdownTests on its second
/// use (2026-11-30), unchanged; the test against Claude Code's recorded screen stays there.
/// </summary>
public class MarkdownPlainTests
{
    [Theory]
    [InlineData("a **bold** and __strong__ word", "a bold and strong word")]
    [InlineData("an *italic* and _slanted_ word", "an italic and slanted word")]
    [InlineData("snake_case_name and 2*3*4 stay", "snake_case_name and 2*3*4 stay")]
    [InlineData("code `**not bold**` stays", "code **not bold** stays")]
    [InlineData("see [the guide](https://example.com/g)", "see the guide (https://example.com/g)")]
    [InlineData("see [https://example.com](https://example.com)", "see https://example.com")]
    [InlineData("## A **marked** heading", "## A marked heading")]
    public void Marks_inside_a_line_go(string source, string expected) =>
        Assert.Equal(expected, MarkdownPlain.Inline(source));

    [Fact]
    public void A_fence_goes_and_the_code_under_it_stays_as_written()
    {
        Assert.Equal(["before", "x = **y**", "after"], MarkdownPlain.Plain(["before", "```python", "x = **y**", "```", "after"]));
    }

    [Fact]
    public void A_table_cell_already_ended_gets_no_second_full_stop_and_the_table_ends_at_a_line_without_bars()
    {
        Assert.Equal(["Step: Run it. Result: Done!", "Text after."],
            MarkdownPlain.Plain(["| Step | Result |", "|:---|---:|", "| Run it. | **Done!** |", "Text after."]));
    }

    [Fact]
    public void A_quote_loses_its_mark() =>
        Assert.Equal(["quoted words"], MarkdownPlain.Plain(["> quoted *words*"]));

    /// <summary>
    /// A long line of bold marks that never close took time growing with the square of its length, on the window's
    /// thread (found by the review of 2026-11-27: this line took far longer than the test allows). A pattern that does
    /// not get through a line in its time leaves the line as it came, and the lines around it are still made plain.
    /// </summary>
    [Fact]
    public void A_line_no_pattern_gets_through_in_time_is_left_as_it_came()
    {
        var hostile = string.Concat(Enumerable.Repeat("**a ", 60_000));
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var plain = MarkdownPlain.Plain(["**before**", hostile, "**after**"]);
        clock.Stop();

        Assert.Equal(["before", hostile, "after"], plain);
        Assert.Equal(hostile, MarkdownPlain.Inline(hostile));
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5), $"took {clock.Elapsed.TotalSeconds:0.0} s");
    }
}
