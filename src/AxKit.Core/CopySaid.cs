namespace AxKit.Core;

/// <summary>
/// The line said after the user's own Copy or Cut of selected text in a text of axKit (docs/axKit/SPEC.md AX-7.3d;
/// the maintainer's choice of 2026-12-17, "the word and how the text begins"): the word, then the first words of the
/// text, then how many more there are, "Copied: The quick brown fox, and 40 more words.". A word is a run of
/// characters between white space (spaces, tabs, line breaks). The words said are at most
/// <see cref="MostCharacters"/> characters together, so a long address or a long token is not read out whole. In a
/// sensitive app the word alone, "Copied.", never a character of the text. The line is said and never recorded: the
/// recent actions get the word alone, and no log holds it.
/// </summary>
public static class CopySaid
{
    /// <summary>The word of a copy.</summary>
    public const string Copied = "Copied";

    /// <summary>The word of a cut.</summary>
    public const string Cut = "Cut";

    /// <summary>What is said in place of the words when the text has none (spaces and line breaks alone).</summary>
    public const string NoWords = "no words";

    /// <summary>How many of the text's first words are said.</summary>
    public const int FirstWords = 4;

    /// <summary>The most characters the words said take together; past it the text's first characters are said, cut there.</summary>
    public const int MostCharacters = 60;

    /// <summary>
    /// The line: "Copied: one two." for a text of four words or fewer (a text that ends in a full stop, a question
    /// mark or an exclamation mark keeps its own and gets no second one), "Copied: alpha beta gamma delta, and 1 more
    /// word." past four, "Copied: no words." for a text without any, and the bare "Copied." in a sensitive app.
    /// </summary>
    /// <param name="word"><see cref="Copied"/> or <see cref="Cut"/>.</param>
    /// <param name="text">The text copied or cut.</param>
    /// <param name="sensitive">Whether the window is of a sensitive app, where nothing of the text is said.</param>
    public static string Line(string word, string text, bool sensitive)
    {
        if (sensitive)
        {
            return word + ".";
        }

        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return $"{word}: {NoWords}.";
        }

        var said = string.Join(' ', words.Take(FirstWords));
        if (said.Length > MostCharacters)
        {
            said = said[..MostCharacters].TrimEnd();
        }

        var more = words.Length - FirstWords;
        return more switch
        {
            // A text that ends its own sentence, "The end.", is not given a second full stop.
            <= 0 => said[^1] is '.' or '!' or '?' ? $"{word}: {said}" : $"{word}: {said}.",
            1 => $"{word}: {said}, and 1 more word.",
            _ => $"{word}: {said}, and {more} more words.",
        };
    }
}
