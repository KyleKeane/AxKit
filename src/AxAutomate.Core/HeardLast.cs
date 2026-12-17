using System.Globalization;
using System.Text.RegularExpressions;

namespace AxAutomate.Core;

/// <summary>
/// One line of NVDA's capture log (tools/nvda-capture): when it was written (Unix time in milliseconds), its kind
/// (<c>speak</c>, <c>cancel</c>, <c>focus</c>) and its text; a focus line's text is the name and, after a tab, whether
/// the object held the focused state.
/// </summary>
public sealed record CaptureLine(long At, string Kind, string Text)
{
    /// <summary>A line of the log as the add-on writes it, <c>&lt;seconds.ms&gt;\t&lt;kind&gt;\t&lt;text&gt;</c>; null for a line of another shape.</summary>
    public static CaptureLine? Of(string line)
    {
        var parts = line.TrimEnd('\r').Split('\t', 3);
        if (parts.Length < 2 || !double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds))
        {
            return null;
        }

        return new CaptureLine((long)Math.Round(seconds * 1000), parts[1], parts.Length > 2 ? parts[2] : string.Empty);
    }
}

/// <summary>A key a step pressed and when (Unix time in milliseconds), for <see cref="HeardLast.Timeline"/>.</summary>
public sealed record KeyPress(long At, string Key);

/// <summary>
/// What <see cref="HeardLast.WrongRow"/> measured after a step's last key: how long a row other than the resting one was
/// being said (milliseconds; 0 when none was, or when <paramref name="ToTheEnd"/>, a wrong row being the last word), and
/// how many <c>speak</c> lines named another row.
/// </summary>
public sealed record WrongRowStretch(long Ms, bool ToTheEnd, int Rows);

/// <summary>
/// <c>expect last</c> with NVDA listening (docs/axKit/SPEC.md AX-7.14; the maintainer's report, confirmed by a
/// sighted friend: arrowing quickly through a question's answers, NVDA's last word was a row other than the one the
/// list rests on), pure: NVDA's last word is the last <c>speak</c> line of the capture log written after the last key
/// (<see cref="Utterance"/>), and it must name the row the list rests on and no other row of that list
/// (<see cref="Fault"/>). <see cref="Timeline"/> lays out the keys and the log's lines from the first key, the data a
/// repair is chosen from. Tested in <c>HeardLastTests</c>.
/// </summary>
public static class HeardLast
{
    /// <summary>The last <c>speak</c> line written at or after <paramref name="lastKeyAt"/>; null when NVDA said nothing after the last key.</summary>
    public static CaptureLine? Utterance(IReadOnlyList<CaptureLine> lines, long lastKeyAt) =>
        lines.LastOrDefault(line => line.Kind == "speak" && line.At >= lastKeyAt);

    /// <summary>
    /// Why NVDA's last word is not the row the list rests on; null when it is. The word must hold the resting row
    /// whole (a part of a word never counts: "Yes" is not in "Yesterday"), without regard to case or to how many spaces
    /// stand between words, NVDA's place in the list at its end ("2 of 5") aside; and it must hold no other row of the
    /// list, unless that row is itself a part of the resting row: an answer "Yes" is inside "Yes, and do not ask
    /// again", so a word that says the longer answer while the list rests on "Yes" names the row before or after.
    /// </summary>
    public static string? Fault(string? utterance, string resting, IReadOnlyList<string> rows)
    {
        if (utterance is null)
        {
            return "NVDA said nothing after the last key";
        }

        var row = Plain(resting);
        if (row.Length == 0)
        {
            return "the list rests on no row";
        }

        var said = WithoutPlace(Plain(utterance));
        if (!HoldsWhole(said, row))
        {
            return $"NVDA's last word, \"{utterance}\", does not name the row the list rests on, \"{resting}\"";
        }

        var other = OtherRow(said, row, rows);
        return other is null
            ? null
            : $"NVDA's last word, \"{utterance}\", names another row, \"{other}\", beside the row the list rests on, \"{resting}\"";
    }

    /// <summary>
    /// Whether the words name a row of the list other than the resting one: beside the resting row, as
    /// <see cref="Fault"/> judges it (a row inside the resting row is no other then); without the resting row, any
    /// other row held whole, "Yes" said while the list rests on "Yes, and do not ask again" among them.
    /// </summary>
    private static bool NamesOtherRow(string utterance, string resting, IReadOnlyList<string> rows)
    {
        var said = WithoutPlace(Plain(utterance));
        var row = Plain(resting);
        if (row.Length > 0 && HoldsWhole(said, row))
        {
            return OtherRow(said, row, rows) is not null;
        }

        return rows.Any(candidate => Plain(candidate) is { Length: > 0 } plain
            && !plain.Equals(row, StringComparison.OrdinalIgnoreCase)
            && HoldsWhole(said, plain));
    }

    /// <summary>The longest row of the list, other than the resting row and not a part of it, that the words (plain, without NVDA's place) hold whole; null when none.</summary>
    private static string? OtherRow(string said, string row, IReadOnlyList<string> rows) =>
        rows
            .Where(candidate => Plain(candidate) is { Length: > 0 } plain
                && !plain.Equals(row, StringComparison.OrdinalIgnoreCase)
                && HoldsWhole(said, plain)
                && !HoldsWhole(row, plain))
            .OrderByDescending(candidate => candidate.Length)
            .FirstOrDefault();

    /// <summary>
    /// Why NVDA's last word was not heard whole; null when nothing cut it. NVDA cuts its speech at a key and at a
    /// focus it takes, and the log has a <c>cancel</c> line for each cut: one written after the last word (later in
    /// the log, no key of the run after it) means NVDA began the row and stopped, and said nothing more.
    /// </summary>
    public static string? Cut(IReadOnlyList<CaptureLine> lines, long lastKeyAt)
    {
        var last = -1;
        for (var i = 0; i < lines.Count; i++)
        {
            if (lines[i].Kind == "speak" && lines[i].At >= lastKeyAt)
            {
                last = i;
            }
        }

        return last >= 0 && lines.Skip(last + 1).Any(line => line.Kind == "cancel")
            ? $"NVDA cut its last word, \"{lines[last].Text}\", off after starting it and said nothing more"
            : null;
    }

    /// <summary>
    /// How long NVDA was saying a row other than the resting one after the last key, and how often, as data that
    /// judges nothing yet (the maintainer's report that the list "is not keeping pace with my arrow keys"; measured with
    /// the step <c>hold</c>, docs/axKit/automation.md section 3). <see cref="WrongRowStretch.Ms"/>: from the first
    /// <c>speak</c> line at or after <paramref name="lastKeyAt"/> that does not name the resting row (by
    /// <see cref="Fault"/>'s matching) to the next <c>speak</c> line that does; 0 when there is none, and
    /// <see cref="WrongRowStretch.ToTheEnd"/> when no line naming it came after (a wrong row is the last word).
    /// <see cref="WrongRowStretch.Rows"/>: how many <c>speak</c> lines after the last key named another row of the list.
    /// </summary>
    public static WrongRowStretch WrongRow(IReadOnlyList<CaptureLine> lines, long lastKeyAt, string resting, IReadOnlyList<string> rows)
    {
        var spoken = lines.Where(line => line.Kind == "speak" && line.At >= lastKeyAt).ToList();
        var count = spoken.Count(line => NamesOtherRow(line.Text, resting, rows));
        var first = spoken.FindIndex(line => Fault(line.Text, resting, rows) is not null);
        if (first < 0)
        {
            return new WrongRowStretch(0, false, count);
        }

        var right = spoken.Skip(first + 1).FirstOrDefault(line => Fault(line.Text, resting, rows) is null);
        return right is null
            ? new WrongRowStretch(0, true, count)
            : new WrongRowStretch(right.At - spoken[first].At, false, count);
    }

    /// <summary>The words of a line of the timeline that gives <see cref="WrongRow"/>, before its measure.</summary>
    public const string WrongRowWords = "wrong row after the last key: ";

    /// <summary>Its measure when no wrong row was said after the last key.</summary>
    public const string NoWrongRow = "none";

    /// <summary>Its measure when a wrong row was said and the resting row never after it: a wrong row was the last word.</summary>
    public const string WrongToTheEnd = "to the end";

    /// <summary>The timeline's line of <see cref="WrongRow"/>: "wrong row after the last key: 212 ms, 2 rows", "... to the end, 1 row", "... none".</summary>
    public static string WrongRowLine(WrongRowStretch stretch)
    {
        if (stretch.Ms == 0 && !stretch.ToTheEnd && stretch.Rows == 0)
        {
            return WrongRowWords + NoWrongRow;
        }

        var length = stretch.ToTheEnd ? WrongToTheEnd : stretch.Ms.ToString(CultureInfo.InvariantCulture) + " ms";
        return $"{WrongRowWords}{length}, {stretch.Rows.ToString(CultureInfo.InvariantCulture)} {(stretch.Rows == 1 ? "row" : "rows")}";
    }

    /// <summary>
    /// The timeline of a step's keys and of what NVDA logged from the first key on, one line each in the order of time
    /// (a key before a log line of the same millisecond), each with its milliseconds after the first key: "+120 ms
    /// key down", "+165 ms speak file-03.txt  3 of 12", "+166 ms cancel", "+170 ms focus file-03.txt (focused=yes)";
    /// then the row the list rests on, the wrong row after the last key (<see cref="WrongRowLine"/>) and NVDA's last
    /// word with its milliseconds after the last key.
    /// </summary>
    public static IReadOnlyList<string> Timeline(IReadOnlyList<KeyPress> keys, IReadOnlyList<CaptureLine> lines, string resting, IReadOnlyList<string> rows)
    {
        if (keys.Count == 0)
        {
            return [];
        }

        var first = keys[0].At;
        var entries = keys.Select(key => (key.At, Order: 0, Text: "key " + key.Key))
            .Concat(lines.Where(line => line.At >= first).Select(line => (line.At, Order: 1, Text: LineText(line))))
            .OrderBy(entry => entry.At)
            .ThenBy(entry => entry.Order)
            .Select(entry => $"+{(entry.At - first).ToString(CultureInfo.InvariantCulture)} ms {entry.Text}")
            .ToList();
        entries.Add("rests on: " + resting);
        entries.Add(WrongRowLine(WrongRow(lines, keys[^1].At, resting, rows)));
        entries.Add(LastWordLine(keys, lines));
        return entries;
    }

    /// <summary>NVDA's last word after the last key and when, as the one line of a pass: "NVDA's last word: "file-06.txt  6 of 12", 140 ms after the last key".</summary>
    public static string LastWordLine(IReadOnlyList<KeyPress> keys, IReadOnlyList<CaptureLine> lines)
    {
        var last = keys.Count == 0 ? 0 : keys[^1].At;
        return Utterance(lines, last) is { } word
            ? $"NVDA's last word: \"{word.Text}\", {(word.At - last).ToString(CultureInfo.InvariantCulture)} ms after the last key"
            : "NVDA's last word: none after the last key";
    }

    private static string LineText(CaptureLine line) => line.Kind switch
    {
        "focus" => "focus " + line.Text.Replace("\t", " (", StringComparison.Ordinal) + (line.Text.Contains('\t') ? ")" : string.Empty),
        "cancel" => "cancel",
        _ => (line.Kind + " " + line.Text).TrimEnd(),
    };

    /// <summary>The text with each run of white space one space, and none at either end.</summary>
    private static string Plain(string text) => Regex.Replace(text, @"\s+", " ").Trim();

    /// <summary>The text without NVDA's place in the list at its end, " 2 of 5".</summary>
    private static string WithoutPlace(string text) => Regex.Replace(text, @" \d+ of \d+$", string.Empty);

    /// <summary>Whether <paramref name="part"/> stands in <paramref name="text"/> as words of its own, without regard to case: no letter or digit right before or after it.</summary>
    private static bool HoldsWhole(string text, string part)
    {
        for (var at = text.IndexOf(part, StringComparison.OrdinalIgnoreCase); at >= 0; at = text.IndexOf(part, at + 1, StringComparison.OrdinalIgnoreCase))
        {
            var end = at + part.Length;
            if ((at == 0 || !char.IsLetterOrDigit(text[at - 1])) && (end == text.Length || !char.IsLetterOrDigit(text[end])))
            {
                return true;
            }
        }

        return false;
    }
}
