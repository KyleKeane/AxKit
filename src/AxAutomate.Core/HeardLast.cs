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

        var other = rows
            .Where(candidate => Plain(candidate) is { Length: > 0 } plain
                && !plain.Equals(row, StringComparison.OrdinalIgnoreCase)
                && HoldsWhole(said, plain)
                && !HoldsWhole(row, plain))
            .OrderByDescending(candidate => candidate.Length)
            .FirstOrDefault();
        return other is null
            ? null
            : $"NVDA's last word, \"{utterance}\", names another row, \"{other}\", beside the row the list rests on, \"{resting}\"";
    }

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
    /// The timeline of a step's keys and of what NVDA logged from the first key on, one line each in the order of time
    /// (a key before a log line of the same millisecond), each with its milliseconds after the first key: "+120 ms
    /// key down", "+165 ms speak file-03.txt  3 of 12", "+166 ms cancel", "+170 ms focus file-03.txt (focused=yes)";
    /// then the row the list rests on and NVDA's last word with its milliseconds after the last key.
    /// </summary>
    public static IReadOnlyList<string> Timeline(IReadOnlyList<KeyPress> keys, IReadOnlyList<CaptureLine> lines, string resting)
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
