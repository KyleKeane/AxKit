using System.Text;
using AxKit.Core.Transcript;

namespace AxChatCloud.Core.Transcript;

/// <summary>How much of Claude's replies is spoken as it arrives (FR-7.4): nothing, the first line of each message, or every line.</summary>
public enum ReplySpeechMode
{
    None,

    /// <summary>The <c>claude:</c> row of each message, where Claude says what it is doing or what it found, an <c>error:</c> row and a <c>thinking:</c> row.</summary>
    FirstLines,

    /// <summary>The <c>claude:</c>, <c>error:</c> or <c>thinking:</c> row and its unlabelled continuation rows; tool output never.</summary>
    All,
}

/// <summary>
/// What a change of the conversation brought from Claude: a new visible line (the tick, FR-7.8), a tool call row that
/// is new or rewritten (the tool tick, FR-7.8), the reply and tool call text that became final (speech, FR-7.4), and
/// the lines behind that text in order (the window holds them while Claude may turn out to be asking, D33). The list
/// is reused by the next pass, so it is read at once.
/// </summary>
public readonly record struct Arrival(bool NewLine, bool ToolCall, string? Speech, IReadOnlyList<Line> SpokenLines);

/// <summary>
/// One pass over the conversation at every change of it, shared by the tick and by speaking replies. The tick wants to
/// know whether a visible line from Claude arrived: any line that is not one of the app's own. Speech wants the reply
/// lines after the newest output marker that became final since the last pass, as one utterance: a line is final when
/// it is committed, followed by another visible line, or Claude is idle. An <c>error:</c> row is a reply line too: when
/// the login has lapsed it is Claude's whole answer, and a turn that said only Sent, Responding and Done left the user
/// without a word of why. So is a <c>thinking:</c> row, the text of a thinking block, spoken with its label first. Claude writes a whole message at once, so one change often finishes many lines; one
/// notification per line was a burst that NVDA cut short after the first few, and one utterance per change also reads
/// as prose (D32). A line counts as spoken by identity and text. The <c>tool:</c> row of each tool call joins the
/// utterance when asked for, whatever the reply mode; it is final at once. The same rows, new or rewritten, are
/// reported for the tool tick whatever is spoken. The record of an answered question ("User answered Claude's
/// questions:" and a row per question, <see cref="LineKind.AnswerRecord"/>) is skipped like a marker (FR-7.4b): it is
/// Claude Code's words about the user, not Claude's reply.
/// </summary>
public sealed class Arrivals
{
    private readonly Dictionary<int, string> _spoken = [];
    private readonly Dictionary<int, string> _toolRows = [];
    private readonly HashSet<int> _present = [];
    private Line? _first;
    private readonly List<Line> _candidates = [];
    private readonly List<Line> _spokenNow = [];
    private readonly StringBuilder _text = new();
    private int _contentLines;

    /// <summary>
    /// The texts spoken since the newest output marker: a line whose text was spoken in the same exchange is not spoken
    /// again. The next exchange starts empty.
    /// </summary>
    private readonly HashSet<string> _spokenInExchange = [];

    private int _exchangeMarker = -1;

    /// <summary>The row that names a tool call, <c>tool: Read (a.txt)</c>; the rows of its output are never spoken.</summary>
    public static bool IsToolCall(Line line) => line.Kind == LineKind.Tool && line.Text.StartsWith(ClaudeCodeTexts.ToolLabel, StringComparison.Ordinal);

    /// <summary>Looks at the conversation after a change: whether a line from Claude arrived, and what to speak: the reply in <paramref name="mode"/>, and each tool call when <paramref name="toolCalls"/> is set.</summary>
    public Arrival Update(IReadOnlyList<Line> lines, bool working, ReplySpeechMode mode, bool toolCalls)
    {
        _candidates.Clear();
        var content = 0;
        var toolCall = false;
        var lastVisible = -1;
        var afterMarker = false;
        var inReply = false;
        var inPrint = false;
        var marker = -1;
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (line.Hidden)
            {
                continue;
            }

            lastVisible = i;
            if (line.IsMarker)
            {
                if (line.Kind == LineKind.OutputMarker)
                {
                    // A new exchange: what came before it was final, and spoken, in earlier passes.
                    _candidates.Clear();
                    afterMarker = true;
                    inReply = false;
                    marker = line.Id;
                }

                continue;
            }

            content++;
            if (IsToolCall(line) && (!_toolRows.TryGetValue(line.Id, out var known) || known != line.Text))
            {
                _toolRows[line.Id] = line.Text;
                toolCall = true;
            }

            // What a slash command printed (LineKind.CommandOutput, FR-16.7) is spoken as a reply is, also when no
            // exchange came before it: its rows are a block of their own.
            if (line.Kind == LineKind.CommandOutput)
            {
                inPrint = true;
            }
            else if (line.Kind != LineKind.Plain)
            {
                inPrint = false;
            }

            if ((!afterMarker && !inPrint) || (mode == ReplySpeechMode.None && !toolCalls))
            {
                continue;
            }

            // Claude Code's record of an answered question (FR-7.4b) is not Claude's reply: never spoken, since the
            // user heard "Sent" with the answer, and the reply's own lines after it are spoken as those before it.
            if (line.Kind == LineKind.AnswerRecord)
            {
                continue;
            }

            // An error: row opens a reply like a claude: row: it is Claude's whole answer when the login has lapsed. A
            // thinking: row opens one too, spoken with its label first, so that it is heard for what it is.
            if (line.Kind is LineKind.ClaudeReply or LineKind.Error or LineKind.CommandOutput or LineKind.Thinking)
            {
                inReply = true;
            }
            else if (line.Kind != LineKind.Plain)
            {
                inReply = false;
            }

            var wanted = inReply
                ? mode == ReplySpeechMode.All || (mode == ReplySpeechMode.FirstLines && line.Kind is (LineKind.ClaudeReply or LineKind.Error or LineKind.CommandOutput or LineKind.Thinking))
                : toolCalls && IsToolCall(line);
            if (wanted && line.Text.Length > 0)
            {
                _candidates.Add(line);
            }
        }

        if (marker != _exchangeMarker)
        {
            _exchangeMarker = marker;
            _spokenInExchange.Clear();
        }

        if (lines.Count > 0 && !ReferenceEquals(lines[0], _first))
        {
            // The conversation was trimmed from the front (FR-3.6) or cleared: what was remembered about lines that
            // are gone goes too. By membership, since the ids are not in list order (a marker inserted later is newer).
            _first = lines[0];
            _present.Clear();
            for (var i = 0; i < lines.Count; i++)
            {
                _present.Add(lines[i].Id);
            }

            Forget(_spoken, _present);
            Forget(_toolRows, _present);
        }

        var newLine = content > _contentLines;
        _contentLines = content;
        return new Arrival(newLine, toolCall, Speech(lines, lastVisible, working), _spokenNow);
    }

    /// <summary>A line's text as spoken: the first row of a command's print without its Markdown backticks (shown as printed).</summary>
    public static string SpokenText(Line line) =>
        line.Kind == LineKind.CommandOutput ? line.Text.Replace("`", string.Empty, StringComparison.Ordinal) : line.Text;

    /// <summary>The lines remembered as spoken or seen; for the test that keeps the memory bounded.</summary>
    public int Remembered => _spoken.Count + _toolRows.Count;

    private static void Forget(Dictionary<int, string> known, HashSet<int> present)
    {
        foreach (var id in known.Keys.Where(id => !present.Contains(id)).ToList())
        {
            known.Remove(id);
        }
    }

    /// <summary>
    /// Treats every line now in the conversation as spoken: an older conversation shown at a start is not read out,
    /// and a mode chosen in the menu starts with what arrives next.
    /// </summary>
    public void Skip(IReadOnlyList<Line> lines)
    {
        foreach (var line in lines)
        {
            _spoken[line.Id] = line.Text;
            if (IsToolCall(line))
            {
                _toolRows[line.Id] = line.Text;
            }
        }
    }

    private string? Speech(IReadOnlyList<Line> lines, int lastVisible, bool working)
    {
        _spokenNow.Clear();
        if (_candidates.Count == 0)
        {
            return null;
        }

        _text.Clear();
        foreach (var line in _candidates)
        {
            // Every candidate but the last visible line has a visible line after it. A tool row is complete when it
            // is written, and waiting for the next line would hold it until the tool has finished.
            var final = line.Committed || !working || line.Kind == LineKind.Tool || !ReferenceEquals(line, lines[lastVisible]);
            if (final && (!_spoken.TryGetValue(line.Id, out var spoken) || spoken != line.Text))
            {
                _spoken[line.Id] = line.Text;
                // A line already spoken in this exchange is not spoken again.
                if (_spokenInExchange.Add(line.Text))
                {
                    // The lines join as one utterance (Utterance).
                    Utterance.Append(_text, SpokenText(line), line.JoinedToPrevious);
                    _spokenNow.Add(line);
                }
            }
        }

        return _text.Length == 0 ? null : _text.ToString();
    }
}
