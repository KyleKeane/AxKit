using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// docs/axKit/SPEC.md AX-7.3d: after the user's own Copy or Cut of selected text, the word and how the text begins,
/// "Copied: The quick brown fox, and 40 more words."; the bare word in a sensitive app. The words are compared
/// against the class's constants, never retyped.
/// </summary>
public sealed class CopySaidTests
{
    private const string Copied = CopySaid.Copied;
    private const string Cut = CopySaid.Cut;

    [Fact]
    public void The_first_four_words_and_the_count_of_the_rest()
    {
        var text = "The quick brown fox " + string.Join(' ', Enumerable.Repeat("word", 40));
        Assert.Equal($"{Copied}: The quick brown fox, and 40 more words.", CopySaid.Line(Copied, text, sensitive: false));
    }

    [Fact]
    public void Four_words_or_fewer_are_said_whole_with_no_count()
    {
        Assert.Equal($"{Cut}: one two.", CopySaid.Line(Cut, "one two", sensitive: false));
        Assert.Equal($"{Copied}: alpha beta gamma delta.", CopySaid.Line(Copied, "alpha beta gamma delta", sensitive: false));
        Assert.Equal($"{Copied}: word.", CopySaid.Line(Copied, "word", sensitive: false));
    }

    [Fact]
    public void A_text_that_ends_its_own_sentence_gets_no_second_full_stop()
    {
        Assert.Equal($"{Copied}: The end.", CopySaid.Line(Copied, "The end.", sensitive: false));
        Assert.Equal($"{Cut}: Is it there?", CopySaid.Line(Cut, "Is it there?", sensitive: false));
        Assert.Equal($"{Copied}: Stop!", CopySaid.Line(Copied, "Stop!\r\n", sensitive: false));
        // Past four words the count ends the line, whatever the fourth word ends in.
        Assert.Equal($"{Copied}: One. Two. Three. Four., and 1 more word.", CopySaid.Line(Copied, "One. Two. Three. Four. Five.", sensitive: false));
    }

    [Fact]
    public void One_word_more_is_one_more_word()
    {
        Assert.Equal($"{Copied}: alpha beta gamma delta, and 1 more word.", CopySaid.Line(Copied, "alpha beta gamma delta epsilon", sensitive: false));
        Assert.Equal($"{Copied}: alpha beta gamma delta, and 2 more words.", CopySaid.Line(Copied, "alpha beta gamma delta epsilon zeta", sensitive: false));
    }

    [Fact]
    public void Words_are_runs_between_spaces_tabs_and_line_breaks()
    {
        Assert.Equal($"{Copied}: one two three four, and 1 more word.", CopySaid.Line(Copied, "  one\ttwo\r\n\r\nthree   four\nfive\r\n", sensitive: false));
        // Punctuation belongs to its word: "a," is one word, joined to the next by a single space.
        Assert.Equal($"{Cut}: a, b.", CopySaid.Line(Cut, "a,\t\tb", sensitive: false));
    }

    [Fact]
    public void A_text_without_a_word_says_so()
    {
        Assert.Equal($"{Copied}: {CopySaid.NoWords}.", CopySaid.Line(Copied, "\r\n\r\n", sensitive: false));
        Assert.Equal($"{Cut}: {CopySaid.NoWords}.", CopySaid.Line(Cut, "  \t ", sensitive: false));
    }

    [Fact]
    public void A_long_word_is_cut_at_the_most_characters_and_the_rest_still_counted()
    {
        var token = new string('x', 200);
        Assert.Equal($"{Copied}: {token[..CopySaid.MostCharacters]}.", CopySaid.Line(Copied, token, sensitive: false));

        // The count is of the words after the first four all the same.
        var line = CopySaid.Line(Copied, $"{token} b c d e f", sensitive: false);
        Assert.Equal($"{Copied}: {token[..CopySaid.MostCharacters]}, and 2 more words.", line);
    }

    [Fact]
    public void Four_words_longer_together_than_the_most_are_cut_there()
    {
        var word = new string('w', 20);
        var text = $"{word} {word} {word} {word} tail";
        var joined = $"{word} {word} {word} {word}";
        Assert.True(joined.Length > CopySaid.MostCharacters);
        var said = joined[..CopySaid.MostCharacters].TrimEnd();
        Assert.Equal($"{Copied}: {said}, and 1 more word.", CopySaid.Line(Copied, text, sensitive: false));
    }

    [Theory]
    [InlineData("The quick brown fox jumps over the lazy dog")]
    [InlineData("secret")]
    [InlineData("")]
    public void A_sensitive_app_says_the_word_alone(string text)
    {
        Assert.Equal(Copied + ".", CopySaid.Line(Copied, text, sensitive: true));
        Assert.Equal(Cut + ".", CopySaid.Line(Cut, text, sensitive: true));
    }

    [Fact]
    public void The_numbers_are_those_of_the_specification()
    {
        Assert.Equal(4, CopySaid.FirstWords);
        Assert.Equal(60, CopySaid.MostCharacters);
    }
}
