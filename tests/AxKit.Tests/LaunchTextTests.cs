using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The line an app of the launch sequence starts with from the selection of the program in front (docs/axKit/framework.md
/// FW-6.5, <see cref="LaunchText"/>): the first line that holds anything, cleaned and trimmed, cut at a longest length
/// never inside a pair or a written code, and every character still unseen written out as list lines write it.
/// </summary>
public sealed class LaunchTextTests
{
    /// <summary>The joiner, U+200D.</summary>
    private const string Joiner = "\U0000200D";

    /// <summary>A private-use character, U+E000, never seen, and the Arabic letter noon, U+0646.</summary>
    private const char PrivateUse = (char)0xE000, Noon = (char)0x0646;

    /// <summary>A code written out: "‹U+200D›" for U+200D.</summary>
    private static string Written(string code) => "\U00002039U+" + code + "\U0000203A";

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData(" \r\n\t ", "")]
    [InlineData("  notepad \r\n", "notepad")]
    [InlineData("\n \t \r\nwin\tpower\r\nsecond line", "win power")]
    [InlineData("first\rsecond", "first")]
    [InlineData("first\U00002028second", "first")]
    [InlineData("a\vb c", "a b c")]
    public void The_first_line_that_holds_anything_is_taken_with_its_white_space_one_space(string? selection, string expected) =>
        Assert.Equal(expected, LaunchText.From(selection));

    /// <summary>A bidirectional override, a zero-width space and a bell are taken out; a non-joiner between two letters of Persian stays, and joiners between pictures.</summary>
    [Fact]
    public void Control_and_format_characters_are_taken_out_and_the_joiners_that_join_stay()
    {
        Assert.Equal("calc", LaunchText.From("\U0000202Ecalc\U0000200B"));
        Assert.Equal("CallAnn now", LaunchText.From("Call\U0000202EAnn\a now\U0000200B"));
        var persian = "\U00000646\U00000645\U000006CC\U0000200C\U0000062E\U00000648\U00000627\U00000647\U00000645";
        Assert.Equal(persian, LaunchText.From(persian));
        var family = "\U0001F468" + Joiner + "\U0001F469" + Joiner + "\U0001F467";
        Assert.Equal(family, LaunchText.From(family));
    }

    /// <summary>What is still unseen after the cleaning is written as DisplayText writes it, so that the field holds nothing unseen and unheard.</summary>
    [Fact]
    public void A_character_still_unseen_is_written_out()
    {
        Assert.Equal("a" + Written("200D") + "b", LaunchText.From("a" + Joiner + "b"));
        Assert.Equal("x" + Written("E000") + "y", LaunchText.From("x\U0000E000y"));
        Assert.Equal(DisplayText.Visible("x\U0000E000y"), LaunchText.From("x\U0000E000y"));
    }

    [Fact]
    public void A_long_line_is_cut_at_the_longest_length()
    {
        Assert.Equal(200, LaunchText.Longest);
        Assert.Equal(new string('x', LaunchText.Longest), LaunchText.From(new string('x', 5000) + "\nmore"));
        Assert.Equal(new string('a', 120), LaunchText.From(new string('a', 500), 120));
        Assert.Equal("word", LaunchText.From("word" + new string(' ', 10) + "tail", 8));
    }

    [Fact]
    public void A_cut_never_falls_inside_a_pair_or_a_written_code()
    {
        var paired = new string('a', LaunchText.Longest - 1) + "\U0001F600tail";
        Assert.Equal(new string('a', LaunchText.Longest - 1), LaunchText.From(paired));
        // A line already written out (the take's own, made one line again by an app's shorter cut) keeps its codes whole.
        var written = new string('a', 115) + Written("E000") + "b";
        Assert.Equal(new string('a', 115), LaunchText.From(written, 120));
    }

    /// <summary>The codes count toward the longest length: 150 unseen characters are written out and then cut, never 1200 characters of codes.</summary>
    [Theory]
    [InlineData(LaunchText.Longest, 25)]
    [InlineData(120, 15)]
    public void Unseen_characters_written_out_never_pass_the_longest_length(int longest, int codes)
    {
        var taken = LaunchText.From(new string(PrivateUse, 150), longest);
        Assert.Equal(string.Concat(Enumerable.Repeat(Written("E000"), codes)), taken);
        Assert.True(taken.Length <= longest);
    }

    /// <summary>A non-joiner the cut leaves joining nothing would be written out past the length: the cut is made shorter instead.</summary>
    [Fact]
    public void A_cut_that_leaves_a_character_unseen_at_the_end_is_made_shorter()
    {
        var persian = new string(Noon, LaunchText.Longest - 1) + "\U0000200C\U0000062Etail";
        Assert.Equal(new string(Noon, LaunchText.Longest - 2), LaunchText.From(persian));
    }

    /// <summary>A cut falls at a text element's boundary: a letter keeps its combining accent or goes with it.</summary>
    [Fact]
    public void A_cut_never_parts_a_letter_from_its_accent()
    {
        var accented = new string('a', LaunchText.Longest - 1) + "e\U00000301tail";
        Assert.Equal(new string('a', LaunchText.Longest - 1), LaunchText.From(accented));
    }

    /// <summary>A "‹" of the text itself is no written code: the cut does not go back to it.</summary>
    [Fact]
    public void An_opening_mark_of_the_text_is_no_written_code()
    {
        var marked = "\U00002039" + new string('a', 300) + "\U0000203A";
        Assert.Equal("\U00002039" + new string('a', LaunchText.Longest - 1), LaunchText.From(marked));
    }

    /// <summary>An app's own cleaning runs over the take's line again: a second pass changes nothing.</summary>
    [Fact]
    public void The_line_made_again_is_the_same_line()
    {
        var selections = new[]
        {
            "  win\tpower\nmore", "a" + Joiner + "b\U0000E000", new string('z', 400), "\U0001F468" + Joiner + "\U0001F469",
            new string(PrivateUse, 150), new string('a', 197) + "\U0000E000\U0000E000", new string(Noon, 199) + "\U0000200C\U0000062E",
        };
        foreach (var selection in selections)
        {
            foreach (var longest in new[] { LaunchText.Longest, 120 })
            {
                var once = LaunchText.From(selection, longest);
                Assert.Equal(once, LaunchText.From(once, longest));
            }
        }
    }
}
