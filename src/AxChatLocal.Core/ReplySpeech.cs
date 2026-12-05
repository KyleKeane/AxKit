using System.Text;
using AxKit.Core.Transcript;

namespace AxChatLocal.Core;

/// <summary>
/// The reply spoken a sentence at a time as it arrives (SPEC.md CH-4.4): its plain lines joined as axChatCloud joins a
/// reply's lines (<see cref="Utterance"/>: a line that ends without a pause of its own gets a full stop), and of that
/// text the part not yet said up to its last finished sentence: a full stop, a question or an exclamation mark or an
/// ellipsis followed by a space, which the end of every finished line also gives. The last line, still being written,
/// is said once a sentence in it ends; at the reply's end the rest is said. A heading is said without its marks; a
/// blank line adds nothing. The thinking is never said. Pure; one per reply (<see cref="Reset"/>).
/// </summary>
public sealed class ReplySpeech
{
    private static readonly char[] SentenceEnds = ['.', '!', '?', '…'];

    /// <summary>How many characters of the joined text have been said.</summary>
    private int _said;

    /// <summary>
    /// The words to say now, or null when no sentence finished since the last call: <paramref name="lines"/> are the
    /// reply's plain lines so far, the last perhaps partial; <paramref name="ended"/> says the reply is over, and then
    /// everything not yet said is said.
    /// </summary>
    public string? Next(IReadOnlyList<string> lines, bool ended)
    {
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

    /// <summary>A new reply: nothing of it said.</summary>
    public void Reset() => _said = 0;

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
