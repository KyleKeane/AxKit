namespace AxWorkflow.Core;

/// <summary>
/// One expectation of speech that the reference reads as cut short (<see cref="Reference.IsWhole"/> false): its
/// line's number, its kind (<c>said</c> for <c>expect said</c> and <c>try said</c>, <c>spoken</c> for
/// <c>expect spoken</c>) and its text as the script writes it, the mark kept.
/// </summary>
public sealed record CutExpectation(int Line, string Verb, string Text);

/// <summary>
/// What became of one cut expectation (<see cref="CutExpectations.Judge"/>): <c>EndsAtValue</c> when a string of the
/// code it matches has no fixed words after it (a hole of an interpolation, a value joined to it or the string's end
/// comes next), <c>RunFolder</c> when it names the run's folder or a path in it, <c>Continues</c> when every string it matches goes on
/// with fixed words (they are in <see cref="CutJudgement.Continuations"/>), and <c>Unmatched</c> when no string of the
/// code matches it at all.
/// </summary>
public enum CutVerdict
{
    EndsAtValue,
    RunFolder,
    Continues,
    Unmatched,
}

/// <summary>A cut expectation judged: its verdict and, for <see cref="CutVerdict.Continues"/>, the fixed words that follow it in each string it matched.</summary>
public sealed record CutJudgement(CutExpectation Expectation, CutVerdict Verdict, IReadOnlyList<string> Continuations);

/// <summary>
/// An expectation cut short must end at a part that changes (docs/axKit/plan.md, phase 2, lock 2; docs/axKit/user-workflows.md
/// WF-7.4; docs/axKit/automation.md, "An expectation cut short ends where the words change"): an expectation of speech
/// that holds only the start of an announcement is written whole, unless what follows changes with the computer, the
/// day or the run (a path, a date, a count). Checked by reading, never by running, over the strings
/// <see cref="Refusals"/> reads (<see cref="Refusals.CodeFiles"/>, <see cref="Refusals.CodeStrings"/>: an interpolated
/// string by its fixed parts, each ending where a hole begins). The words of the expectation (a <c>said</c> line's
/// mark taken away, as <see cref="Window.Wanted"/> reads it; spaces trimmed; case ignored) are looked for first whole
/// in a string where a sentence of it starts (its start, a line break, after ". ", "? " or "! "); where no string
/// holds them so, the longest end of them that starts at the edge of a word and with which a string begins (a value, a
/// hole or another string came before it: "Calculator, 1 of" ends with the " of " of "{name}, {n} of {count}", though a
/// help text quotes "Calculator, 1 of 2"); and only where neither is found, whole anywhere in a string from the edge of
/// a word. What follows them in that string, to its end or its first line break, is the continuation: with no letter
/// and no digit in it the expectation ends at a part that changes; with one, at fixed words the script should hold.
/// One string with no continuation is enough; an expectation that names the run's folder (<c>{temp}</c>) or a path in
/// it (a backslash first, as WF-7.4 reads it) passes; one no string matches is listed apart (<c>CutExpectationsTests</c>).
/// </summary>
public static class CutExpectations
{
    /// <summary>
    /// The expectations of speech of a script that the reference reads as cut short, as the engine's reader reads them
    /// (<see cref="ScriptReader.Parse"/>, a <c>try</c>'s steps included): <c>expect said</c> but a sound's, and
    /// <c>expect spoken</c>, whose text is not whole by <see cref="Reference.IsWhole"/> and leaves words
    /// (<see cref="Reference.Heard"/>).
    /// </summary>
    public static IReadOnlyList<CutExpectation> Of(IReadOnlyList<string> lines, string path)
    {
        var found = new List<CutExpectation>();
        Collect(ScriptReader.Parse(lines, string.Empty, path).Steps, found);
        return found;
    }

    /// <summary>
    /// The strings of the code, in lower case, each once: every string <see cref="Refusals.CodeStrings"/> reads in
    /// <see cref="Refusals.CodeFiles"/>, a whole one and each fixed part of an interpolated one, a menu's text also
    /// without its <c>&amp;</c>. The contract tables are left out: they are the specification, and no window says a sentence of
    /// theirs before its own code does.
    /// </summary>
    public static IReadOnlyList<string> Strings(string root)
    {
        var strings = new HashSet<string>(StringComparer.Ordinal);
        var tables = Path.Combine("AxKit.Core", "Contracts") + Path.DirectorySeparatorChar;
        foreach (var file in Refusals.CodeFiles(root).Where(file => !file.Contains(tables, StringComparison.Ordinal)))
        {
            foreach (var literal in Refusals.CodeStrings(File.ReadAllText(file)))
            {
                var text = literal.Text.ToLowerInvariant();
                strings.Add(text);
                if (text.Contains('&'))
                {
                    strings.Add(Refusals.Unmarked(text));
                }
            }
        }

        return [.. strings.Order(StringComparer.Ordinal)];
    }

    /// <summary>
    /// A cut expectation judged against <paramref name="strings"/>, <see cref="Strings"/>' (in lower case): see the
    /// class's summary for the rule.
    /// </summary>
    public static CutJudgement Judge(CutExpectation expectation, IReadOnlyList<string> strings)
    {
        // The escapes filled in as the engine fills them, the run's folder kept by its name.
        var words = ScriptLines.Filled(Words(expectation), "{temp}").Trim();
        if (words.Contains("{temp}", StringComparison.Ordinal) || words.StartsWith('\\'))
        {
            return new CutJudgement(expectation, CutVerdict.RunFolder, []);
        }

        var wanted = words.ToLowerInvariant();
        if (wanted.Length == 0)
        {
            return new CutJudgement(expectation, CutVerdict.Unmatched, []);
        }

        // Whole in a string, from the edge of a word: where a sentence starts (the string's start, a line break, or
        // after ". ", "? ", "! "), else anywhere, which counts only when no string begins with an end of the words.
        var opening = new List<string>();
        var inside = new List<string>();
        foreach (var text in strings)
        {
            for (var at = text.IndexOf(wanted, StringComparison.Ordinal); at >= 0; at = text.IndexOf(wanted, at + 1, StringComparison.Ordinal))
            {
                if (at == 0 || !char.IsLetterOrDigit(text[at - 1]) || !char.IsLetterOrDigit(wanted[0]))
                {
                    (Opens(text, at) ? opening : inside).Add(Rest(text, at + wanted.Length));
                }
            }
        }

        var rests = opening;

        // Else its longest end with which a string begins, the end starting at the edge of a word of the expectation.
        for (var length = wanted.Length - 1; rests.Count == 0 && length > 0; length--)
        {
            var end = wanted[^length..];
            if (end.Trim().Length == 0 || (char.IsLetterOrDigit(end[0]) && char.IsLetterOrDigit(wanted[^(length + 1)])))
            {
                continue;
            }

            rests.AddRange(strings.Where(text => text.StartsWith(end, StringComparison.Ordinal)).Select(text => Rest(text, end.Length)));
        }

        if (rests.Count == 0)
        {
            rests = inside;
        }

        if (rests.Count == 0)
        {
            return new CutJudgement(expectation, CutVerdict.Unmatched, []);
        }

        return rests.Any(rest => !rest.Any(char.IsLetterOrDigit))
            ? new CutJudgement(expectation, CutVerdict.EndsAtValue, [])
            : new CutJudgement(expectation, CutVerdict.Continues, [.. rests.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)]);
    }

    /// <summary>The words an expectation is matched with: a <c>said</c> line's text without its mark (<see cref="Window.Wanted"/>), a <c>spoken</c> line's as it is.</summary>
    public static string Words(CutExpectation expectation) => expectation.Verb == "said" ? Window.Wanted(expectation.Text).Words : expectation.Text;

    /// <summary>Whether a sentence starts at <paramref name="at"/> in a string: at its start, after a line break, or after ". ", "? " or "! ".</summary>
    private static bool Opens(string text, int at) =>
        at == 0 || text[at - 1] == '\n' || (at >= 2 && text[at - 1] == ' ' && text[at - 2] is '.' or '?' or '!');

    /// <summary>What follows in a string from <paramref name="from"/>, to its end or its first line break.</summary>
    private static string Rest(string text, int from)
    {
        var rest = text[from..];
        var line = rest.IndexOf('\n');
        return line < 0 ? rest : rest[..line];
    }

    /// <summary>The cut expectations of speech among <paramref name="steps"/> and the steps under each, notes passed over.</summary>
    private static void Collect(IReadOnlyList<WorkflowStep> steps, List<CutExpectation> found)
    {
        foreach (var step in steps.Where(step => !step.IsNote))
        {
            // The escapes filled in as the engine fills them, the run's folder kept by its name.
            var text = step.Value("text");
            var filled = ScriptLines.Filled(text, "{temp}");
            var verb = step.Do switch
            {
                "expect said" when !filled.StartsWith('♪') => "said",
                "expect spoken" => "spoken",
                _ => null,
            };
            if (verb is not null && !Reference.IsWhole(filled) && Reference.Heard(filled).Length > 0)
            {
                found.Add(new CutExpectation(step.Line, verb, text));
            }

            Collect(step.Then, found);
            Collect(step.Otherwise, found);
        }
    }
}
