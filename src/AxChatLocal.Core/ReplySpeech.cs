using System.Text;
using AxKit.Core.Transcript;

namespace AxChatLocal.Core;

/// <summary>
/// The reply spoken a sentence at a time as it arrives (SPEC.md CH-4.4): its plain lines joined as axChatCloud joins a
/// reply's lines (<see cref="Utterance"/>: a line that ends without a pause of its own gets a full stop), and of that
/// text the part not yet said up to its last finished sentence: a full stop, a question or an exclamation mark or an
/// ellipsis followed by a space, which the end of every finished line also gives. The last line, still being written,
/// is said once a sentence in it ends; at the reply's end the rest is said. A heading is said without its marks; a
/// blank line adds nothing. The thinking is never said. Once the user has pressed a key in the window while the reply
/// is read (<see cref="Silence"/>, the maintainer's word of 2026-12-05), nothing more of that reply is said: its end
/// alone, which the window says without words in front. Pure; one per reply (<see cref="Reset"/>, which reads the next
/// reply from its start again).
/// </summary>
public sealed class ReplySpeech
{
    private static readonly char[] SentenceEnds = ['.', '!', '?', '…'];

    /// <summary>How many characters of the joined text have been said.</summary>
    private int _said;

    /// <summary>Whether the user pressed a key while this reply was read: nothing more of it is said (<see cref="Silence"/>).</summary>
    public bool Silenced { get; private set; }

    /// <summary>
    /// The user pressed a key in the window (any key: Ctrl alone, NVDA's key to stop speech, a move, typing, a menu, a
    /// command): from now on nothing more of this reply is said, its last words at the end included. A plain flag, no
    /// time: the next reply (<see cref="Reset"/>) is read again.
    /// </summary>
    public void Silence() => Silenced = true;

    /// <summary>
    /// The words to say now, or null when no sentence finished since the last call, the reply is
    /// <see cref="Silenced"/> or <paramref name="mode"/> says none: <paramref name="lines"/> are the reply's plain lines
    /// so far, the last perhaps partial; <paramref name="ended"/> says the reply is over, and then everything not yet
    /// said is said. Options, Speech (CH-4.4, axChatCloud's three choices): all lines; the first lines, which for a
    /// reply, one message under <c>ai:</c>, is its first line with text, said whole once a line follows it or the reply
    /// ends, and nothing after it; or none.
    /// </summary>
    public string? Next(IReadOnlyList<string> lines, bool ended, ReplySpeechMode mode = ReplySpeechMode.All)
    {
        if (Silenced || mode == ReplySpeechMode.None)
        {
            return null;
        }

        if (mode == ReplySpeechMode.FirstLines)
        {
            (lines, ended) = FirstLine(lines, ended);
        }

        var text = Joined(lines);
        var end = ended ? text.Length : LastSentenceEnd(text);
        if (end <= _said)
        {
            return null;
        }

        var words = text[_said..end].Trim();
        _said = end;
        return words.Length > 0 ? words : null;
    }

    /// <summary>A new reply: nothing of it said, and it is read from its start (not <see cref="Silenced"/>).</summary>
    public void Reset()
    {
        _said = 0;
        Silenced = false;
    }

    /// <summary>The reply's first line with text alone, and whether it is finished: a line follows it, or the reply is over. No line with text yet: none, and not finished.</summary>
    private static (IReadOnlyList<string> Lines, bool Ended) FirstLine(IReadOnlyList<string> lines, bool ended)
    {
        for (var i = 0; i < lines.Count; i++)
        {
            if (lines[i].Trim().Length > 0)
            {
                return ([lines[i]], ended || i + 1 < lines.Count);
            }
        }

        return ([], ended);
    }

    /// <summary>The lines as one text to say, the blank ones left out and a heading's marks taken away.</summary>
    public static string Joined(IReadOnlyList<string> lines)
    {
        var text = new StringBuilder();
        foreach (var line in lines)
        {
            var said = line.Trim();
            if (said.StartsWith('#'))
            {
                said = said.TrimStart('#').Trim();
            }

            if (said.Length > 0)
            {
                Utterance.Append(text, said, joinedToPrevious: false);
            }
        }

        return text.ToString();
    }

    /// <summary>
    /// The reply's last words as they are said in front of its end's words: with a full stop where they close with no
    /// mark of their own (a reply cut off mid-sentence), so that the end is heard apart from them: "a vast, deep body.
    /// Cut off at the length limit", not "a vast, deep body Cut off" (window script 16, 2026-12-06).
    /// </summary>
    public static string Closed(string words)
    {
        var said = words.TrimEnd();
        return said.Length == 0 || Array.IndexOf(SentenceEnds, said[^1]) >= 0 || said[^1] is ':' or ';' ? said : said + ".";
    }

    /// <summary>Where the last finished sentence of the text ends: after its mark, before the space that follows it; 0 when none has.</summary>
    private static int LastSentenceEnd(string text)
    {
        for (var i = text.Length - 2; i >= 0; i--)
        {
            if (Array.IndexOf(SentenceEnds, text[i]) >= 0 && char.IsWhiteSpace(text[i + 1]))
            {
                return i + 1;
            }
        }

        return 0;
    }
}
