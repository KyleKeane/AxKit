namespace AxKit.Core.Transcript;

/// <summary>
/// What an Up or Down key met in a transcript view, in numbers alone (axChatCloud's FR-13.2): measured by
/// <c>AxKit.Forms/TranscriptView</c> around the control's own handling of the key, and written to the log as one line
/// when the key is worth reading afterwards (<see cref="Reasons"/>), so that "Down read the same line" is read from the
/// log at the minute it happened instead of guessed (the maintainer's report of 2026-12-22). The line holds the fixed
/// words and numbers of <see cref="Line"/> and never a character of the conversation. Pure; <c>ArrowKeyNoteTests</c>.
/// </summary>
/// <param name="Down">Down, or else Up.</param>
/// <param name="WaitedMs">How long the key waited before the window handled it (<see cref="Waited"/>).</param>
/// <param name="HandledMs">How long the control's own handling of the key took.</param>
/// <param name="PositionBefore">The caret's character position before the key.</param>
/// <param name="PositionAfter">The caret's character position after the key.</param>
/// <param name="RowBefore">The control's row of the caret's position before the key, from 0.</param>
/// <param name="RowAfter">The control's row of the caret's position after the key, from 0.</param>
/// <param name="CaretRowBefore">The row the control itself says the caret is on before the key (its row of the caret, which at a wrapped row's end can be the row above the position's).</param>
/// <param name="CaretRowAfter">The same after the key.</param>
/// <param name="RowsBefore">The control's row count before the key.</param>
/// <param name="RowsAfter">The control's row count after the key.</param>
/// <param name="AtRowStartAfter">Whether the position after the key is the first position of its row.</param>
/// <param name="RowLengthBefore">The length of the caret's row before the key.</param>
/// <param name="RowLengthAfter">The length of the caret's row after the key.</param>
/// <param name="OutputHeld">Whether output was held back at the key.</param>
/// <param name="SinceUpdateMs">How long before the key the last update of the text ended; null when there was none.</param>
/// <param name="UpdateTookMs">How long that last update took.</param>
/// <param name="UpdateDuring">Whether an update of the text ran while the key was handled.</param>
/// <param name="TextLength">The text's length after the key.</param>
/// <param name="Breaks">Whether the mirror held reading breaks at the key.</param>
/// <param name="LinesBelow">How many transcript lines stood below the caret's line at the key; 0 on the last line.</param>
/// <param name="Jumped">Whether the view moved the caret itself (a jump, a find, the way back) since the Up or Down before this one.</param>
/// <param name="LineRow">The caret's row within its transcript line after the key, from 1.</param>
/// <param name="LineRows">How many rows of the control that line has after the key.</param>
/// <param name="LongestUpdateMs">How long the longest update of the text since the line before took.</param>
public sealed record ArrowKeyNote(
    bool Down,
    int WaitedMs,
    int HandledMs,
    int PositionBefore,
    int PositionAfter,
    int RowBefore,
    int RowAfter,
    int CaretRowBefore,
    int CaretRowAfter,
    int RowsBefore,
    int RowsAfter,
    bool AtRowStartAfter,
    int RowLengthBefore,
    int RowLengthAfter,
    bool OutputHeld,
    int? SinceUpdateMs,
    int UpdateTookMs,
    bool UpdateDuring,
    int TextLength,
    bool Breaks,
    int LinesBelow,
    bool Jumped,
    int LineRow,
    int LineRows,
    int LongestUpdateMs)
{
    /// <summary>A key that waited this long or longer, or whose handling took this long or longer, is worth a line: NVDA waits a short time for the caret after a key, then reads the row it is on.</summary>
    public const int WaitedAtLeastMs = 50;

    /// <summary>An update of the text that ended less than this long before the key is worth a line.</summary>
    public const int UpdateWithinMs = 300;

    /// <summary>
    /// How long a key waited: <paramref name="pressed"/> is the key message's own time and <paramref name="now"/> the
    /// clock now, both in milliseconds since Windows started, which wrap after 49 days (the difference is taken
    /// unchecked, so a wrap between the two reads as the time between; a message time ahead of the clock is no wait).
    /// </summary>
    public static int Waited(int pressed, int now) => Math.Max(0, unchecked(now - pressed));

    /// <summary>Why the key is worth a line, in the fixed words of the line; none when it is not.</summary>
    public IReadOnlyList<string> Reasons()
    {
        var reasons = new List<string>();
        if (WaitedMs >= WaitedAtLeastMs)
        {
            reasons.Add("waited");
        }

        if (HandledMs >= WaitedAtLeastMs)
        {
            reasons.Add("slow handling");
        }

        var couldMove = Down ? RowBefore < RowsBefore - 1 : RowBefore > 0;
        if (couldMove && RowAfter == RowBefore)
        {
            reasons.Add("same row");
        }

        if (!AtRowStartAfter)
        {
            reasons.Add("within a row");
        }

        if (UpdateDuring || SinceUpdateMs is < UpdateWithinMs)
        {
            reasons.Add("text updated");
        }

        return reasons;
    }

    /// <summary>
    /// The log line, every number named: <paramref name="keys"/> is the count of Up and Down keys since the line
    /// before, this one included, so that "1 of 400" can be said.
    /// </summary>
    public string Line(int keys) =>
        $"{(Down ? "Down" : "Up")}, 1 of {keys} Up and Down keys since the line before: waited {WaitedMs} ms, handled in {HandledMs} ms, " +
        $"position {PositionBefore} to {PositionAfter}, row {RowBefore} to {RowAfter}, rows {RowsBefore} to {RowsAfter}, " +
        $"caret row {CaretRowBefore} to {CaretRowAfter}, row start {YesNo(AtRowStartAfter)}, row length {RowLengthBefore} to {RowLengthAfter}, " +
        $"output held {YesNo(OutputHeld)}, last update {(SinceUpdateMs is { } since ? $"{since} ms before taking {UpdateTookMs} ms" : "none")}, " +
        $"update during {YesNo(UpdateDuring)}, longest update {LongestUpdateMs} ms, text {TextLength} characters, " +
        $"breaks {YesNo(Breaks)}, lines below {LinesBelow}, jumped {YesNo(Jumped)}, line row {LineRow} of {LineRows}; for {string.Join(", ", Reasons())}";

    /// <summary>A yes or no of the line.</summary>
    private static string YesNo(bool value) => value ? "yes" : "no";
}
