using System.Text;
using AxKit.Core;
using AxKit.Core.Transcript;

namespace AxChatLocal.Core;

/// <summary>
/// axChatLocal's conversation as the bundle's conversation window shows it (SPEC.md CH-4.2; the one contract of every
/// source: the protocol fills a model, the window reads the model): a line store without a console, as axCalc's.
/// Each message is an exchange block as axChatCloud's (the input marker, the message under <c>you:</c>, a blank line,
/// the output marker, a blank line; both markers level 1 headings), the reply under the label <c>ai:</c> (CH-4.3,
/// AX-11.12: whose words they are), its Markdown made plain (<see cref="MarkdownPlain"/>) and a heading of it a
/// heading one level deeper than its marks, as axChatCloud's stream gives them; the thinking, where a model gives it,
/// under <c>thinking:</c>, hidden until <see cref="ShowThinking"/>. The reply grows in place as its events come
/// (<see cref="Take"/>): its last line may still be partial, and the caret is the view's to keep (AX-7, rule 1). Its
/// end gets a line when the end is not the model's own (CH-4.5, CH-4.6): "stopped", "Cut off at the length limit",
/// "The model refused", "Failed: ...". Single threaded: the window hands it the events on its own thread.
/// </summary>
public sealed class ChatTranscript : LineStore
{
    public const string YouLabel = "you:";

    /// <summary>The reply's label (CH-4.3; the maintainer's decision of 2026-11-25): the same for every model and server.</summary>
    public const string AiLabel = "ai:";

    public const string ThinkingLabel = "thinking:";

    /// <summary>
    /// Where c and a stop (CH-8.2): the first line of each reply, under <see cref="AiLabel"/>, and the first line of each
    /// thinking block, under <see cref="ThinkingLabel"/>, while the thinking is shown (a hidden line is out of the view).
    /// With <see cref="ReplyStopAfter"/>, one stop per block.
    /// </summary>
    public static bool ReplyStop(Line line) =>
        line.Kind == LineKind.ClaudeReply
        || (line.Kind == LineKind.Thinking && (line.Text == ThinkingLabel || line.Text.StartsWith(ThinkingLabel + " ", StringComparison.Ordinal)));

    /// <summary>The rule about the line before a stop of <see cref="ReplyStop"/>: a thinking line under another thinking line is inside its block, never a stop of its own.</summary>
    public static bool ReplyStopAfter(Line line, Line before) => line.Kind != LineKind.Thinking || before.Kind != LineKind.Thinking;

    public const string StoppedLine = "stopped";

    public const string LengthLine = "Cut off at the length limit";

    public const string RefusedLine = "The model refused";

    public const string NoReplyLine = "The model gave no reply";

    private readonly StringBuilder _reply = new();
    private readonly StringBuilder _thinking = new();
    private readonly List<Line> _replyLines = [];
    private readonly List<Line> _thinkingLines = [];
    private bool _showThinking;

    /// <summary>The model the caution in the conversation names; null while it holds none (<see cref="AddCaution"/>).</summary>
    private string? _cautionFor;

    /// <summary>A request runs: from <see cref="Send"/> until its end or failure.</summary>
    public bool Working { get; private set; }

    /// <summary>The reply's words so far, as the model wrote them (the Markdown source): what the conversation keeps of it.</summary>
    public string ReplySource => _reply.ToString();

    /// <summary>The reply's plain lines so far, the last perhaps partial: what is spoken (<see cref="ReplySpeech"/>).</summary>
    public IReadOnlyList<string> ReplyLines => [.. MarkdownPlain.Plain(SourceLines(_reply))];

    /// <summary>The tokens of the last request and its reply, when the server said them (CH-4.7); 0 when not.</summary>
    public int TokensIn { get; private set; }

    public int TokensOut { get; private set; }

    /// <summary>The tokens of the conversation so far: the last request's, which holds every turn, and its reply's.</summary>
    public int ConversationTokens => TokensIn + TokensOut;

    /// <summary>Options, Conversations, Show the model's thinking (CH-4.3): the thinking lines shown or hidden, at once.</summary>
    public bool ShowThinking
    {
        get => _showThinking;
        set
        {
            _showThinking = value;
            foreach (var line in _lines.Where(line => line.Kind == LineKind.Thinking))
            {
                line.ChromeHidden = !value;
            }

            RaiseChanged();
        }
    }

    /// <summary>A message sent (CH-4.1): its exchange block at the end, a request running, the reply to come empty.</summary>
    public void Send(string message, string replyFrom) => Block(message, replyFrom, stamped: true);

    private void Block(string message, string replyFrom, bool stamped)
    {
        ExchangeCount++;
        var stamp = TimeStamps && stamped ? $" ({Clock():HH:mm})" : string.Empty;
        _lines.Add(Final(LineKind.InputMarker, $"# Input {ExchangeCount}{stamp}", 1));
        var first = true;
        foreach (var text in message.Replace("\r\n", "\n").Split('\n'))
        {
            _lines.Add(Final(LineKind.UserMessage, first ? $"{YouLabel} {text.TrimEnd()}" : text.TrimEnd()));
            first = false;
        }

        _lines.Add(Final(LineKind.UserMessage, string.Empty));
        _lines.Add(Final(LineKind.OutputMarker, $"# Output {ExchangeCount} Reply from {replyFrom}{stamp}", 1));
        _lines.Add(Final(LineKind.UserMessage, string.Empty));
        _reply.Clear();
        _thinking.Clear();
        _replyLines.Clear();
        _thinkingLines.Clear();
        Working = true;
        Trim();
        RaiseChanged();
    }

    /// <summary>The events of one batch, in order, then one change for the view.</summary>
    public void Take(IEnumerable<ChatEvent> events)
    {
        foreach (var one in events)
        {
            TakeOne(one);
        }

        RaiseChanged();
    }

    private void TakeOne(ChatEvent one)
    {
        switch (one.Kind)
        {
            case ChatEventKind.Text:
                _reply.Append(one.Text);
                Sync(_replyLines, ReplyLines, LineKind.ClaudeReply, AiLabel, hidden: false);
                break;
            case ChatEventKind.Thinking:
                _thinking.Append(one.Text);
                Sync(_thinkingLines, [.. SourceLines(_thinking)], LineKind.Thinking, ThinkingLabel, hidden: !_showThinking);
                break;
            case ChatEventKind.ToolCallAsked:
                // CH-6.3, CH-D6: shown, never carried out.
                _lines.Add(Final(LineKind.Tool, $"The model asked to use {one.Text}; axChatLocal runs no tools"));
                break;
            case ChatEventKind.Usage:
                TokensIn = one.TokensIn;
                TokensOut = one.TokensOut;
                break;
            case ChatEventKind.Finished when Working:
                Working = false;
                var end = one.Why switch
                {
                    FinishReason.Stopped => StoppedLine,
                    FinishReason.Length => LengthLine,
                    FinishReason.Refused => RefusedLine,
                    FinishReason.Ended when _replyLines.Count == 0 => NoReplyLine,
                    _ => null,
                };
                if (end is not null)
                {
                    _lines.Add(Final(LineKind.TurnSummary, end));
                }

                break;
            case ChatEventKind.Failed when Working:
                Working = false;
                _lines.Add(Final(LineKind.Error, "Failed: " + one.Text));
                break;
        }
    }

    /// <summary>A line of the app's own, "System: …", at the end of the text (the connection's, an update's).</summary>
    public override void AddSystemLine(string text)
    {
        _lines.Add(Final(LineKind.System, "System: " + text));
        RaiseChanged();
    }

    /// <summary>
    /// The caution over the replies (CH-6.1, root rule 11; <see cref="AiCaution.Replies"/>) for <paramref name="who"/>,
    /// written when the conversation since its start holds none for that model: at the first connection, at a
    /// connection to another model, and again after <see cref="Clear"/>, so that the conversation and its saved text
    /// always carry it. True when it was written.
    /// </summary>
    public bool AddCaution(string who)
    {
        if (_cautionFor == who)
        {
            return false;
        }

        AddSystemLine(AiCaution.Replies(who));
        _cautionFor = who;
        return true;
    }

    /// <summary>
    /// A message taken back that could not go back into the field, since the field held other text (CH-4.6): written
    /// out whole at the end of the conversation, after the words that say why, so that nothing typed is lost.
    /// </summary>
    public void AddTakenBack(string message)
    {
        AddSystemLine(TakenBackLine);
        foreach (var text in message.Replace("\r\n", "\n").Split('\n'))
        {
            _lines.Add(Final(LineKind.UserMessage, text.TrimEnd()));
        }

        RaiseChanged();
    }

    /// <summary>What an exchange left out of what is sent (CH-5.2) carries at the end of its two markers.</summary>
    public const string NotSentMark = " (not sent)";

    /// <summary>
    /// The exchanges of these numbers marked as not sent (CH-5.2): their input and output markers end with
    /// <see cref="NotSentMark"/>, so that i and o read it; the lines stay.
    /// </summary>
    public void MarkNotSent(IEnumerable<int> exchanges)
    {
        foreach (var number in exchanges.Where(number => number > 0))
        {
            foreach (var line in _lines.Where(line => (line.Kind == LineKind.InputMarker && (line.Text == $"# Input {number}" || line.Text.StartsWith($"# Input {number} ", StringComparison.Ordinal)))
                || (line.Kind == LineKind.OutputMarker && line.Text.StartsWith($"# Output {number} ", StringComparison.Ordinal))))
            {
                if (!line.Text.EndsWith(NotSentMark, StringComparison.Ordinal))
                {
                    line.Text += NotSentMark;
                }
            }
        }

        RaiseChanged();
    }

    /// <summary>
    /// A kept conversation drawn again (CH-5.3): each message and its reply an exchange block as they were sent,
    /// without time stamps (the times are not kept), numbered from the next exchange on, the exchanges left out
    /// marked (<see cref="MarkNotSent"/>). The turns alternate, a message and its reply (<see cref="Conversation.Load"/>).
    /// </summary>
    public void Restore(IReadOnlyList<Turn> turns, string replyFrom)
    {
        var notSent = new List<int>();
        for (var i = 0; i + 1 < turns.Count; i += 2)
        {
            Block(turns[i].Text, replyFrom, stamped: false);
            TakeOne(ChatEvent.Words(turns[i + 1].Text));
            TakeOne(ChatEvent.Ended(FinishReason.Ended));
            if (turns[i].LeftOut)
            {
                notSent.Add(ExchangeCount);
            }
        }

        MarkNotSent(notSent);
    }

    /// <summary>The line over a message written out by <see cref="AddTakenBack"/>.</summary>
    public const string TakenBackLine = "The message got no reply and is not in the conversation; the field held other text, so it is written out here:";

    /// <summary>A new conversation (CH-4.8): the lines gone, the numbers from 1 again, the caution due again.</summary>
    public void Clear()
    {
        _cautionFor = null;
        _lines.Clear();
        _replyLines.Clear();
        _thinkingLines.Clear();
        _reply.Clear();
        _thinking.Clear();
        ExchangeCount = 0;
        TokensIn = 0;
        TokensOut = 0;
        Working = false;
        ResetBookmarks();
        RaiseChanged();
    }

    /// <summary>No console draws here, so there is no frame to complete: the lines are as they were added.</summary>
    protected override void CompleteFrame() => RaiseChanged();

    /// <summary>
    /// A block of lines brought to the texts given: each line's text and heading level set in place, new lines put
    /// after the block's last (or at the end), lines past the texts taken away. The first line carries the label;
    /// a heading's marks give its level and leave its text, as axChatCloud's stream model does.
    /// </summary>
    private void Sync(List<Line> block, IReadOnlyList<string> texts, LineKind firstKind, string label, bool hidden)
    {
        for (var i = 0; i < texts.Count; i++)
        {
            var text = texts[i].TrimEnd();
            var level = HeadingLevel(text);
            if (i == 0)
            {
                var bare = level > 0 ? text.TrimStart('#').TrimStart(' ') : text;
                text = bare.Length > 0 ? $"{label} {bare}" : label;
            }

            if (i < block.Count)
            {
                block[i].Text = text;
                block[i].HeadingLevel = level;
                continue;
            }

            var line = NewLine(i == 0 ? firstKind : firstKind == LineKind.Thinking ? LineKind.Thinking : LineKind.Plain, text, level);
            line.Committed = true;
            line.ChromeHidden = hidden;
            var at = block.Count == 0 ? _lines.Count : _lines.LastIndexOf(block[^1]) + 1;
            _lines.Insert(at <= 0 ? _lines.Count : at, line);
            block.Add(line);
        }

        while (block.Count > texts.Count)
        {
            _lines.Remove(block[^1]);
            block.RemoveAt(block.Count - 1);
        }
    }

    /// <summary>A text's lines, the blank lines before its first words left out (a model may start with a line break).</summary>
    private static string[] SourceLines(StringBuilder text)
    {
        var source = text.ToString().Replace("\r\n", "\n").TrimStart('\n', '\r', ' ');
        return source.Length == 0 ? [] : source.Split('\n');
    }

    /// <summary>The level of a line written as a Markdown heading, one to six marks and a space: one deeper than its marks, so that the exchange markers stay the only level 1; 0 for any other line.</summary>
    private static int HeadingLevel(string text)
    {
        var marks = 0;
        while (marks < text.Length && text[marks] == '#')
        {
            marks++;
        }

        return marks is >= 1 and <= 6 && marks < text.Length && text[marks] == ' ' ? Math.Min(marks + 1, 6) : 0;
    }

    private Line Final(LineKind kind, string text, int headingLevel = 0)
    {
        var line = NewLine(kind, text, headingLevel);
        line.Committed = true;
        return line;
    }
}
