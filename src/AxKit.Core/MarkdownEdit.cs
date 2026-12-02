namespace AxKit.Core;

/// <summary>
/// One change <see cref="MarkdownEdit"/> makes to a text: what replaces which characters, where the caret stands
/// after, and what is said ("Heading 2", "Bold on"). <paramref name="Edge"/>: nothing could change (a heading of
/// level 6 made deeper), so the edge sound comes with the sentence, and the change is of no characters by no text.
/// <paramref name="Selected"/>: the length of the selection after the change, from <paramref name="Caret"/> on, for a
/// move that keeps the selection it moved (<see cref="MarkdownMove"/>, the second look at K2, L1); 0 for a caret alone.
/// </summary>
public sealed record MarkdownChange(int Start, int Length, string Text, int Caret, string Said, bool Edge = false, int Selected = 0);

/// <summary>
/// The format commands of a Markdown text (docs/axDown/SPEC.md AD-12, 2026-11-22; the maintainer's ask: "heading
/// toggles and other markdown editing quick keys"): each a pure function from the text and the caret or the
/// selection to one <see cref="MarkdownChange"/>, and each a toggle, so that the same command on the same text
/// takes the format away again. The line commands (a heading, a list item, a block quote) act on the caret's line
/// or on every line the selection touches; the inline ones (bold, italic, code) on the selection, or on the word
/// the caret is in, or, with neither, put the empty marks in with the caret between them. Lines end in \r\n or
/// \n; a change never touches a line's ending.
/// </summary>
public static class MarkdownEdit
{
    public const int DeepestHeading = 6;

    // ---- headings ----

    /// <summary>The caret's line made a heading of <paramref name="level"/> (1 to 6), another level changed to it, and that very level taken away: "Heading 2", "No heading".</summary>
    public static MarkdownChange Heading(string text, int caret, int level)
    {
        var line = HeadingLine.At(text, caret);
        return SetHeading(text, line, caret, line.Level == level ? 0 : Math.Clamp(level, 1, DeepestHeading));
    }

    /// <summary>One number sign more: a plain line becomes a heading of level 1, a heading one level deeper; at level 6 nothing changes and the level is said with the edge sound.</summary>
    public static MarkdownChange HeadingDeeper(string text, int caret)
    {
        var line = HeadingLine.At(text, caret);
        return line.Level >= DeepestHeading
            ? new MarkdownChange(caret, 0, string.Empty, caret, $"Heading {DeepestHeading}", Edge: true)
            : SetHeading(text, line, caret, line.Level + 1);
    }

    /// <summary>One number sign fewer: a heading one level shallower, a heading of level 1 a plain line; on a plain line nothing changes and "No heading" is said with the edge sound.</summary>
    public static MarkdownChange HeadingShallower(string text, int caret)
    {
        var line = HeadingLine.At(text, caret);
        return line.Level == 0
            ? new MarkdownChange(caret, 0, string.Empty, caret, "No heading", Edge: true)
            : SetHeading(text, line, caret, line.Level - 1);
    }

    /// <summary>
    /// An underlined (setext) heading as <see cref="MarkdownBlocks"/> reads it, in a list item too (K3g, L3): its first
    /// line's start, where its words start on that line (past an item's marker), its underline's start and its level.
    /// </summary>
    private readonly record struct Underlined(int Start, int Words, int Underline, int Level);

    /// <summary>
    /// The caret's line as a heading: where its heading's marks would start (the line's start, or on a list item's own
    /// line past its marker and on a block quote's line past its sign, K3h, H1), how many characters come from there
    /// before its content (the indentation, the number signs and the blanks after them), and its level, 0 for a plain
    /// line. On any line of an underlined (setext) heading, its words or its underline, <paramref name="Setext"/> is that
    /// heading, and the start is its first line's (K3f, L4). <paramref name="Item"/>: the line opens a list item, as
    /// MarkdownBlocks reads it, and must still open one after the change (K3h, H1).
    /// </summary>
    private readonly record struct HeadingLine(int Start, int Prefix, int Level, Underlined? Setext = null, bool Item = false)
    {
        public static HeadingLine At(string text, int caret)
        {
            var lineStart = LineStart(text, caret);
            var end = LineEnd(text, lineStart);
            var read = MarkdownBlocks.Read(text);
            var index = LineIndex(read, lineStart);
            var item = read[index].Item is not null;
            // On an item's own line the marks go after the marker; on a quote's line, after its signs (K3h, H1).
            var start = PastQuotes(text, item ? lineStart + WordsIndex(read[index]) : lineStart, end);
            var at = start;
            while (at < end && text[at] is ' ' or '\t')
            {
                at++;
            }

            var indent = at - start;
            var signs = 0;
            while (at + signs < end && text[at + signs] == '#')
            {
                signs++;
            }

            var after = at + signs;
            // A heading (CommonMark): up to three blanks, one to six number signs, then a blank or the line's end.
            if (indent > 3 || signs is 0 or > DeepestHeading || (after < end && text[after] is not (' ' or '\t')))
            {
                // A line of an underlined heading, as MarkdownBlocks reads it, in a list item too (K3g, L3).
                return UnderlinedAt(read, index) is { } setext
                    ? new HeadingLine(setext.Start, 0, setext.Level, setext, read[LineIndex(read, setext.Start)].Item is not null)
                    : new HeadingLine(start, indent, 0, Item: item);
            }

            while (after < end && text[after] is ' ' or '\t')
            {
                after++;
            }

            return new HeadingLine(start, after - start, signs, Item: item);
        }
    }

    /// <summary>
    /// Past the block quote signs at <paramref name="at"/>: each "&gt;" after up to three blanks, with the one blank after
    /// it (K3h, H1); <paramref name="at"/> itself on a line that is no quote.
    /// </summary>
    private static int PastQuotes(string text, int at, int end)
    {
        while (true)
        {
            var sign = at;
            while (sign < end && sign - at < 3 && text[sign] == ' ')
            {
                sign++;
            }

            if (sign >= end || text[sign] != '>')
            {
                return at;
            }

            at = sign + 1 < end && text[sign + 1] is ' ' or '\t' ? sign + 2 : sign + 1;
        }
    }

    /// <summary>
    /// The heading command's change, read again before it is given (K3g, L4): the line must come out as a heading of
    /// the level said with the words written, or as no heading, else nothing changes and the edge sound says why.
    /// </summary>
    private static MarkdownChange SetHeading(string text, HeadingLine line, int caret, int level)
    {
        if (line.Setext is null && NoHeadingHere(text, line.Start) is { } where)
        {
            return new MarkdownChange(caret, 0, string.Empty, caret, $"Not {where}: nothing changed", Edge: true);
        }

        var (change, words) = line.Setext is { } setext ? SetSetext(text, setext, caret, level) : SetNumberSigns(text, line, caret, level);
        var result = text[..change.Start] + change.Text + text[(change.Start + change.Length)..];
        var (now, nowWords, item) = HeadingOn(result, line.Start);
        if (now == level && (level == 0 || nowWords == words) && item == line.Item)
        {
            return change;
        }

        var why = level == 0 ? "It would still read as a heading" : $"It would not read as heading {level}";
        return new MarkdownChange(caret, 0, string.Empty, caret, $"{why}: nothing changed", Edge: true);
    }

    /// <summary>
    /// The lines a heading command leaves alone (the second look at 1efae85d, L2), named for the words said, with their
    /// preposition; null for a line it may change. A line of code (a fence's line, an item's own line whose words open a
    /// fence, an inner line): its marks would end the code. A line of the front matter or of a comment: they are no
    /// words of the document (the second look at 3f36a19a, L2). A task's line ("- [ ] task"): the marks would come
    /// before the box and end the task. A list item or a line of code inside a block quote ("&gt; - item"): MarkdownBlocks
    /// reads no container inside a quote, so the quote's lines are read as a text of their own with the signs taken off
    /// (<see cref="QuoteBlock"/>; L1 and L3 of that look: a quoted fence's inner line is code, a lazy "2." no item).
    /// </summary>
    private static string? NoHeadingHere(string text, int at)
    {
        var lineStart = LineStart(text, at);
        var read = MarkdownBlocks.Read(text);
        var line = read[LineIndex(read, lineStart)];
        if (line.Hidden)
        {
            return line.FrontMatter ? "in the front matter" : "in a comment";
        }

        if (line.Raw)
        {
            return "on a line of code";
        }

        var words = line.Text[WordsIndex(line)..];
        if (line.Item is not null && words.Length >= 3 && words[0] == '[' && words[1] is ' ' or 'x' or 'X' && words[2] == ']'
            && (words.Length == 3 || words[3] is ' ' or '\t'))
        {
            return "on a task's line";
        }

        if (QuoteBlock(text, lineStart) is var (quoted, index) && MarkdownBlocks.Read(quoted) is var inside && index < inside.Count
            && inside[index] is { } inner && (inner.Item is not null || inner.Raw))
        {
            return inner.Raw ? "on a line of code in a quote" : "on a list item in a quote";
        }

        return null;
    }

    /// <summary>
    /// The block quote a line is in, read as a text of its own: every line of the run of quoted lines around it with its
    /// quote signs taken off (<see cref="PastQuotes"/>), and the line's index in it; null for a line that is no quote's.
    /// </summary>
    private static (string Text, int Index)? QuoteBlock(string text, int lineStart)
    {
        bool Quoted(int start) => PastQuotes(text, start, LineEnd(text, start)) > start;
        if (!Quoted(lineStart))
        {
            return null;
        }

        var first = lineStart;
        while (first > 0 && Quoted(LineStart(text, first - 1)))
        {
            first = LineStart(text, first - 1);
        }

        var lines = new List<string>();
        var index = 0;
        for (var start = first; Quoted(start);)
        {
            if (start == lineStart)
            {
                index = lines.Count;
            }

            var end = LineEnd(text, start);
            lines.Add(text[PastQuotes(text, start, end)..end]);
            var next = text.IndexOf('\n', end);
            if (next < 0)
            {
                break;
            }

            start = next + 1;
        }

        return (string.Join("\n", lines), index);
    }

    /// <summary>A heading command on a line of number signs or a plain line: the marks put in, changed or taken away; with the heading's words as they should read after (a plain line's words escaped, <see cref="Escaped"/>).</summary>
    private static (MarkdownChange Change, string Words) SetNumberSigns(string text, HeadingLine line, int caret, int level)
    {
        var prefix = level == 0 ? string.Empty : new string('#', level) + " ";
        var content = text[(line.Start + line.Prefix)..LineEnd(text, line.Start)];
        var written = line.Level == 0 && level > 0 ? Escaped(content) : content;
        var words = line.Level > 0 ? MarkdownOutline.HeadingText(new string('#', line.Level) + " " + content, line.Level) : written.Trim();
        // The caret keeps its place in the line's content, past the escape when it was after its place; from inside the
        // old marks it goes to the content's start.
        var inLine = caret - line.Start;
        var column = inLine - line.Prefix;
        if (written != content && column >= written.LastIndexOf('\\'))
        {
            column++;
        }

        var moved = line.Start + (inLine <= line.Prefix ? prefix.Length : Math.Min(column, written.Length) + prefix.Length);
        var said = level == 0 ? "No heading" : $"Heading {level}";
        // Only the marks change, unless the words got their escape.
        return written == content
            ? (new MarkdownChange(line.Start, line.Prefix, prefix, moved, said), words)
            : (new MarkdownChange(line.Start, line.Prefix + content.Length, prefix + written, moved, said), words);
    }

    /// <summary>
    /// A heading command on an underlined (setext) heading (K3f, L4): a level writes it as a heading of number signs of
    /// that level, its lines of words joined by a space and its underline taken away; no level takes the underline away
    /// and leaves the words as they were. One change, so one step for Ctrl+Z. The caret keeps its place in the words;
    /// from the underline it goes to the words' start, or with no level to their end. What is in front of the words on
    /// the first line (an item's marker, the indentation) stays (K3g, L3).
    /// </summary>
    private static (MarkdownChange Change, string Words) SetSetext(string text, Underlined heading, int caret, int level)
    {
        var underlineEnd = LineEnd(text, heading.Underline);
        if (level == 0)
        {
            // The underline and the line break before it go.
            var wordsEnd = LineEnd(text, LineStart(text, heading.Underline - 1));
            return (new MarkdownChange(wordsEnd, underlineEnd - wordsEnd, string.Empty, Math.Min(caret, wordsEnd), "No heading"), string.Empty);
        }

        var prefix = new string('#', level) + " ";
        var words = new System.Text.StringBuilder();
        var moved = heading.Words + prefix.Length;
        for (var at = heading.Start; at < heading.Underline; at = text.IndexOf('\n', at) + 1)
        {
            var end = LineEnd(text, at);
            var from = at == heading.Start ? heading.Words : Content(text, at);
            var to = end;
            while (to > from && text[to - 1] is ' ' or '\t')
            {
                to--;
            }

            if (words.Length > 0)
            {
                words.Append(' ');
            }

            if (caret >= at && caret <= end)
            {
                moved = heading.Words + prefix.Length + words.Length + Math.Clamp(caret - from, 0, to - from);
            }

            words.Append(text, from, to - from);
        }

        var written = Escaped(words.ToString());
        moved = Math.Min(moved, heading.Words + prefix.Length + written.Length);
        return (new MarkdownChange(heading.Words, underlineEnd - heading.Words, prefix + written, moved, $"Heading {level}"), written);
    }

    /// <summary>
    /// Words to be written after number signs with their last run of number signs escaped ("Title \#"), where that run
    /// would read as the heading's closing marks and be dropped (CommonMark 4.2; K3g, L4).
    /// </summary>
    private static string Escaped(string words)
    {
        var trimmed = words.TrimEnd(' ', '\t');
        var at = trimmed.TrimEnd('#').Length;
        return at < trimmed.Length && (at == 0 || trimmed[at - 1] is ' ' or '\t') ? words[..at] + "\\" + words[at..] : words;
    }

    /// <summary>The index of the read line that starts at or before <paramref name="start"/>, the last such.</summary>
    private static int LineIndex(IReadOnlyList<BlockLine> read, int start)
    {
        var index = 0;
        while (index + 1 < read.Count && read[index + 1].Start <= start)
        {
            index++;
        }

        return index;
    }

    /// <summary>The underlined heading whose words or underline the line <paramref name="index"/> is, as MarkdownBlocks reads it; null for none.</summary>
    private static Underlined? UnderlinedAt(IReadOnlyList<BlockLine> read, int index)
    {
        for (var i = index; i < read.Count; i++)
        {
            if (read[i].Setext > 0)
            {
                var first = read[read[i].SetextFrom];
                return read[i].SetextFrom <= index ? new Underlined(first.Start, first.Start + WordsIndex(first), read[i].Start, read[i].Setext) : null;
            }

            if (read[i].Blank || read[i].Raw)
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>Where a line's words start in it: past its indentation and, on an item's own line, its marker and the blanks after it.</summary>
    private static int WordsIndex(BlockLine line)
    {
        var at = line.Text.Length - line.Text.TrimStart(' ', '\t').Length;
        if (line.Item is { } item)
        {
            at += item.Marker.Length;
            while (at < line.Text.Length && line.Text[at] is ' ' or '\t')
            {
                at++;
            }
        }

        return at;
    }

    /// <summary>
    /// The level and the words of the heading whose first line starts at or holds <paramref name="start"/>, read again as
    /// MarkdownBlocks reads it, in a list item and past a quote's signs too; (0, "") for none. <c>Item</c>: that line opens
    /// a list item (K3h, H1).
    /// </summary>
    private static (int Level, string Words, bool Item) HeadingOn(string text, int start)
    {
        var read = MarkdownBlocks.Read(text);
        var index = LineIndex(read, start);
        var item = read[index].Item is not null;
        if (UnderlinedAt(read, index) is { } setext)
        {
            var underline = LineIndex(read, setext.Underline);
            var words = string.Join(' ', Enumerable.Range(index, underline - index).Select(i => read[i].Text[(i == index ? WordsIndex(read[i]) : 0)..].Trim()));
            return (setext.Level, words, item);
        }

        var line = read[index];
        var own = line.Text[PastQuotes(line.Text, WordsIndex(line), line.Text.Length)..];
        var level = line.Raw || (line.Item is null && MarkdownBlocks.Indentation(line.Text) > 3 && line.Items.Count == 0) ? 0 : MarkdownBlocks.HeadingLevel(own);
        return level > 0 ? (level, MarkdownOutline.HeadingText(own, level), item) : (0, string.Empty, item);
    }

    // ---- bold, italic, code ----

    /// <summary>Two asterisks around the selection or the caret's word, or taken away from around it: "Bold on", "Bold off".</summary>
    public static MarkdownChange Bold(string text, int start, int length) => Emphasis(text, start, length, 2, "Bold");

    /// <summary>One asterisk around the selection or the caret's word, or taken away: "Italic on", "Italic off". Bold text made italic has three.</summary>
    public static MarkdownChange Italic(string text, int start, int length) => Emphasis(text, start, length, 1, "Italic");

    /// <summary>Backticks around the selection or the caret's word, or taken away: "Code on", "Code off". Text that holds a backtick itself gets two.</summary>
    public static MarkdownChange Code(string text, int start, int length)
    {
        var (from, to) = Target(text, start, length, '`');
        var marks = Math.Min(RunBefore(text, from, '`'), RunAfter(text, to, '`'));
        var caret = length == 0 ? Math.Clamp(start, from, to) : to;
        if (marks > 0)
        {
            return Unwrapped(text, from, to, marks, caret, "Code off");
        }

        return Wrapped(text, from, to, text.AsSpan(from, to - from).Contains('`') ? "``" : "`", caret, "Code on");
    }

    private static MarkdownChange Emphasis(string text, int start, int length, int width, string name)
    {
        var (from, to) = Target(text, start, length, '*');
        // The asterisks on both sides: two or three are bold, one or three italic.
        var marks = Math.Min(3, Math.Min(RunBefore(text, from, '*'), RunAfter(text, to, '*')));
        var on = width == 2 ? marks >= 2 : marks % 2 == 1;
        var caret = length == 0 ? Math.Clamp(start, from, to) : to;
        return on
            ? Unwrapped(text, from, to, width, caret, name + " off")
            : Wrapped(text, from, to, new string('*', width), caret, name + " on");
    }

    /// <summary>
    /// What an inline command acts on: the selection without the blanks at its ends, or with no selection the word
    /// the caret is in or at an end of; then without the marks of this kind at its own ends, so that a selection of
    /// "**word**" and one of "word" inside it are the same thing. Empty when the caret is in no word.
    /// </summary>
    private static (int From, int To) Target(string text, int start, int length, char mark)
    {
        var from = Math.Clamp(start, 0, text.Length);
        var to = Math.Clamp(start + Math.Max(0, length), from, text.Length);
        if (to == from)
        {
            // The caret inside the marks that open or close a word is at that word: past the marks to it, when a
            // word is on one side of them only. Until 2026-11-27 the marks on both sides of the caret were taken for
            // a pair around nothing, and Italic with the caret after the first asterisk of "**word**" deleted both.
            if ((from == 0 || !IsWord(text[from - 1])) && (from == text.Length || !IsWord(text[from])))
            {
                var after = from + RunAfter(text, from, mark);
                var before = from - RunBefore(text, from, mark);
                var wordAfter = after > from && after < text.Length && IsWord(text[after]);
                var wordBefore = before < from && before > 0 && IsWord(text[before - 1]);
                if (wordAfter != wordBefore)
                {
                    from = to = wordAfter ? after : before;
                }
            }

            while (from > 0 && IsWord(text[from - 1]))
            {
                from--;
            }

            while (to < text.Length && IsWord(text[to]))
            {
                to++;
            }

            return (from, to);
        }

        while (from < to && char.IsWhiteSpace(text[from]))
        {
            from++;
        }

        while (to > from && char.IsWhiteSpace(text[to - 1]))
        {
            to--;
        }

        while (from < to && text[from] == mark)
        {
            from++;
        }

        while (to > from && text[to - 1] == mark)
        {
            to--;
        }

        return (from, to);
    }

    private static bool IsWord(char c) => char.IsLetterOrDigit(c) || c is '_' or '\'' or '-';

    private static int RunBefore(string text, int at, char mark)
    {
        var count = 0;
        while (at - count > 0 && text[at - count - 1] == mark)
        {
            count++;
        }

        return count;
    }

    private static int RunAfter(string text, int at, char mark)
    {
        var count = 0;
        while (at + count < text.Length && text[at + count] == mark)
        {
            count++;
        }

        return count;
    }

    private static MarkdownChange Wrapped(string text, int from, int to, string marks, int caret, string said) =>
        new(from, to - from, marks + text[from..to] + marks, caret + marks.Length, said);

    private static MarkdownChange Unwrapped(string text, int from, int to, int width, int caret, string said) =>
        new(from - width, to - from + 2 * width, text[from..to], caret - width, said);

    // ---- list items and block quotes ----

    /// <summary>"- " put before the caret's line, or before every line the selection touches that is no list item yet; taken away when all of them are items: "List item on", "List item off, 3 lines".</summary>
    public static MarkdownChange ListItem(string text, int start, int length) =>
        Lines(text, start, length, "List item", quote: false);

    /// <summary>"> " put before the caret's line or every line the selection touches; taken away when all of them are quoted: "Block quote on", "Block quote off".</summary>
    public static MarkdownChange BlockQuote(string text, int start, int length) =>
        Lines(text, start, length, "Block quote", quote: true);

    private static MarkdownChange Lines(string text, int start, int length, string name, bool quote)
    {
        start = Math.Clamp(start, 0, text.Length);
        var last = Math.Clamp(start + Math.Max(0, length), start, text.Length);
        // A selection that ends at the start of a line does not touch that line.
        if (last > start && text[last - 1] == '\n')
        {
            last--;
            if (last > start && text[last - 1] == '\r')
            {
                last--;
            }
        }

        var first = LineStart(text, start);
        var end = LineEnd(text, last);

        // The lines of the block, each with where it starts; the endings between them stay as they are.
        var starts = new List<int>();
        for (var at = first; ; )
        {
            starts.Add(at);
            var lineEnd = LineEnd(text, at);
            if (lineEnd >= end)
            {
                break;
            }

            at = lineEnd + (text[lineEnd] == '\r' && lineEnd + 1 < text.Length && text[lineEnd + 1] == '\n' ? 2 : 1);
        }

        var single = starts.Count == 1;
        // Empty, or in a quote nothing but its sign: such a line is carried along and not counted.
        bool Blank(int at) => Content(text, at) == LineEnd(text, at)
            || (quote && MarkLength(text, at, quote: true) is var sign && sign > 0 && at + sign == LineEnd(text, at));
        bool Counts(int at) => single || !Blank(at);
        var counted = starts.Where(Counts).ToList();
        var on = counted.Count > 0 && counted.All(at => MarkLength(text, at, quote) > 0);

        var result = new System.Text.StringBuilder();
        var caret = start;
        for (var i = 0; i < starts.Count; i++)
        {
            var at = starts[i];
            var lineEnd = LineEnd(text, at);
            var next = i + 1 < starts.Count ? starts[i + 1] : end;
            var markAt = quote ? at : Content(text, at);
            var had = MarkLength(text, at, quote);
            var delta = 0;
            result.Append(text, at, markAt - at);
            if (on)
            {
                delta = -had;
            }
            else if (had == 0 && (Counts(at) || quote))
            {
                // Inside a quote of several lines an empty line gets its sign too, so that it stays one quote.
                var mark = quote ? (Blank(at) && !single ? ">" : "> ") : "- ";
                result.Append(mark);
                delta = mark.Length;
            }

            result.Append(text, markAt + (on ? had : 0), lineEnd - markAt - (on ? had : 0));
            result.Append(text, lineEnd, next - lineEnd);
            if (single)
            {
                // The caret keeps its place in the line; from inside a mark taken away it goes to where the mark was.
                caret = start <= markAt ? start : Math.Max(markAt, start + delta);
                if (!on && start == markAt)
                {
                    caret = start + delta;
                }
            }
        }

        var said = $"{name} {(on ? "off" : "on")}" + (single ? string.Empty : $", {counted.Count} lines");
        return new MarkdownChange(first, end - first, result.ToString(), single ? caret : first + result.Length, said);
    }

    /// <summary>Where a line's content starts, after its blanks.</summary>
    private static int Content(string text, int lineStart)
    {
        var at = lineStart;
        while (at < text.Length && text[at] is ' ' or '\t')
        {
            at++;
        }

        return at;
    }

    /// <summary>
    /// How many characters the line's mark takes, 0 when it has none: for a list item "-", "*" or "+" after the
    /// line's blanks with the blank after it; for a quote ">" at the line's start, after up to three blanks, with
    /// one blank after it. A quote's length counts from the line's start, blanks before the sign included.
    /// </summary>
    private static int MarkLength(string text, int lineStart, bool quote)
    {
        var end = LineEnd(text, lineStart);
        var at = Content(text, lineStart);
        if (at >= end)
        {
            return 0;
        }

        if (quote)
        {
            if (text[at] != '>' || at - lineStart > 3)
            {
                return 0;
            }

            var after = at + 1 < end && text[at + 1] == ' ' ? at + 2 : at + 1;
            return after - lineStart;
        }

        if (text[at] is not ('-' or '*' or '+'))
        {
            return 0;
        }

        return at + 1 == end ? 1 : text[at + 1] is ' ' or '\t' ? 2 : 0;
    }

    // ---- lines ----

    private static int LineStart(string text, int at)
    {
        at = Math.Clamp(at, 0, text.Length);
        while (at > 0 && text[at - 1] != '\n')
        {
            at--;
        }

        return at;
    }

    private static int LineEnd(string text, int at)
    {
        at = Math.Clamp(at, 0, text.Length);
        while (at < text.Length && text[at] is not ('\r' or '\n'))
        {
            at++;
        }

        return at;
    }
}
