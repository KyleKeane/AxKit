using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>
/// <c>expect last</c> with NVDA listening (docs/axKit/SPEC.md AX-7.14): NVDA's last word after the last key names the
/// row the list rests on and no other row of it, and the timeline lays out the keys and the capture log from the
/// first key. Plain strings in, as the capture log and the channel's <c>list</c> give them.
/// </summary>
public sealed class HeardLastTests
{
    private static readonly string[] Answers =
    [
        "1. Yes",
        "2. Yes, and do not ask again for edits to files in this folder during this session",
        "3. No, and tell Claude what to do differently",
    ];

    [Fact]
    public void The_capture_logs_lines_are_read_with_their_time_in_milliseconds()
    {
        Assert.Equal(new CaptureLine(1764000000123, "speak", "Yes  2 of 5"), CaptureLine.Of("1764000000.123\tspeak\tYes  2 of 5"));
        Assert.Equal(new CaptureLine(1764000000124, "cancel", string.Empty), CaptureLine.Of("1764000000.124\tcancel\t"));
        Assert.Equal(new CaptureLine(1764000000125, "focus", "Yes\tfocused=yes"), CaptureLine.Of("1764000000.125\tfocus\tYes\tfocused=yes\r"));
        Assert.Null(CaptureLine.Of("not a line of the log"));
    }

    [Fact]
    public void The_last_word_is_the_last_speech_after_the_last_key()
    {
        CaptureLine[] lines =
        [
            new(1000, "speak", "One"),
            new(1100, "speak", "Two"),
            new(1150, "cancel", string.Empty),
            new(1160, "focus", "Three\tfocused=yes"),
            new(1170, "speak", "Three"),
        ];
        Assert.Equal("Three", HeardLast.Utterance(lines, 1120)?.Text);
        // A word said before the last key is not the last word after it.
        Assert.Null(HeardLast.Utterance(lines, 1200));
    }

    [Fact]
    public void A_last_word_that_NVDA_cut_off_and_did_not_say_again_fails()
    {
        CaptureLine[] heard =
        [
            new(1000, "cancel", string.Empty),
            new(1010, "focus", "Three\tfocused=yes"),
            new(1020, "speak", "Three"),
        ];
        // A cut before the word is the cut of what came before it: the word itself was heard.
        Assert.Null(HeardLast.Cut(heard, 990));
        CaptureLine[] cut = [.. heard, new(1060, "focus", "Three\tfocused=yes"), new(1061, "cancel", string.Empty)];
        Assert.Contains("\"Three\"", HeardLast.Cut(cut, 990), StringComparison.Ordinal);
        // Said again after the cut, it was heard.
        Assert.Null(HeardLast.Cut([.. cut, new(1070, "speak", "Three")], 990));
        // Nothing said after the last key is Fault's to say, not a cut.
        Assert.Null(HeardLast.Cut(heard, 2000));
    }

    [Fact]
    public void The_resting_row_said_whole_passes_with_NVDAs_place_after_it()
    {
        Assert.Null(HeardLast.Fault("1. Yes  1 of 3", Answers[0], Answers));
        Assert.Null(HeardLast.Fault(Answers[1] + "  2 of 3", Answers[1], Answers));
        // Case and the spaces between words aside; the list's name before the row, as NVDA says it on entering it.
        Assert.Null(HeardLast.Fault("Answers  list  3.  no, and tell Claude what to do differently  3 of 3", Answers[2], Answers));
        // A hotkey window's own words add its place after a comma.
        Assert.Null(HeardLast.Fault("Notepad, 3 of 5", "Notepad", ["Notepad", "Notepad 2", "Paint"]));
        // A shorter row inside the resting row is no other row.
        Assert.Null(HeardLast.Fault("Notepad 2  2 of 3", "Notepad 2", ["Notepad", "Notepad 2", "Paint"]));
    }

    [Fact]
    public void A_word_of_another_row_fails()
    {
        // The row before the one landed on.
        Assert.NotNull(HeardLast.Fault("1. Yes  1 of 3", Answers[1], Answers));
        // Nothing said after the last key.
        Assert.Equal("NVDA said nothing after the last key", HeardLast.Fault(null, Answers[0], Answers));
        // No row selected.
        Assert.Equal("the list rests on no row", HeardLast.Fault("1. Yes", string.Empty, Answers));
        // Only a part of a word: "Yes" is not in "Yesterday".
        Assert.NotNull(HeardLast.Fault("Yesterday", "Yes", ["Yes", "No"]));
    }

    [Fact]
    public void A_word_that_holds_the_resting_row_inside_a_longer_row_fails()
    {
        // The answer "Yes" is inside "Yes, and do not ask again": a word that says the longer answer names that row,
        // not the one the list rests on, though it holds "Yes" whole.
        string[] rows = ["Yes", "Yes, and do not ask again", "No"];
        var fault = HeardLast.Fault("Yes, and do not ask again  2 of 3", "Yes", rows);
        Assert.NotNull(fault);
        Assert.Contains(rows[1], fault, StringComparison.Ordinal);
        Assert.Null(HeardLast.Fault("Yes  1 of 3", "Yes", rows));
        // A word that names two rows names another beside the one landed on.
        Assert.NotNull(HeardLast.Fault("Yes No", "Yes", rows));
    }

    [Fact]
    public void The_timeline_lays_out_keys_and_log_lines_from_the_first_key()
    {
        KeyPress[] keys = [new(1000, "down"), new(1120, "down"), new(1240, "down")];
        CaptureLine[] lines =
        [
            new(990, "speak", "before the keys"),
            new(1050, "focus", "file-02.txt\tfocused=yes"),
            new(1060, "speak", "file-02.txt  2 of 12"),
            new(1120, "cancel", string.Empty),
            new(1300, "speak", "file-03.txt  3 of 12"),
        ];
        Assert.Equal(
            [
                "+0 ms key down",
                "+50 ms focus file-02.txt (focused=yes)",
                "+60 ms speak file-02.txt  2 of 12",
                "+120 ms key down",
                "+120 ms cancel",
                "+240 ms key down",
                "+300 ms speak file-03.txt  3 of 12",
                "rests on: file-04.txt",
                HeardLast.WrongRowLine(new WrongRowStretch(0, true, 1)),
                "NVDA's last word: \"file-03.txt  3 of 12\", 60 ms after the last key",
            ],
            HeardLast.Timeline(keys, lines, "file-04.txt", Files));
        Assert.Equal("NVDA's last word: none after the last key", HeardLast.LastWordLine(keys, [lines[0]]));
        Assert.Empty(HeardLast.Timeline([], lines, "file-04.txt", Files));
    }

    private static readonly string[] Files = ["file-02.txt", "file-03.txt", "file-04.txt"];

    [Fact]
    public void A_wrong_row_after_the_last_key_is_measured_until_the_resting_row_is_said()
    {
        CaptureLine[] lines =
        [
            // Before the last key: not counted.
            new(900, "speak", Answers[0]),
            new(1000, "speak", Answers[0] + "  1 of 3"),
            new(1050, "cancel", string.Empty),
            new(1100, "speak", Answers[2] + "  3 of 3"),
            new(1212, "speak", Answers[1] + "  2 of 3"),
        ];
        Assert.Equal(new WrongRowStretch(212, false, 2), HeardLast.WrongRow(lines, 950, Answers[1], Answers));
        // The resting row said first, a wrong row after it: measured from the wrong row to the end.
        Assert.Equal(new WrongRowStretch(0, true, 1), HeardLast.WrongRow([new(1000, "speak", Answers[1]), new(1100, "speak", Answers[0])], 950, Answers[1], Answers));
        // Only the resting row said, or nothing at all.
        Assert.Equal(new WrongRowStretch(0, false, 0), HeardLast.WrongRow([new(1000, "speak", Answers[1] + "  2 of 3")], 950, Answers[1], Answers));
        Assert.Equal(new WrongRowStretch(0, false, 0), HeardLast.WrongRow([], 950, Answers[1], Answers));
        // A row inside the resting row ("Yes" in "Yes, and do not ask again") is no other row.
        string[] rows = ["Yes", "Yes, and do not ask again", "No"];
        Assert.Equal(new WrongRowStretch(30, false, 1), HeardLast.WrongRow([new(1000, "speak", "Yes  1 of 3"), new(1030, "speak", "Yes, and do not ask again  2 of 3")], 950, rows[1], rows));
    }

    [Fact]
    public void The_wrong_rows_line_gives_its_measure_none_or_to_the_end()
    {
        Assert.Equal(HeardLast.WrongRowWords + HeardLast.NoWrongRow, HeardLast.WrongRowLine(new WrongRowStretch(0, false, 0)));
        Assert.Equal(HeardLast.WrongRowWords + "212 ms, 2 rows", HeardLast.WrongRowLine(new WrongRowStretch(212, false, 2)));
        Assert.Equal(HeardLast.WrongRowWords + HeardLast.WrongToTheEnd + ", 1 row", HeardLast.WrongRowLine(new WrongRowStretch(0, true, 1)));
    }
}
