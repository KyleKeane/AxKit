namespace AxKit.Core;

/// <summary>
/// A sentence of axKit's own with named holes, "{app}'s questions appear in place of {where}.", and the one way a
/// name is put into it (the maintainer, 2026-12-30: every name through simple template replacement, so that
/// localization is easier later). The sentence is a constant of the table that holds it and the hole's name a code
/// name; a translation later replaces the constant and nothing else. <see cref="TextTemplate"/> is the user's own
/// templates, with their three marks.
/// </summary>
public static class TextHoles
{
    /// <summary>
    /// The sentence with each hole filled by the value given under its name, in one pass: what comes in through a
    /// hole is never read for holes itself, so a path or a file's name that holds a brace stays as it is. Every
    /// opening brace of the sentence starts a hole; one that is given no value, or never closes, throws, so that the
    /// test of the piece that fills it fails and a misspelt hole is never shown or spoken.
    /// </summary>
    public static string Fill(string sentence, params (string Hole, string Value)[] values)
    {
        var text = new System.Text.StringBuilder(sentence.Length);
        var at = 0;
        for (var open = sentence.IndexOf('{'); open >= 0; open = sentence.IndexOf('{', at))
        {
            var close = sentence.IndexOf('}', open);
            var hole = close < 0 ? sentence[open..] : sentence[(open + 1)..close];
            var given = Array.FindIndex(values, value => value.Hole == hole);
            if (close < 0 || given < 0)
            {
                throw new ArgumentException($"No value for the hole {hole} of the sentence: {sentence}", nameof(values));
            }

            text.Append(sentence, at, open - at).Append(values[given].Value);
            at = close + 1;
        }

        return text.Append(sentence, at, sentence.Length - at).ToString();
    }
}
