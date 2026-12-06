using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>The rule of <c>expect last</c> (docs/axKit/SPEC.md AX-7.14): the last word came after the last key and names the row the list rests on.</summary>
public sealed class LastWordTests
{
    [Fact]
    public void The_resting_row_said_after_the_last_key_holds()
    {
        Assert.True(LastWord.Rests("""{"word":"Yes, and don't ask again","at":900,"keyAt":850,"selected":"Yes, and don't ask again"}"""));
        // A hotkey window's words add the place to the row.
        Assert.True(LastWord.Rests("""{"word":"Notepad, 3 of 5","at":900,"keyAt":850,"selected":"Notepad"}"""));
    }

    [Fact]
    public void A_word_before_the_last_key_or_of_another_row_fails()
    {
        // Nothing said after the burst: the last word is from before it.
        Assert.False(LastWord.Rests("""{"word":"No","at":100,"keyAt":850,"selected":"Yes"}"""));
        // The row before the one landed on.
        Assert.False(LastWord.Rests("""{"word":"Two","at":900,"keyAt":850,"selected":"Three"}"""));
        Assert.False(LastWord.Rests("""{"word":"","at":900,"keyAt":850,"selected":"Three"}"""));
        Assert.False(LastWord.Rests("""{"error":"no list"}"""));
        Assert.False(LastWord.Rests("not json"));
    }

    [Fact]
    public void Only_the_whole_row_holds_never_a_part_of_it()
    {
        // The third look at K3, L3: "Yes" said while the list rests on "Yes, and don't ask again" is the answer before.
        Assert.False(LastWord.Rests("""{"word":"Yes","at":900,"keyAt":850,"selected":"Yes, and don't ask again"}"""));
        // A row whose name holds another's: "Notepad 2" is not "Notepad", with a place added or not.
        Assert.False(LastWord.Rests("""{"word":"Notepad 2, 3 of 5","at":900,"keyAt":850,"selected":"Notepad"}"""));
        Assert.False(LastWord.Rests("""{"word":"Notepad","at":900,"keyAt":850,"selected":"Notepad 2"}"""));
        // A word that only holds the row somewhere inside it.
        Assert.False(LastWord.Rests("""{"word":"Moved down: Cheese, 3 of 3","at":900,"keyAt":850,"selected":"Cheese"}"""));
    }

    [Fact]
    public void The_capture_logs_focus_lines_are_no_speech()
    {
        // The add-on logs every focus NVDA takes (tools/nvda-capture); the runner reads speech alone.
        Assert.Null(Speech.Heard("1764.123\tfocus\tYes\tfocused=yes"));
        Assert.Equal("Yes  2 of 5", Speech.Heard("1764.124\tspeak\tYes  2 of 5"));
        Assert.Equal("[cancel]", Speech.Heard("1764.125\tcancel\t"));
    }

    [Fact]
    public void A_refused_text_is_a_part_of_what_NVDA_said_and_a_single_character_the_whole_of_it()
    {
        // refuse spoken Done: any sentence that holds the word.
        Assert.True(Speech.Holds("Done. claude: ok", "done"));
        Assert.False(Speech.Holds("Responding", "Done"));

        // refuse spoken o: the letter NVDA says for a typed character, never the o inside a sentence.
        Assert.True(Speech.Holds("o", "o"));
        Assert.True(Speech.Holds("O", "o"));
        Assert.True(Speech.Holds(" o ", "o"));
        Assert.False(Speech.Holds("Output 1 Reply from Claude  heading level 1", "o"));
        Assert.False(Speech.Holds("[cancel]", "o"));
    }
}
