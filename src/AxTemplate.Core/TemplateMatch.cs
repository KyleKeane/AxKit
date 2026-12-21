using AxKit.Core;

namespace AxTemplate.Core;

/// <summary>
/// Finding a template by what was typed (SPEC.md TP-3.2): every word must be found, in any order and without regard
/// to case, in the template's name or in its text. Templates whose name holds all the words come first, in the
/// order of their names inside TextMatch's rank (the name starting with the first word, then one with a word
/// starting with it, then the rest); then those that need their text for a word. Case and accents are ignored. An empty field lists every template, the ones
/// used last first, then the others by name.
/// </summary>
public static class TemplateMatch
{
    /// <summary>The templates that match <paramref name="typed"/>, in the order the list shows them. <paramref name="recent"/> holds the names used last, newest first.</summary>
    public static IReadOnlyList<Template> Find(IReadOnlyList<Template> templates, string typed, IReadOnlyList<string> recent)
    {
        var words = typed.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length == 0)
        {
            var used = recent
                .Select(name => templates.FirstOrDefault(template => string.Equals(template.Title, name, StringComparison.OrdinalIgnoreCase)))
                .Where(template => template is not null)
                .Select(template => template!)
                .Distinct()
                .ToList();
            return [.. used, .. templates.Where(template => !used.Contains(template))];
        }

        // The names by TextMatch's rank (AX-10.3): the name starting with the first word, then one with a word
        // starting with it, then the rest; within a rank the order of the names. Then the ones that need their text.
        var folded = TextMatch.Words(typed);
        var byName = templates
            .Select(template => (Template: template, Rank: TextMatch.Rank(TextMatch.Fold(template.Title), folded)))
            .Where(found => found.Rank is not null)
            .OrderBy(found => found.Rank)
            .Select(found => found.Template)
            .ToList();
        var byText = templates
            .Where(template => !byName.Contains(template) && folded.All(word => Holds(template.Title, word) || Holds(template.Text, word)))
            .ToList();
        return [.. byName, .. byText];
    }

    /// <summary>
    /// The templates Replace at once could mean by <paramref name="text"/> (TP-4.10, the assistant's rule for the
    /// maintainer's "best match", his ear owed): the one whose name is the text, case aside, alone; else every template whose name has, for each
    /// word of the text, a word that starts with it ("intro let" fits "Intro letter"), in the order of the list. A
    /// word found inside a word of the name ("in" in "Link") fits nothing, and a template's text is never looked at:
    /// the wrong text over the user's word is the one thing that key must not do. Empty for an empty text, for one of
    /// several lines, which is no name, and for a text with no word.
    /// </summary>
    public static IReadOnlyList<Template> Fitting(IReadOnlyList<Template> templates, string text)
    {
        var typed = text.Trim();
        if (typed.Length == 0 || typed.AsSpan().IndexOfAny('\r', '\n') >= 0)
        {
            return [];
        }

        if (templates.FirstOrDefault(template => string.Equals(template.Title.Trim(), typed, StringComparison.OrdinalIgnoreCase)) is { } named)
        {
            return [named];
        }

        var words = WordsOf(typed);
        return words.Count == 0 ? [] : [.. templates.Where(template => StartsWords(WordsOf(template.Title), words))];
    }

    /// <summary>
    /// The one template Replace at once puts in (TP-4.10): <see cref="Fitting"/>'s when it gives exactly one; null when
    /// it gives none or several, where nothing is replaced and the sound of nothing found plays.
    /// </summary>
    public static Template? Best(IReadOnlyList<Template> templates, string text) =>
        Fitting(templates, text) is [var one] ? one : null;

    /// <summary>The words of a name or a text: the runs of letters and digits, every other character between them.</summary>
    private static List<string> WordsOf(string text)
    {
        var words = new List<string>();
        var start = -1;
        for (var i = 0; i <= text.Length; i++)
        {
            var inWord = i < text.Length && char.IsLetterOrDigit(text[i]);
            if (inWord && start < 0)
            {
                start = i;
            }
            else if (!inWord && start >= 0)
            {
                words.Add(text[start..i]);
                start = -1;
            }
        }

        return words;
    }

    /// <summary>Whether every one of <paramref name="words"/> starts a word of <paramref name="nameWords"/>, case aside.</summary>
    private static bool StartsWords(List<string> nameWords, List<string> words) =>
        words.All(word => nameWords.Any(nameWord => nameWord.StartsWith(word, StringComparison.OrdinalIgnoreCase)));

    /// <summary>What the list's one line says when nothing matches, or when there is no template at all (TP-4.7).</summary>
    public static string Nothing(string typed, int templates) =>
        templates == 0 ? "No templates yet: Ctrl+B opens the browser, where one is made"
        : $"No template matches {typed.Trim()}";

    /// <summary>What is said when the selection reaches a template: its name and its place, "Introduction, 1 of 12" (TP-3.3).</summary>
    public static string Spoken(Template template, int index, int count) => $"{template.Title}, {index + 1} of {count}";

    /// <summary>The names used last with <paramref name="name"/> the newest, at most <paramref name="keep"/> of them.</summary>
    public static List<string> Used(IEnumerable<string> recent, string name, int keep = 20) =>
        [name, .. recent.Where(other => !string.Equals(other, name, StringComparison.OrdinalIgnoreCase)).Take(keep - 1)];

    /// <summary>Whether the text holds the already folded word, case and accents ignored.</summary>
    private static bool Holds(string text, string word) => TextMatch.Fold(text).Contains(word, StringComparison.Ordinal);
}
