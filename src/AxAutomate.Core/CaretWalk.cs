using System.Globalization;
using System.Text.Json;

namespace AxAutomate.Core;

/// <summary>
/// One read of the focused text control through the channel's <c>text</c>: when, in milliseconds after the walk began;
/// the caret's line, from 0; how many lines the text has; and its last lines, 60 at most, as the channel gives them.
/// <paramref name="Focused"/> is the caret's line as the channel's <c>focus</c> gives it, read after the text when the
/// caret's line is not among the last lines (<see cref="WithFocus"/>).
/// </summary>
public sealed record WalkRead(long At, int Caret, int Count, IReadOnlyList<string> Lines, string? Focused = null)
{
    /// <summary>The text of a line by its index, or null when the line is not among those read.</summary>
    public string? LineAt(int index)
    {
        var first = Count - Lines.Count;
        return index >= first && index < Count ? Lines[index - first] : null;
    }

    /// <summary>The text of the caret's line: among the lines read, else as the channel's <c>focus</c> gave it; null when neither holds it.</summary>
    public string? CaretText => LineAt(Caret) ?? Focused;

    /// <summary>The read with the caret's line from the channel's answer to <c>focus</c> (its <c>value</c>); the read as it was for any other answer.</summary>
    public WalkRead WithFocus(string answer)
    {
        try
        {
            using var document = JsonDocument.Parse(answer);
            return document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty("value", out var value) && value.ValueKind == JsonValueKind.String
                ? this with { Focused = value.GetString() }
                : this;
        }
        catch (JsonException)
        {
            return this;
        }
    }

    /// <summary>Whether another read shows the same text: as many lines, and the same last lines.</summary>
    public bool SameText(WalkRead other) => Count == other.Count && Lines.SequenceEqual(other.Lines, StringComparer.Ordinal);

    /// <summary>The channel's answer to <c>text</c> as a read; null for any other answer (the focus is not in a text control).</summary>
    public static WalkRead? Of(string answer, long at)
    {
        try
        {
            using var document = JsonDocument.Parse(answer);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("lines", out var lines) || lines.ValueKind != JsonValueKind.Array
                || !root.TryGetProperty("caretLine", out var caret) || !caret.TryGetInt32(out var caretLine)
                || !root.TryGetProperty("count", out var count) || !count.TryGetInt32(out var lineCount))
            {
                return null;
            }

            return new WalkRead(at, caretLine, lineCount, [.. lines.EnumerateArray().Select(line => line.GetString() ?? string.Empty)]);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>
/// What a step <c>walk &lt;ms&gt; &lt;presses&gt; &lt;key&gt; ... [| &lt;start of a landing line&gt;]</c> asks: the milliseconds from
/// one press to the next, how many presses, the keys taken in turn, and for the letters the start of the line each must
/// land on.
/// </summary>
public sealed record WalkPlan(int Pace, int Presses, IReadOnlyList<string> Keys, string? Lands)
{
    /// <summary>The most presses one step makes: a minute and more at a person's pace.</summary>
    public const int MaxPresses = 1000;

    /// <summary>The plan of a step's words after <c>walk</c>, or null when they are not one (<see cref="ScriptLines.BadNumber"/> says so before a run).</summary>
    public static WalkPlan? Parse(string rest)
    {
        var bar = rest.IndexOf('|');
        var lands = bar < 0 ? null : rest[(bar + 1)..].Trim();
        var words = (bar < 0 ? rest : rest[..bar]).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length < 3
            || !int.TryParse(words[0], NumberStyles.None, CultureInfo.InvariantCulture, out var pace) || pace < 1
            || !int.TryParse(words[1], NumberStyles.None, CultureInfo.InvariantCulture, out var presses) || presses is < 1 or > MaxPresses
            || lands is { Length: 0 }
            || !words[2..].All(CaretWalk.Walks))
        {
            return null;
        }

        return new WalkPlan(pace, presses, words[2..], lands);
    }
}

/// <summary>
/// One press of a walk, judged: its number from 1, its key, when it went (ms after the walk began), the caret's line
/// before and after it, the line it should have landed on when that could be told, whether it moved as it should, how
/// it was judged (<see cref="CaretWalk.ByText"/>, <see cref="CaretWalk.ByNumber"/>, <see cref="CaretWalk.ByDirection"/>,
/// <see cref="CaretWalk.NotJudged"/>), the last change of the text before it (ms before the press, from the read that
/// saw it to the read before that, null when none came), and whether the text changed between the read before the
/// press and the read after it.
/// </summary>
public sealed record WalkPress(int Number, string Key, long At, int From, int To, int? Expected, bool Moved, string Judged, (long Seen, long Before)? LastChange, bool ChangeDuring);

/// <summary>
/// The judge of the step <c>walk</c> (docs/axKit/automation.md section 2), pure: the reads of the focused text control
/// before and after each press and between the presses, and what the window said meanwhile, made into numbers. The
/// maintainer's report of 2026-12-20: in the conversation, Down now and then read the same line again, most likely
/// while output arrived. A press of Up or Down moves the caret by exactly one line, onto the text that was the line
/// before or after it; Page Up and Page Down by the same number of lines each time (learned from the key's first
/// press), to the very start or end at most; a letter (a quick key) to the first line in its direction that starts with
/// the plan's text. Between two presses the caret stays on the line it landed on, whatever the window puts in. A line
/// is known by its text: from the read before the press when it holds it, else from the neighbours the walk learned
/// from every read (a text seen with two different neighbours is no longer trusted). Where no text is known the press
/// is judged by the line's number, only when the text did not change between the two reads; failing that by its
/// direction, or not at all.
/// </summary>
public sealed class CaretWalk(string? lands)
{
    /// <summary>How a press was judged: by the text of the line it landed on.</summary>
    public const string ByText = "text";

    /// <summary>By the line's number alone: no text known, and nothing changed between the two reads.</summary>
    public const string ByNumber = "number";

    /// <summary>By the direction alone: a page key's first press, or a letter whose landing line was not among the lines read.</summary>
    public const string ByDirection = "direction";

    /// <summary>Not judged: no text known, and the text changed between the two reads.</summary>
    public const string NotJudged = "none";

    /// <summary>How long after a landing a line the window says counts as said again, and before it as said just before.</summary>
    public const int SaidWithinMs = 10_000;

    /// <summary>The longest the read after a real key (the NVDA tier) waits for the window to have handled it: a key that never arrives is judged then, as it stands.</summary>
    public const int KeyWaitMs = 300;

    /// <summary>The shortest line text the door's words are searched for: a shorter one is found inside too many others.</summary>
    private const int ShortestSearched = 6;

    private readonly Dictionary<string, string?> _next = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string?> _previous = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _pageSize = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<(long From, long To)> _changes = [];
    private readonly List<WalkPress> _presses = [];
    private readonly List<string> _wandered = [];
    private readonly List<(long At, string Text)> _said = [];
    private readonly List<(long At, string Text)> _landings = [];
    private WalkRead? _last;
    private WalkPress? _landed;
    private string? _landedText;
    private int _landedCaret;
    private int _values;

    /// <summary>The presses judged so far, in order.</summary>
    public IReadOnlyList<WalkPress> Presses => _presses;

    /// <summary>Presses that did not move as they should, and moves of the caret between presses that no key made.</summary>
    public int Failed => _presses.Count(press => !press.Moved) + _wandered.Count;

    /// <summary>The moves of the caret between presses that no key made, each in words.</summary>
    public IReadOnlyList<string> Wandered => _wandered;

    /// <summary>Whether the step takes the key: Up, Down, Page Up, Page Down, or a letter with or without Shift (a quick key).</summary>
    public static bool Walks(string key)
    {
        var bare = key.StartsWith("shift+", StringComparison.OrdinalIgnoreCase) ? key[6..] : key;
        return key.ToLowerInvariant() is "up" or "down" or "pageup" or "pagedown" || (bare.Length == 1 && char.IsAsciiLetter(bare[0]));
    }

    /// <summary>The way a key moves the caret: 1 down the text, -1 up it (Up, Page Up, a letter with Shift).</summary>
    public static int Direction(string key) =>
        key.ToLowerInvariant() is "up" or "pageup" || key.StartsWith("shift+", StringComparison.OrdinalIgnoreCase) ? -1 : 1;

    /// <summary>
    /// The NVDA tier: whether a read after a real key may be judged, <paramref name="waited"/> ms after the press. With
    /// the window's count of key-downs its own loop has taken (the channel's <c>keydowns</c>, <see cref="KeysTaken"/>)
    /// from before the press (<paramref name="takenBefore"/>) and from right before this read (<paramref name="takenNow"/>):
    /// once the count changed. The channel answers on the window's thread, which takes its next message only after the
    /// key's is handled, so the read after the count has the key's move in it, however late NVDA's hook let the key on.
    /// Without a count (the window gave none): once the caret moved, its line's number or its text. A change of the text
    /// alone never ends the wait: a reply line arrived before the window had the key, and the press was judged not moved
    /// (axChatCloud's script 103 with NVDA, 2026-12-22). Either way after <see cref="KeyWaitMs"/>, when the press is
    /// judged as it stands: a key that never arrived did not move.
    /// </summary>
    public static bool Handled(int? takenBefore, int? takenNow, WalkRead before, WalkRead read, long waited) =>
        waited >= KeyWaitMs
        || (takenBefore is { } was && takenNow is { } now
            ? now != was
            : read.Caret != before.Caret || read.CaretText != before.CaretText);

    private static bool IsLineKey(string key) => key.ToLowerInvariant() is "up" or "down";

    private static bool IsPageKey(string key) => key.ToLowerInvariant() is "pageup" or "pagedown";

    /// <summary>
    /// A read between the presses (and the one right after each): a change of the text is noted, the neighbours of its
    /// lines learned, and the caret held to the line the last press landed on.
    /// </summary>
    public void Saw(WalkRead read)
    {
        var last = _last;
        var changed = last is not null && !read.SameText(last);
        if (changed)
        {
            _changes.Add((last!.At, read.At));
        }

        Learn(read);
        if (_landed is { } press)
        {
            // By the line's text where both are known; else by its number, only while the text did not change (a
            // change above the caret moves its number and not its line).
            var now = read.CaretText;
            var moved = _landedText is not null && now is not null ? now != _landedText : !changed && read.Caret != _landedCaret;
            if (moved)
            {
                _wandered.Add(string.Create(CultureInfo.InvariantCulture,
                    $"after press {press.Number} ({press.Key}): line {_landedCaret} to {read.Caret} with no key, {read.At - press.At} ms after the press, {(changed ? "in the read that saw a change of the text" : "with the text unchanged")}"));
            }

            if (now is not null)
            {
                _landedText = now;
            }

            _landedCaret = read.Caret;
        }

        _last = read;
    }

    /// <summary>A press, judged from the read just before it and the read right after it; <see cref="Saw"/> takes the read after too.</summary>
    public WalkPress Pressed(string key, long at, WalkRead before, WalkRead after)
    {
        var direction = Direction(key);
        var still = before.SameText(after);
        int? expected = null;
        string? expectedText = null;
        if (IsLineKey(key))
        {
            expected = before.Caret + direction;
            expectedText = before.LineAt(expected.Value) ?? (before.CaretText is { } from ? Neighbour(direction > 0 ? _next : _previous, from) : null);
        }
        else if (IsPageKey(key))
        {
            if (_pageSize.TryGetValue(key, out var size))
            {
                expected = Math.Clamp(before.Caret + direction * size, 0, Math.Max(0, before.Count - 1));
                expectedText = before.LineAt(expected.Value);
            }
        }
        else if (lands is not null)
        {
            for (var i = before.Caret + direction; before.LineAt(i) is { } text; i += direction)
            {
                if (text.StartsWith(lands, StringComparison.Ordinal))
                {
                    expected = i;
                    expectedText = text;
                    break;
                }
            }
        }

        var landed = after.CaretText;
        string judged;
        bool moved;
        if (expectedText is not null && landed is not null)
        {
            judged = ByText;
            moved = landed == expectedText && (!still || after.Caret == expected);
        }
        else if (still && expected is not null)
        {
            judged = ByNumber;
            moved = after.Caret == expected;
        }
        else if (still && !IsLineKey(key))
        {
            judged = ByDirection;
            moved = Math.Sign(after.Caret - before.Caret) == direction && (lands is null || IsPageKey(key) || landed is null || landed.StartsWith(lands, StringComparison.Ordinal));
        }
        else
        {
            judged = NotJudged;
            moved = true;
        }

        if (IsPageKey(key) && !_pageSize.ContainsKey(key) && still && moved && after.Caret != before.Caret)
        {
            _pageSize[key] = Math.Abs(after.Caret - before.Caret);
        }

        (long, long)? lastChange = null;
        for (var i = _changes.Count - 1; i >= 0; i--)
        {
            if (_changes[i].To <= before.At)
            {
                lastChange = (at - _changes[i].To, at - _changes[i].From);
                break;
            }
        }

        var press = new WalkPress(_presses.Count + 1, key, at, before.Caret, after.Caret, expected, moved, judged, lastChange, !still);
        _presses.Add(press);
        _landed = press;
        _landedText = landed;
        _landedCaret = after.Caret;
        if (landed is { Length: >= ShortestSearched })
        {
            _landings.Add((at, landed));
        }

        return press;
    }

    /// <summary>What the window's timeline held since the last look, taken at <paramref name="at"/>: what it said (its announcements), and its records of the caret's line.</summary>
    public void Said(IEnumerable<Event> events, long at)
    {
        foreach (var e in events)
        {
            if (e.Kind == "say")
            {
                _said.Add((at, e.Text));
            }
            else if (e.Kind == "value")
            {
                _values++;
            }
        }
    }

    /// <summary>The step's detail: the numbers, then each press that did not move as it should and each move no key made.</summary>
    public string Report(WalkPlan plan)
    {
        var lines = new List<string>
        {
            string.Create(CultureInfo.InvariantCulture,
                $"{_presses.Count} presses of {string.Join(" ", plan.Keys)}, one every {plan.Pace} ms: {_presses.Count(p => p.Moved)} moved as they should, {_presses.Count(p => !p.Moved)} did not; judged by the line's text {Count(ByText)}, by its number {Count(ByNumber)}, by the direction {Count(ByDirection)}, not judged {Count(NotJudged)}"),
            string.Create(CultureInfo.InvariantCulture,
                $"the caret moved with no key {_wandered.Count} times; the text changed {_changes.Count} times during the walk, {_presses.Count(p => p.ChangeDuring)} of them between a press and the read right after it, {_presses.Count(p => p.LastChange is { Seen: < 100 })} presses came within 100 ms of a change"),
            Door(),
        };
        foreach (var press in _presses.Where(p => !p.Moved).Take(30))
        {
            lines.Add(string.Create(CultureInfo.InvariantCulture,
                $"press {press.Number} ({press.Key}, at {press.At} ms): line {press.From} to {press.To}{(press.Expected is { } e ? $", {e} expected" : string.Empty)}, judged by {press.Judged}; {(press.LastChange is { } c ? $"the last change seen {c.Seen} to {c.Before} ms before the press" : "no change before it")}{(press.ChangeDuring ? "; the text changed between the press and its read" : string.Empty)}"));
        }

        lines.AddRange(_wandered.Take(30));
        return string.Join(Environment.NewLine + "    ", lines);
    }

    /// <summary>
    /// What went through the door during the walk, counts alone: how many announcements; how many of them held a line
    /// a press had landed on in the <see cref="SaidWithinMs"/> before (said again after the reader read it); how many
    /// presses landed on a line said in the <see cref="SaidWithinMs"/> before the press (read again after the window
    /// said it); how many lines the window said twice or more; and how many changes of the caret's line it recorded.
    /// </summary>
    private string Door()
    {
        var afterLanding = _said.Count(said => _landings.Any(landing => landing.At <= said.At && said.At - landing.At <= SaidWithinMs && said.Text.Contains(landing.Text, StringComparison.Ordinal)));
        var landedOnSaid = _landings.Count(landing => _said.Any(said => said.At <= landing.At && landing.At - said.At <= SaidWithinMs && said.Text.Contains(landing.Text, StringComparison.Ordinal)));
        var texts = _next.Keys.Concat(_previous.Keys).Where(text => text.Length >= ShortestSearched).Distinct(StringComparer.Ordinal);
        var twice = texts.Count(text => _said.Count(said => said.Text.Contains(text, StringComparison.Ordinal)) >= 2);
        return string.Create(CultureInfo.InvariantCulture,
            $"the window said {_said.Count} things: {afterLanding} held a line a press had landed on before, {landedOnSaid} presses landed on a line said before them, {twice} lines were said twice or more; {_values} changes of the caret's line recorded");
    }

    private int Count(string judged) => _presses.Count(press => press.Judged == judged);

    /// <summary>The neighbours of each line of a read, in both directions; a text seen with two different neighbours is trusted no more (null).</summary>
    private void Learn(WalkRead read)
    {
        for (var i = 0; i + 1 < read.Lines.Count; i++)
        {
            Note(_next, read.Lines[i], read.Lines[i + 1]);
            Note(_previous, read.Lines[i + 1], read.Lines[i]);
        }

        static void Note(Dictionary<string, string?> map, string key, string value)
        {
            if (!map.TryGetValue(key, out var known))
            {
                map[key] = value;
            }
            else if (known is not null && known != value)
            {
                map[key] = null;
            }
        }
    }

    private static string? Neighbour(Dictionary<string, string?> map, string text) => map.TryGetValue(text, out var known) ? known : null;
}
