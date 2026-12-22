using System.Text.RegularExpressions;
using AxKit.Core.Transcript;

namespace AxKit.Tests;

/// <summary>
/// What an Up or Down key met in a transcript view (<see cref="ArrowKeyNote"/>, axChatCloud's FR-13.2): each reason
/// alone gives a log line and none gives none, so that a day of reading does not fill the log; and the line holds only
/// its fixed words and numbers, never a character of the conversation.
/// </summary>
public class ArrowKeyNoteTests
{
    /// <summary>A Down in the middle of the text that met nothing: a quick key, a row down, at a row's start, no update near.</summary>
    private static readonly ArrowKeyNote Plain = new(
        Down: true, WaitedMs: 5, HandledMs: 1, PositionBefore: 400, PositionAfter: 480, RowBefore: 10, RowAfter: 11,
        CaretRowBefore: 10, CaretRowAfter: 11, ShownOnRowBefore: true, ShownOnRowAfter: true, RowAboveLength: 70, RowsBefore: 50, RowsAfter: 50, AtRowStartAfter: true, RowLengthBefore: 80,
        RowLengthAfter: 75, OutputHeld: false, SinceUpdateMs: 5000, UpdateTookMs: 3, UpdateDuring: false, TextLength: 4000,
        Breaks: false, LinesBelow: 20, Jumped: false, LineRow: 2, LineRows: 3, LongestUpdateMs: 12);

    /// <summary>Every word the line may hold, the reasons' included; anything else would be a word of the conversation.</summary>
    private static readonly HashSet<string> FixedWords = new(StringComparer.Ordinal)
    {
        "Up", "Down", "of", "and", "keys", "since", "the", "line", "before", "waited", "ms", "handled", "in", "position",
        "to", "row", "rows", "caret", "start", "length", "output", "held", "last", "update", "taking", "none", "during",
        "text", "characters", "for", "yes", "no", "same", "within", "a", "updated", "slow", "handling", "longest",
        "breaks", "lines", "below", "jumped", "shown", "on", "its", "above", "not", "known",
    };

    [Fact]
    public void A_key_that_met_nothing_gives_no_line() =>
        Assert.Empty(Plain.Reasons());

    [Fact]
    public void A_key_that_waited_gives_a_line() =>
        Assert.Equal(["waited"], (Plain with { WaitedMs = ArrowKeyNote.WaitedAtLeastMs }).Reasons());

    [Fact]
    public void A_key_that_waited_less_gives_none() =>
        Assert.Empty((Plain with { WaitedMs = ArrowKeyNote.WaitedAtLeastMs - 1 }).Reasons());

    [Fact]
    public void A_key_whose_handling_took_long_gives_a_line() =>
        Assert.Multiple(
            () => Assert.Equal(["slow handling"], (Plain with { HandledMs = ArrowKeyNote.WaitedAtLeastMs }).Reasons()),
            () => Assert.Empty((Plain with { HandledMs = ArrowKeyNote.WaitedAtLeastMs - 1 }).Reasons()));

    [Fact]
    public void A_key_after_a_jump_with_breaks_on_the_last_line_gives_no_line_by_that_alone() =>
        Assert.Empty((Plain with { Jumped = true, Breaks = true, LinesBelow = 0, OutputHeld = true, LongestUpdateMs = 400 }).Reasons());

    [Fact]
    public void A_Down_that_stayed_on_its_row_above_the_last_gives_a_line() =>
        Assert.Equal(["same row"], (Plain with { RowAfter = Plain.RowBefore }).Reasons());

    [Fact]
    public void An_Up_that_stayed_on_its_row_below_the_first_gives_a_line() =>
        Assert.Equal(["same row"], (Plain with { Down = false, RowAfter = Plain.RowBefore }).Reasons());

    [Fact]
    public void A_key_that_stayed_where_it_had_nowhere_to_go_gives_none() =>
        Assert.Multiple(
            () => Assert.Empty((Plain with { RowBefore = 49, RowAfter = 49, RowsBefore = 50 }).Reasons()),
            () => Assert.Empty((Plain with { Down = false, RowBefore = 0, RowAfter = 0 }).Reasons()));

    /// <summary>
    /// The fault of 2026-12-22: the caret stood at a wrapped row's first position, shown at the end of the row above
    /// (the other place of the same index), and Down went along the position's own row. By the rows shown the key went
    /// one row down, so the line names where it started from, not "same row".
    /// </summary>
    [Fact]
    public void A_Down_from_the_end_of_the_row_above_along_the_row_gives_the_caret_shown_above() =>
        Assert.Equal(["caret shown on the row above", "within a row"],
            (Plain with { RowAfter = Plain.RowBefore, ShownOnRowBefore = false, AtRowStartAfter = false }).Reasons());

    [Fact]
    public void A_Down_from_where_End_left_the_caret_to_the_next_rows_end_is_no_same_row() =>
        Assert.Equal(["caret shown on the row above"], (Plain with { ShownOnRowBefore = false, ShownOnRowAfter = false }).Reasons());

    /// <summary>A Down whose position went to the next row's index but whose caret was shown at the end of its own row stayed on its row: the rows shown say so, the positions' rows would not.</summary>
    [Fact]
    public void A_Down_shown_at_the_end_of_its_own_row_is_the_same_row() =>
        Assert.Equal(["same row"], (Plain with { ShownOnRowAfter = false }).Reasons());

    [Fact]
    public void A_caret_shown_at_neither_place_is_taken_as_on_its_row() =>
        Assert.Empty((Plain with { ShownOnRowBefore = null, ShownOnRowAfter = null }).Reasons());

    [Fact]
    public void The_line_says_where_the_caret_was_shown_and_the_row_above() =>
        Assert.Contains(", caret shown on its row no to not known, row start yes, row length 80 to 75, row above length 70, ",
            (Plain with { ShownOnRowBefore = false, ShownOnRowAfter = null }).Line(1), StringComparison.Ordinal);

    [Fact]
    public void A_position_within_a_row_gives_a_line() =>
        Assert.Equal(["within a row"], (Plain with { AtRowStartAfter = false }).Reasons());

    [Fact]
    public void An_update_just_before_the_key_gives_a_line() =>
        Assert.Equal(["text updated"], (Plain with { SinceUpdateMs = ArrowKeyNote.UpdateWithinMs - 1 }).Reasons());

    [Fact]
    public void An_update_while_the_key_was_handled_gives_a_line() =>
        Assert.Equal(["text updated"], (Plain with { UpdateDuring = true }).Reasons());

    [Fact]
    public void An_update_long_before_or_none_gives_none() =>
        Assert.Multiple(
            () => Assert.Empty((Plain with { SinceUpdateMs = ArrowKeyNote.UpdateWithinMs }).Reasons()),
            () => Assert.Empty((Plain with { SinceUpdateMs = null }).Reasons()));

    [Fact]
    public void The_line_names_its_count_and_its_reasons()
    {
        var line = (Plain with { WaitedMs = 62, RowAfter = 10 }).Line(400);
        Assert.StartsWith("Down, 1 of 400 Up and Down keys since the line before: waited 62 ms, ", line, StringComparison.Ordinal);
        Assert.EndsWith("; for waited, same row", line, StringComparison.Ordinal);
    }

    [Fact]
    public void The_line_holds_no_word_that_is_not_its_own()
    {
        var notes = new[]
        {
            Plain with { WaitedMs = 62, HandledMs = 70, RowAfter = 10, AtRowStartAfter = false, UpdateDuring = true, OutputHeld = true },
            Plain with { Down = false, SinceUpdateMs = null, Breaks = true, Jumped = true },
            Plain with { ShownOnRowBefore = false, ShownOnRowAfter = null },
        };
        foreach (var note in notes)
        {
            var words = Regex.Matches(note.Line(7), "[^0-9 ,.:;]+").Select(match => match.Value);
            Assert.All(words, word => Assert.Contains(word, FixedWords));
        }
    }

    [Fact]
    public void The_wait_is_read_across_the_clocks_wrap_and_never_below_nothing() =>
        Assert.Multiple(
            () => Assert.Equal(16, ArrowKeyNote.Waited(1000, 1016)),
            () => Assert.Equal(10, ArrowKeyNote.Waited(int.MaxValue - 5, int.MinValue + 4)),
            () => Assert.Equal(0, ArrowKeyNote.Waited(1016, 1000)));
}
