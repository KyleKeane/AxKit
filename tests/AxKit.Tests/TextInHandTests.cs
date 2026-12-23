using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// <see cref="TextInHand"/> (docs/axTemplate/SPEC.md TP-4.9, TP-D11): the text the keys that start from the text take,
/// what it makes of the search field, the word at the caret, what the search takes and says, and the log's line of a take.
/// </summary>
public sealed class TextInHandTests
{
    // ---- the text in hand and the search field (TP-4.9) ----

    [Fact]
    public void A_text_of_one_line_goes_into_the_field_without_its_blanks()
    {
        var inHand = TextInHand.From("  intro ")!;
        Assert.Equal("intro", inHand.Text);
        Assert.Equal("intro", inHand.FieldText);
        Assert.False(inHand.HasLines);
        // The blanks stand around what is put in its place.
        Assert.Equal("  Introduction ", inHand.Around("Introduction"));
        // What its place must read back as before it is pasted over (TP-4.10): the text as it was taken.
        Assert.Equal("  intro ", inHand.Whole);
    }

    [Fact]
    public void A_text_of_several_lines_leaves_the_field_empty_and_is_kept_whole()
    {
        var inHand = TextInHand.From("first line\r\nsecond line\r\n")!;
        Assert.True(inHand.HasLines);
        Assert.Equal(string.Empty, inHand.FieldText);
        Assert.Equal("first line\r\nsecond line", inHand.Text);
        Assert.Equal("\r\n", inHand.Trail);
        Assert.Equal("first line\r\nsecond line\r\n", inHand.Whole);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\r\n\t")]
    public void Blanks_alone_or_nothing_are_no_text_in_hand(string? taken) => Assert.Null(TextInHand.From(taken));

    // ---- the word at the caret (TP-4.9) ----

    [Theory]
    // The caret inside a word: back to its start, on to its end.
    [InlineData("Dear fri", "end, thanks", 3, 3)]
    // Right after a word, the next character a blank: that word.
    [InlineData("say intro", " now", 5, 0)]
    // At the end of the text.
    [InlineData("intro", "", 5, 0)]
    // Right before a word, after a blank: that word.
    [InlineData("say ", "intro now", 0, 5)]
    // Between two blanks: none.
    [InlineData("say ", " now", 0, 0)]
    // A comma right before the caret: no word touches it.
    [InlineData("hello,", " you", 0, 0)]
    // A hyphen and an apostrophe between letters are part of the word; at its end they are not.
    [InlineData("an e-ma", "il here", 4, 2)]
    [InlineData("don'", "t", 4, 1)]
    [InlineData("well-", " said", 0, 0)]
    [InlineData("snake_ca", "se", 8, 2)]
    public void The_word_at_the_caret_is_the_one_it_is_in_or_just_after(string before, string after, int back, int forward) =>
        Assert.Equal((back, forward), TextInHand.WordAt(before, after));

    // ---- what the search takes and what it says (TP-4.9, TP-D11) ----

    [Fact]
    public void The_search_takes_the_selection_alone_and_the_other_keys_the_word_where_nothing_is_selected()
    {
        Assert.False(TextInHand.LooksForWord(TextInHand.Taking.SelectionAlone, string.Empty));
        Assert.False(TextInHand.LooksForWord(TextInHand.Taking.SelectionAlone, "intro"));
        Assert.True(TextInHand.LooksForWord(TextInHand.Taking.SelectionOrWord, string.Empty));
        Assert.False(TextInHand.LooksForWord(TextInHand.Taking.SelectionOrWord, "intro"));
    }

    [Fact]
    public void Several_lines_say_how_many_were_taken_and_one_line_says_nothing()
    {
        Assert.Equal("3 lines taken: the template you choose goes in in their place", TextInHand.From("one\r\ntwo\r\nthree\r\n")!.SaidAsShown);
        Assert.Null(TextInHand.From(" intro ")!.SaidAsShown);
    }

    [Fact]
    public void The_log_line_of_a_take_says_whether_and_how_long_never_the_text()
    {
        Assert.Equal("A text in hand taken through UI Automation in 42 ms", TextInHand.TakeLine(taken: true, 42));
        Assert.Equal("No text taken in 7 ms", TextInHand.TakeLine(taken: false, 7));
    }
}
