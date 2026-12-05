using System.Runtime.InteropServices;
using System.Text;

namespace AxKit.Core.Transcript;

/// <summary>One replacement in the mirrored text: <see cref="OldLength"/> characters at <see cref="Start"/> become <see cref="Text"/>.</summary>
public readonly record struct MirrorEdit(int Start, int OldLength, string Text);

/// <summary>
/// Keeps the visible transcript lines as one text, the way a multi-line edit control stores it, and turns each change
/// of the line list into the smallest edits that bring that text up to date. Lines are separated by "\r\n", except a
/// line that continues a row Claude wrapped (<see cref="Line.JoinedToPrevious"/>), which follows its predecessor
/// after a space so that the two read as one line. The window applies the edits to its edit control and asks the
/// update where the caret belongs afterwards; nothing here needs a window, so it is unit tested.
/// <para>
/// Reading breaks (FR-3.10): while the reader follows the line Claude is writing, the view marks the end of what has
/// been heard with <see cref="BreakAtEnd"/>; the text that arrives after the mark is rendered on a line of its own,
/// so that the screen reader's Down Arrow reads only what is new. The breaks are rendering only: the line texts,
/// the display line numbers and <see cref="DisplayTextAt"/> never see them, and <see cref="ClearBreaks"/> joins
/// the line up again.
/// </para>
/// </summary>
public sealed class TranscriptMirror
{
    private List<Line> _shown = [];
    private List<Line> _scratch = [];
    private readonly List<string> _text = [];
    private List<int> _starts = [];
    private readonly List<string> _separators = [];
    private readonly List<int> _display = [];
    private readonly List<int> _extra = [];
    private readonly List<ReadingBreak> _breaks = [];
    private int _breakStart = int.MaxValue;
    // Reused between frames, like the line lists: a frame that changes nothing visible allocates nothing (D24).
    private readonly List<MirrorEdit> _edits = [];
    private MirrorUpdate? _unchanged;

    /// <summary>
    /// A reading break: the reader has heard <see cref="Row"/> up to <see cref="Mark"/>. When the row grows past the
    /// mark in the middle of a word, the break moves in front of the word, but never before <see cref="Floor"/>, the
    /// column the caret was on, so the caret stays on the heard side.
    /// </summary>
    private readonly record struct ReadingBreak(Line Row, int Mark, int Floor);

    /// <summary>Number of transcript lines shown, counting each wrapped fragment.</summary>
    public int LineCount => _shown.Count;

    /// <summary>Number of lines as the reader sees them: joined fragments count once.</summary>
    public int DisplayLineCount { get; private set; }

    /// <summary>Length of the mirrored text.</summary>
    public int Length => _shown.Count == 0 ? 0 : _starts[^1] + _text[^1].Length + _extra[^1];

    /// <summary>True while reading breaks are rendered (FR-3.10).</summary>
    public bool HasBreaks => _breaks.Count > 0;

    /// <summary>
    /// The Markdown markers of the heading lines in the text (axChatCloud FR-4.6a): off, a heading line is shown as its
    /// <see cref="Line.BareText"/>; the lines, the keys and <see cref="Render"/> (the export) are unchanged. The
    /// window re-syncs after a change, and every heading line is then an edit.
    /// </summary>
    public bool ShowMarkers { get; set; } = true;

    private string TextOf(Line line) => ShowMarkers ? line.Text : line.BareText;

    public Line LineAt(int index) => _shown[index];

    public string TextAt(int index) => _text[index];

    /// <summary>Character position where a visible line starts.</summary>
    public int StartAt(int index) => _starts[index];

    /// <summary>Index of the visible line that contains the character position (0 when there are no lines).</summary>
    public int LineIndexAt(int position) => LineIndexAt(_starts, position);

    /// <summary>The display line (as the reader counts them) that a visible line belongs to.</summary>
    public int DisplayLineOf(int index) => _display[index];

    /// <summary>The display line that holds the reading breaks, or -1 when there are none or their line is gone.</summary>
    public int BreakDisplayLine
    {
        get
        {
            if (_breaks.Count == 0)
            {
                return -1;
            }

            var index = IndexOf(_breaks[0].Row);
            return index < 0 ? -1 : _display[index];
        }
    }

    /// <summary>
    /// The character position of a column of a visible line's text: the column itself, plus the line breaks that
    /// reading breaks in front of it have added.
    /// </summary>
    public int RenderedColumn(int index, int column)
    {
        column = Math.Min(column, _text[index].Length);
        if (_breaks.Count == 0)
        {
            return column;
        }

        return column + 2 * BreaksUpTo(_shown[index], _text[index], column);
    }

    /// <summary>
    /// How many reading breaks are rendered inside a row's text at or before a column: the one rule that the text
    /// (<see cref="Rendered(Line, string)"/>), its length (<see cref="ExtraOf(Line)"/>) and the columns share. A
    /// break counts only when it falls inside the text and after the break before it: two marks set in one word both
    /// move in front of that word and are one line break, which the length counted as two until 2026-11-15, leaving
    /// the mirrored text two characters longer than the view's.
    /// </summary>
    private int BreaksUpTo(Line row, string text, int column)
    {
        var count = 0;
        var from = 0;
        foreach (var b in _breaks)
        {
            if (ReferenceEquals(b.Row, row) && ResolveColumn(b, text) is var c && c > from && c < text.Length)
            {
                from = c;
                if (c <= column)
                {
                    count++;
                }
            }
        }

        return count;
    }

    /// <summary>
    /// Marks the end of the last line as heard (FR-3.10): what Claude appends to it, or joins to it, from now on is
    /// rendered on a line of its own after the next <see cref="Update"/>. <paramref name="caretColumn"/> is the
    /// character position of the caret within the line; the break never moves in front of it.
    /// </summary>
    public void BreakAtEnd(int caretColumn)
    {
        if (_shown.Count == 0)
        {
            return;
        }

        var last = _shown.Count - 1;
        var row = _shown[last];
        var text = _text[last];
        if (text.Length == 0)
        {
            return;
        }

        var floor = LogicalColumn(last, caretColumn);
        for (var i = _breaks.Count - 1; i >= 0; i--)
        {
            if (ReferenceEquals(_breaks[i].Row, row) && ResolveColumn(_breaks[i], text) == text.Length)
            {
                return;
            }
        }

        _breaks.Add(new ReadingBreak(row, text.Length, floor));
    }

    /// <summary>Takes the reading breaks away: the next <see cref="Update"/> joins the line up again.</summary>
    public void ClearBreaks() => _breaks.Clear();

    /// <summary>
    /// The text of the display line that a visible line belongs to, as the reader sees it: a row Claude wrapped and
    /// its continuations joined with their separators.
    /// </summary>
    public string DisplayTextAt(int index)
    {
        var display = _display[index];
        var first = index;
        while (first > 0 && _display[first - 1] == display)
        {
            first--;
        }

        var last = index;
        while (last + 1 < _shown.Count && _display[last + 1] == display)
        {
            last++;
        }

        if (first == last)
        {
            return _text[index];
        }

        var sb = new StringBuilder(_text[first]);
        for (var i = first + 1; i <= last; i++)
        {
            sb.Append(SeparatorBefore(_shown[i])).Append(_text[i]);
        }

        return sb.ToString();
    }

    /// <summary>
    /// The text that goes between a line and the one before it: a line break, or, for a line that continues a
    /// wrapped row, a single space (nothing when the line already starts with one).
    /// </summary>
    private static string SeparatorBefore(Line line) =>
        !line.JoinedToPrevious ? "\r\n" : line.Text.StartsWith(' ') ? string.Empty : " ";

    /// <summary>The visible lines as one text, the way the view shows them without reading breaks.</summary>
    public static string Render(IEnumerable<Line> lines)
    {
        var sb = new StringBuilder();
        var first = true;
        foreach (var line in lines)
        {
            if (line.Hidden)
            {
                continue;
            }

            if (!first)
            {
                sb.Append(SeparatorBefore(line));
            }

            sb.Append(line.Text);
            first = false;
        }

        return sb.ToString();
    }

    /// <summary>
    /// The whole mirrored text as the view must hold it now, reading breaks included: what the view puts in place of
    /// its own text when it finds the two apart (<see cref="FirstDifference"/>). Built on demand, never per frame.
    /// </summary>
    public string Rendering()
    {
        var sb = new StringBuilder(Length);
        for (var i = 0; i < _shown.Count; i++)
        {
            if (i > 0)
            {
                sb.Append(_separators[i]);
            }

            sb.Append(_extra[i] == 0 ? _text[i] : Rendered(_shown[i], _text[i]));
        }

        return sb.ToString();
    }

    /// <summary>
    /// Where a text first differs from the mirrored text, or -1 when the two are the same: the view's check of its
    /// edit control against what the edits should have made of it. A text that is the mirrored text and more, or
    /// less, differs at the shorter one's end. Nothing is allocated for lines without reading breaks.
    /// </summary>
    public int FirstDifference(string text)
    {
        var at = 0;
        for (var i = 0; i < _shown.Count; i++)
        {
            if (i > 0 && Differs(text, ref at, _separators[i]))
            {
                return at;
            }

            if (Differs(text, ref at, _extra[i] == 0 ? _text[i] : Rendered(_shown[i], _text[i])))
            {
                return at;
            }
        }

        return at == text.Length ? -1 : at;
    }

    /// <summary>Compares <paramref name="piece"/> with the text at <paramref name="at"/>: true with <paramref name="at"/> on the first character that differs, false with it moved past the piece.</summary>
    private static bool Differs(string text, ref int at, string piece)
    {
        for (var k = 0; k < piece.Length; k++, at++)
        {
            if (at >= text.Length || text[at] != piece[k])
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Finds the next (or previous) visible line whose text contains <paramref name="text"/>, ignoring case, starting
    /// after (before) <paramref name="from"/> and wrapping around to end with <paramref name="from"/> itself. Returns
    /// the line index or -1; <paramref name="column"/> is where the match starts within the line, and
    /// <paramref name="wrapped"/> tells that the search passed the end (or start) of the transcript.
    /// </summary>
    public int Find(string text, int from, bool backward, out int column, out bool wrapped)
    {
        column = 0;
        wrapped = false;
        var count = _shown.Count;
        if (count == 0 || text.Length == 0)
        {
            return -1;
        }

        var step = backward ? -1 : 1;
        var index = Math.Clamp(from, 0, count - 1);
        for (var k = 0; k < count; k++)
        {
            index += step;
            if (index >= count)
            {
                index = 0;
                wrapped = true;
            }
            else if (index < 0)
            {
                index = count - 1;
                wrapped = true;
            }

            column = _text[index].IndexOf(text, StringComparison.OrdinalIgnoreCase);
            if (column >= 0)
            {
                return index;
            }
        }

        column = 0;
        return -1;
    }

    /// <summary>
    /// Takes the model's lines (hidden ones are skipped) and returns the edits that bring the mirrored text in line
    /// with them, from the end of the text to its start so that applying them one after the other needs no offset
    /// bookkeeping; of two edits with the same start, the one further on in the text comes first.
    /// The update is meant to be applied at once: its view of the previous state is reused by the next call.
    /// </summary>
    public MirrorUpdate Update(IReadOnlyList<Line> lines)
    {
        // The list of the previous state is refilled rather than allocated: at 20 000 lines it would go to the
        // large object heap on every frame, most of which change nothing visible.
        var next = _scratch;
        next.Clear();
        // By index: foreach over the interface boxes the list's enumerator, 40 bytes a frame.
        for (var i = 0; i < lines.Count; i++)
        {
            if (!lines[i].Hidden)
            {
                next.Add(lines[i]);
            }
        }

        // The breaks all sit in one display line near the end: rows in front of it never consult them.
        _breakStart = _breaks.Count > 0 ? PruneBreaks(next) : int.MaxValue;

        var max = Math.Min(_shown.Count, next.Count);
        var prefix = 0;
        while (prefix < max && Same(prefix, prefix - 1, next))
        {
            prefix++;
        }

        var suffix = 0;
        while (suffix < max - prefix)
        {
            var nextIndex = next.Count - 1 - suffix;
            if (!Same(_shown.Count - 1 - suffix, nextIndex - 1, next))
            {
                break;
            }

            suffix++;
        }

        var edits = _edits;
        edits.Clear();
        for (var i = 0; i < prefix; i++)
        {
            if (_text[i] != TextOf(next[i]) || _extra[i] != ExtraOf(i, next[i]))
            {
                edits.Add(new MirrorEdit(_starts[i], _text[i].Length + _extra[i], Rendered(next[i])));
            }
        }

        // The edits are collected in the order of the text (the prefix's lines, the middle, the suffix's lines) and
        // turned round at the end. A sort by start is not enough: an empty line that got its text and what follows it
        // (the lines added after it, or a line joined to it without a space) are two edits with the same start, and
        // the one further on in the text must be applied first, or the earlier line's text lands after it (the fault
        // of 2026-11-15: a view that had held its output back showed new text above older text).
        var shownMiddleEnd = _shown.Count - suffix;
        var nextMiddleEnd = next.Count - suffix;
        if (shownMiddleEnd > prefix || nextMiddleEnd > prefix)
        {
            // The middle is replaced together with the separator in front of it. When nothing precedes it, the first
            // kept line has no separator of its own, so the one after the middle changes hands instead.
            var start = prefix == 0 ? 0 : _starts[prefix - 1] + _text[prefix - 1].Length + _extra[prefix - 1];
            var end = shownMiddleEnd > prefix ? _starts[shownMiddleEnd - 1] + _text[shownMiddleEnd - 1].Length + _extra[shownMiddleEnd - 1] : start;
            if (prefix == 0 && suffix > 0 && shownMiddleEnd > prefix)
            {
                end += _separators[shownMiddleEnd].Length;
            }

            var middle = new StringBuilder();
            if (nextMiddleEnd > prefix)
            {
                for (var i = prefix; i < nextMiddleEnd; i++)
                {
                    if (i > 0)
                    {
                        middle.Append(RenderedSeparator(i - 1, next));
                    }

                    middle.Append(Rendered(next[i]));
                }

                if (prefix == 0 && suffix > 0)
                {
                    middle.Append(RenderedSeparator(nextMiddleEnd - 1, next));
                }
            }

            edits.Add(new MirrorEdit(start, end - start, middle.ToString()));
        }

        for (var k = suffix; k >= 1; k--)
        {
            var shownIndex = _shown.Count - k;
            var nextIndex = next.Count - k;
            if (_text[shownIndex] != TextOf(next[nextIndex]) || _extra[shownIndex] != ExtraOf(nextIndex, next[nextIndex]))
            {
                edits.Add(new MirrorEdit(_starts[shownIndex], _text[shownIndex].Length + _extra[shownIndex], Rendered(next[nextIndex])));
            }
        }

        if (edits.Count == 0)
        {
            // The same lines with the same texts and separators: nothing to recompute, and the same update as last
            // time, which maps every caret position to itself (every line is in the prefix).
            return _unchanged ??= new MirrorUpdate(edits, _shown, _starts, _shown, _text, _extra, _starts, _shown.Count, 0);
        }

        edits.Reverse();

        // Everything up to the first prefix line whose text changed keeps its text, offset, separator and display
        // line; only the rest is recomputed. The old start offsets stay intact for the caret mapping.
        var stable = 0;
        while (stable < prefix && ReferenceEquals(_text[stable], TextOf(next[stable])) && _extra[stable] == ExtraOf(stable, next[stable]))
        {
            stable++;
        }

        var starts = new List<int>(next.Count);
        starts.AddRange(CollectionsMarshal.AsSpan(_starts)[..stable]);
        _text.RemoveRange(stable, _text.Count - stable);
        _extra.RemoveRange(stable, _extra.Count - stable);
        _separators.RemoveRange(stable, _separators.Count - stable);
        _display.RemoveRange(stable, _display.Count - stable);
        var offset = stable == 0 ? 0 : starts[stable - 1] + _text[stable - 1].Length + _extra[stable - 1];
        var displayLine = stable == 0 ? -1 : _display[stable - 1];
        for (var i = stable; i < next.Count; i++)
        {
            var line = next[i];
            var separator = RenderedSeparator(i - 1, next);
            _separators.Add(separator);
            if (i > 0)
            {
                offset += separator.Length;
            }

            if (i == 0 || !line.JoinedToPrevious)
            {
                displayLine++;
            }

            var extra = ExtraOf(i, line);
            _text.Add(TextOf(line));
            _extra.Add(extra);
            starts.Add(offset);
            _display.Add(displayLine);
            offset += TextOf(line).Length + extra;
        }

        var update = new MirrorUpdate(edits, _shown, _starts, next, _text, _extra, starts, prefix, suffix);
        _scratch = _shown;
        _shown = next;
        _starts = starts;
        _unchanged = null;
        DisplayLineCount = displayLine + 1;
        return update;
    }

    /// <summary>A shown line is unchanged in place when it is the same line and still has the same separator in front of it.</summary>
    private bool Same(int shownIndex, int previousIndex, List<Line> next) =>
        ReferenceEquals(_shown[shownIndex], next[previousIndex + 1]) && _separators[shownIndex] == RenderedSeparator(previousIndex, next);

    /// <summary>
    /// The separator in front of the line after <paramref name="previousIndex"/> as rendered: a line that continues
    /// a row heard up to its end starts a new line too.
    /// </summary>
    private string RenderedSeparator(int previousIndex, List<Line> next)
    {
        var line = next[previousIndex + 1];
        if (!line.JoinedToPrevious || previousIndex < 0)
        {
            return "\r\n";
        }

        if (previousIndex >= _breakStart && EndsWithBreak(next[previousIndex]))
        {
            return "\r\n";
        }

        return SeparatorBefore(line);
    }

    private bool EndsWithBreak(Line row)
    {
        foreach (var b in _breaks)
        {
            if (ReferenceEquals(b.Row, row) && ResolveColumn(b, TextOf(row)) == TextOf(row).Length)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>How many characters the reading breaks add to the text of the line at an index of the new list: two for each break inside it.</summary>
    private int ExtraOf(int index, Line line) => index < _breakStart ? 0 : ExtraOf(line);

    /// <summary>How many characters the reading breaks add to a line's text: two for each break inside it.</summary>
    private int ExtraOf(Line line)
    {
        return _breaks.Count == 0 ? 0 : 2 * BreaksUpTo(line, TextOf(line), int.MaxValue);
    }

    /// <summary>The line's text as rendered, with a line break at each reading break inside it.</summary>
    private string Rendered(Line line) => Rendered(line, TextOf(line));

    /// <summary>A row's text as rendered: <paramref name="text"/> itself when no reading break falls inside it.</summary>
    private string Rendered(Line row, string text)
    {
        StringBuilder? sb = null;
        var from = 0;
        foreach (var b in _breaks)
        {
            if (ReferenceEquals(b.Row, row) && ResolveColumn(b, text) is var c && c > from && c < text.Length)
            {
                sb ??= new StringBuilder(text.Length + 2 * _breaks.Count);
                sb.Append(text, from, c - from).Append("\r\n");
                from = c;
            }
        }

        return sb is null ? text : sb.Append(text, from, text.Length - from).ToString();
    }

    /// <summary>
    /// Where a break falls in the row's current text: at its mark, or, when the text continues the word the mark
    /// cut through, in front of that word; -1 when the row has shrunk below the mark.
    /// </summary>
    private static int ResolveColumn(ReadingBreak b, string text)
    {
        if (b.Mark > text.Length || b.Mark == 0)
        {
            return -1;
        }

        var c = b.Mark;
        if (c == text.Length)
        {
            return c;
        }

        if (char.IsWhiteSpace(text[c]))
        {
            // The new text starts with a space: it stays on the heard side, so the new line starts with a word.
            while (c < text.Length && char.IsWhiteSpace(text[c]))
            {
                c++;
            }

            return c;
        }

        if (char.IsWhiteSpace(text[c - 1]))
        {
            return c;
        }

        var space = text.LastIndexOf(' ', c - 1);
        return space >= 0 && space + 1 >= b.Floor ? space + 1 : c;
    }

    /// <summary>
    /// Forgets breaks whose line is gone or has shrunk below the mark; the breaks stay in text order. Returns the
    /// index of the first row that still has one (no row when none is left): the smallest, not the first break's,
    /// so that a row with a break is never taken for one without, wherever the rows went.
    /// </summary>
    private int PruneBreaks(List<Line> next)
    {
        var first = int.MaxValue;
        for (var i = _breaks.Count - 1; i >= 0; i--)
        {
            var b = _breaks[i];
            var index = IndexOf(next, b.Row);
            if (index < 0 || b.Mark > TextOf(next[index]).Length)
            {
                _breaks.RemoveAt(i);
            }
            else
            {
                first = Math.Min(first, index);
            }
        }

        return first;
    }

    /// <summary>The column of a character position within a line, without the line breaks that reading breaks added.</summary>
    private int LogicalColumn(int index, int renderedColumn)
    {
        if (_breaks.Count == 0)
        {
            return Math.Min(renderedColumn, _text[index].Length);
        }

        var text = _text[index];
        var count = 0;
        var from = 0;
        foreach (var b in _breaks)
        {
            if (ReferenceEquals(b.Row, _shown[index]) && ResolveColumn(b, text) is var c && c > from && c < text.Length)
            {
                from = c;
                // The break at column c stands after the line breaks of the ones before it.
                if (c + 2 * (count + 1) <= renderedColumn)
                {
                    count++;
                }
            }
        }

        return Math.Clamp(renderedColumn - 2 * count, 0, text.Length);
    }

    /// <summary>The visible index of a line, or -1 when it is not shown (any more).</summary>
    public int IndexOf(Line row) => IndexOf(_shown, row);

    /// <summary>Break rows sit near the end, where the search starts.</summary>
    private static int IndexOf(List<Line> rows, Line row)
    {
        for (var i = rows.Count - 1; i >= 0; i--)
        {
            if (ReferenceEquals(rows[i], row))
            {
                return i;
            }
        }

        return -1;
    }

    internal static int LineIndexAt(List<int> starts, int position)
    {
        var low = 0;
        var high = starts.Count - 1;
        while (low < high)
        {
            var mid = (low + high + 1) / 2;
            if (starts[mid] <= position)
            {
                low = mid;
            }
            else
            {
                high = mid - 1;
            }
        }

        return low;
    }
}

/// <summary>
/// The edits of one <see cref="TranscriptMirror.Update"/> and where a caret from before it belongs afterwards.
/// Valid until the next update: the mirror reuses the previous line list.
/// </summary>
public sealed class MirrorUpdate
{
    private readonly List<Line> _oldShown;
    private readonly List<int> _oldStarts;
    private readonly List<Line> _next;
    private readonly List<string> _text;
    private readonly List<int> _extra;
    private readonly List<int> _starts;
    private readonly int _prefix;
    private readonly int _suffix;

    internal MirrorUpdate(List<MirrorEdit> edits, List<Line> oldShown, List<int> oldStarts, List<Line> next, List<string> text, List<int> extra, List<int> starts, int prefix, int suffix)
    {
        Edits = edits;
        _oldShown = oldShown;
        _oldStarts = oldStarts;
        _next = next;
        _text = text;
        _extra = extra;
        _starts = starts;
        _prefix = prefix;
        _suffix = suffix;
    }

    /// <summary>Replacements from the end of the text to its start, to be applied in this order; empty when nothing changed.</summary>
    public IReadOnlyList<MirrorEdit> Edits { get; }

    public bool Changed => Edits.Count > 0;

    /// <summary>
    /// Where a caret that sat at a position in the old text belongs in the new text: the same column of the same
    /// transcript line when that line is still shown (clamped to the line's new length), otherwise the start of the
    /// nearest later line that is still shown, or else right after the nearest earlier one that is (the start of the
    /// lines that took its place, or the end of the text). The caret therefore stays with the content it was on
    /// while lines above it change and while the line it is on is rewritten, and never goes to the top because the
    /// top changed too.
    /// </summary>
    public int MapPosition(int position)
    {
        if (_oldShown.Count == 0 || _next.Count == 0)
        {
            return 0;
        }

        var index = TranscriptMirror.LineIndexAt(_oldStarts, position);
        var column = position - _oldStarts[index];
        var target = NewIndexOf(index);
        if (target >= 0)
        {
            return _starts[target] + Math.Min(column, _text[target].Length + _extra[target]);
        }

        for (var i = index + 1; i < _oldShown.Count; i++)
        {
            target = NewIndexOf(i);
            if (target >= 0)
            {
                return _starts[target];
            }
        }

        // No later line is still shown: the place right after the nearest earlier line that is, which is the start of
        // what took the caret's line's place, or the end of the text. Not the first changed line: in a long session
        // the transcript cap trims the top at every update, so that was the top of the conversation (2026-11-12).
        for (var i = index - 1; i >= 0; i--)
        {
            target = NewIndexOf(i);
            if (target >= 0)
            {
                return target + 1 < _next.Count ? _starts[target + 1] : _starts[target] + _text[target].Length + _extra[target];
            }
        }

        return _prefix < _next.Count ? _starts[_prefix] : _starts[^1] + _text[^1].Length + _extra[^1];
    }

    private int NewIndexOf(int oldIndex)
    {
        if (oldIndex < _prefix)
        {
            return oldIndex;
        }

        if (oldIndex >= _oldShown.Count - _suffix)
        {
            return oldIndex - _oldShown.Count + _next.Count;
        }

        var line = _oldShown[oldIndex];
        for (var k = _prefix; k < _next.Count - _suffix; k++)
        {
            if (ReferenceEquals(_next[k], line))
            {
                return k;
            }
        }

        return -1;
    }
}
