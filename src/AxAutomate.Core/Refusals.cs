using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AxAutomate.Core;

/// <summary>One refusing line of a script: its line's number, its kind (<c>said</c>, <c>focus</c>, <c>state</c>, <c>list</c>, <c>text</c>, <c>commands</c>, <c>mcp</c>, <c>spoken</c>) and its text, the escapes filled in.</summary>
public sealed record Refused(int Line, string Verb, string Text);

/// <summary>
/// What became of one refusal: <see cref="Pieces"/> empty when the rule cannot judge it (no piece of words in it: a
/// number, a mark, one typed character, a JSON member's name alone), else the pieces no place holds in
/// <see cref="Missing"/>, none when every piece was found.
/// </summary>
public sealed record RefusalJudgement(Refused Refused, IReadOnlyList<string> Pieces, IReadOnlyList<string> Missing, IReadOnlyList<string> Whole, int Firm)
{
    /// <summary>Whether the rule could judge the refusal at all.</summary>
    public bool Judged => Pieces.Count > 0;

    /// <summary>Whether every piece of it is a text the program can produce.</summary>
    public bool Found => Judged && Missing.Count == 0;

    /// <summary>
    /// Whether it is found only through the holes of a string: a piece of it was matched across the holes of an
    /// interpolated string, and no text of two words or more was found whole in a place (<see cref="Firm"/>, a piece
    /// or the text in a hole; the template's own fixed part not counted). Such a text can still fit a live template
    /// after the program stopped saying it (<c>asks to use axKit</c> fits <c>{Who} asks to use {tool}</c> long after
    /// the pairing question went): judged weaker, and listed apart by the test.
    /// </summary>
    public bool Weak => Found && Pieces.Any(piece => !Whole.Contains(piece)) && Firm < 2;
}

/// <summary>
/// One string of the code: its text, and for a fixed part of an interpolated string whether a hole stands before it
/// and after it (both false for a whole string).
/// </summary>
public sealed record CodeString(string Text, bool HoleBefore, bool HoleAfter);

/// <summary>
/// The places of the program's words, read once for every script (<see cref="Refusals.ReadPlaces"/>): every text in
/// lower case, a line break between texts; and the fixed parts of the interpolated strings that stand beside a hole,
/// trimmed, in lower case, for a piece that runs across a hole.
/// </summary>
public sealed record ProgramPlaces(string Text, IReadOnlyList<CodeString> Parts);

/// <summary>
/// A refusal in a window script cannot pass by never matching (docs/axKit/automation.md, "A refused text the program
/// can say"): a <c>refuse</c> line passes when its text is not found, so a misspelt text, or a sentence the program no
/// longer says, would pass for ever and prove nothing. The rule, checked by reading and never by running: the refused
/// text (a <c>said</c> line's mark taken away, <see cref="Window.Wanted"/>) is cut into pieces at the joints where the
/// window puts its pieces together (". ", ", ", ": ", a number, a quote, a brace, a bracket, a bar, a backslash, a JSON
/// member's name; a sound's name at its spaces as well), and every piece with two letters or more must be found, case
/// ignored, in one of the places the words can come from: a string of the code under <c>src</c> or of the stand-ins of
/// <c>tools/AxAutomate</c> (each fixed part of an interpolated string on its own, a menu's <c>&amp;</c> taken away too,
/// and a piece may run across the holes of one, the text in each hole found by the same rule), a recording under
/// <c>tests/fixtures</c> (a streamed reply's pieces joined as well), or the script's own lines that are not comments
/// and not refusals (what it types, writes, starts and expects). A refusal with no such piece is not judged and is
/// listed apart (<c>RefusalsTests</c>).
/// </summary>
public static class Refusals
{
    /// <summary>The kinds of refusing line the engine knows (<see cref="ScriptLines.Known"/>, after "refuse ").</summary>
    public static readonly IReadOnlyList<string> Verbs = ["said", "focus", "state", "list", "text", "commands", "mcp", "spoken"];

    /// <summary>
    /// Every refusing line of a script, as the engine plays it: <c>iffound</c> taken away, the escapes filled in
    /// (<see cref="ScriptLines.Filled"/>) and <c>{temp}</c> made a joint, since the run's folder is no word of the
    /// program's; comments and blank lines passed over.
    /// </summary>
    public static IReadOnlyList<Refused> Of(IReadOnlyList<string> fileLines)
    {
        var found = new List<Refused>();
        for (var i = 0; i < fileLines.Count; i++)
        {
            if (Refusing(fileLines[i]) is { } refusal)
            {
                found.Add(refusal with { Line = i + 1 });
            }
        }

        return found;
    }

    /// <summary>
    /// The words a refusal is matched with: a <c>said</c> line's text without its mark (♪, !, →, ·), as
    /// <see cref="Window.Wanted"/> reads it; every other kind's text as it is.
    /// </summary>
    public static string Words(Refused refused) => refused.Verb == "said" ? Window.Wanted(refused.Text).Words : refused.Text;

    /// <summary>
    /// The pieces of a refused text that the rule looks for: the text cut at the joints (a JSON member's name with its
    /// colon, ". ", ", ", ": ", a number, a quote, a brace, a bracket, a bar, a backslash, a line break; with
    /// <paramref name="sound"/>, a sound's name, every space), each piece trimmed of spaces and of the stops at its
    /// ends, and only the pieces with two letters or more kept, each once.
    /// </summary>
    public static IReadOnlyList<string> Pieces(string text, bool sound = false)
    {
        var members = Regex.Replace(text, "\"[^\"\n]*\"\\s*:", "\n");
        var pieces = new List<string>();
        foreach (var part in Regex.Split(members, sound ? @"[0-9]+|[""{}\[\]|\\\n ]|\. |, |: " : @"[0-9]+|[""{}\[\]|\\\n]|\. |, |: "))
        {
            var piece = part.Trim().Trim('.', ',', ':', ';', ' ');
            if (Worded(piece) && !pieces.Contains(piece, StringComparer.OrdinalIgnoreCase))
            {
                pieces.Add(piece);
            }
        }

        return pieces;
    }

    /// <summary>
    /// A refusal judged against the places: <paramref name="program"/> is <see cref="ReadPlaces"/>'s, read once for
    /// every script, and <paramref name="script"/> is <see cref="ScriptPlace"/> of the refusal's own script, both in
    /// lower case, so that the case of a piece is ignored as the engine ignores it.
    /// </summary>
    public static RefusalJudgement Judge(Refused refused, ProgramPlaces program, string script)
    {
        var pieces = Pieces(Words(refused), sound: refused.Verb == "said" && refused.Text.StartsWith('♪'));
        var missing = pieces.Where(piece => !Found(piece.ToLowerInvariant(), program, script, depth: 0)).ToList();
        var whole = pieces.Where(piece => FoundWhole(piece.ToLowerInvariant(), program, script)).ToList();
        var firm = pieces.Count == 0 ? 0 : pieces.Max(piece => Firmness(piece.ToLowerInvariant(), program, script, depth: 0));
        return new RefusalJudgement(refused, pieces, missing, whole, firm);
    }

    /// <summary>
    /// The most words of a text found whole on the way a piece is found (<see cref="Found"/>'s way): the piece's own
    /// when it stands whole in a place, else the most of the texts in the holes of the best string it fits; -1 when it
    /// is not found, 0 for a text with fewer than two letters.
    /// </summary>
    private static int Firmness(string piece, ProgramPlaces program, string script, int depth)
    {
        if (!Worded(piece))
        {
            return 0;
        }

        if (FoundWhole(piece, program, script))
        {
            return WordCount(piece);
        }

        if (depth >= 2)
        {
            return -1;
        }

        var best = -1;
        foreach (var part in program.Parts)
        {
            for (var at = piece.IndexOf(part.Text, StringComparison.Ordinal); at >= 0; at = piece.IndexOf(part.Text, at + 1, StringComparison.Ordinal))
            {
                var end = at + part.Text.Length;
                if ((at > 0 && char.IsLetterOrDigit(piece[at - 1])) || (end < piece.Length && char.IsLetterOrDigit(piece[end])))
                {
                    continue;
                }

                var before = piece[..at].Trim();
                var after = piece[end..].Trim();
                var left = before.Length == 0 ? 0 : part.HoleBefore ? Firmness(before, program, script, depth + 1) : -1;
                var right = after.Length == 0 ? 0 : part.HoleAfter ? Firmness(after, program, script, depth + 1) : -1;
                if (left >= 0 && right >= 0)
                {
                    best = Math.Max(best, Math.Max(left, right));
                }
            }
        }

        return best;
    }

    /// <summary>The words of a text: its runs between spaces that hold a letter.</summary>
    public static int WordCount(string text) => text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Count(word => word.Any(char.IsLetter));

    /// <summary>Whether a piece, in lower case, stands whole in a place, never across the holes of a string.</summary>
    private static bool FoundWhole(string piece, ProgramPlaces program, string script) =>
        program.Text.Contains(piece, StringComparison.Ordinal) || script.Contains(piece, StringComparison.Ordinal);

    /// <summary>
    /// Whether a piece, in lower case, is found: whole in a place, or as the fixed part of an interpolated string
    /// that stands in it at the edges of words, with the text on each side of it found by the same rule and standing
    /// where that part has a hole (two holes deep at most). A text with fewer than two letters fills a hole by itself.
    /// </summary>
    private static bool Found(string piece, ProgramPlaces program, string script, int depth)
    {
        if (!Worded(piece) || program.Text.Contains(piece, StringComparison.Ordinal) || script.Contains(piece, StringComparison.Ordinal))
        {
            return true;
        }

        if (depth >= 2)
        {
            return false;
        }

        foreach (var part in program.Parts)
        {
            for (var at = piece.IndexOf(part.Text, StringComparison.Ordinal); at >= 0; at = piece.IndexOf(part.Text, at + 1, StringComparison.Ordinal))
            {
                var end = at + part.Text.Length;
                if ((at > 0 && char.IsLetterOrDigit(piece[at - 1])) || (end < piece.Length && char.IsLetterOrDigit(piece[end])))
                {
                    continue;
                }

                var before = piece[..at].Trim();
                var after = piece[end..].Trim();
                if ((before.Length == 0 || (part.HoleBefore && Found(before, program, script, depth + 1)))
                    && (after.Length == 0 || (part.HoleAfter && Found(after, program, script, depth + 1))))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// The script's own place: every line that is neither a comment nor a refusal (what it types, writes into files,
    /// starts, runs and expects: an expectation passes only when its text came, so a text it expects can be said),
    /// filled in as the engine fills it, in lower case, a line break between lines.
    /// </summary>
    public static string ScriptPlace(IReadOnlyList<string> fileLines)
    {
        var place = new StringBuilder();
        foreach (var line in fileLines)
        {
            var text = line.Trim();
            if (text.Length == 0 || text.StartsWith('#') || Refusing(text) is not null)
            {
                continue;
            }

            place.Append(ScriptLines.Filled(text, "\n").ToLowerInvariant()).Append('\n');
        }

        return place.ToString();
    }

    /// <summary>
    /// The program's places, read from the repository's root: the strings of every C# file under <c>src</c> and of the
    /// stand-ins of <c>tools/AxAutomate</c> (<see cref="CodeStrings"/>, bin and obj left out; a string with a menu's
    /// <c>&amp;</c> also without it, as the palette and the menus show it), and the text of every recording under
    /// <c>tests/fixtures</c>, with the <c>content</c> and <c>text</c> values of its JSON joined in their order, as a
    /// reply streamed in pieces is put together (a picture, a sound and a raw terminal recording left out: its screen's
    /// text is the <c>.expected.txt</c> and <c>.chunks.txt</c> beside it).
    /// </summary>
    public static ProgramPlaces ReadPlaces(string root)
    {
        var place = new StringBuilder();
        var parts = new List<CodeString>();
        foreach (var file in CodeFiles(root))
        {
            foreach (var literal in CodeStrings(File.ReadAllText(file)))
            {
                var text = literal.Text.ToLowerInvariant();
                place.Append(text).Append('\n');
                if (text.Contains('&'))
                {
                    place.Append(Unmarked(text)).Append('\n');
                }

                if ((literal.HoleBefore || literal.HoleAfter) && Worded(text.Trim()))
                {
                    parts.Add(literal with { Text = text.Trim() });
                }
            }
        }

        foreach (var file in Directory.GetFiles(Path.Combine(root, "tests", "fixtures"), "*", SearchOption.AllDirectories).OrderBy(file => file, StringComparer.Ordinal))
        {
            if (!Wordless.Contains(Path.GetExtension(file)))
            {
                var text = File.ReadAllText(file);
                place.Append(text.ToLowerInvariant()).Append('\n').Append(Streamed(text).ToLowerInvariant()).Append('\n');
            }
        }

        return new ProgramPlaces(place.ToString(), parts.DistinctBy(part => (part.Text, part.HoleBefore, part.HoleAfter)).ToList());
    }

    /// <summary>
    /// The C# files whose strings are the program's words, in ordinal order: every one under <c>src</c> and the
    /// stand-ins of <c>tools/AxAutomate</c>, bin and obj left out. <see cref="ReadPlaces"/> reads them, and
    /// <see cref="CutExpectations"/> too.
    /// </summary>
    public static IReadOnlyList<string> CodeFiles(string root) =>
        Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(root, "tools", "AxAutomate"), "*StandIn*.cs", SearchOption.TopDirectoryOnly))
            .Where(file => !Built(root, file))
            .OrderBy(file => file, StringComparer.Ordinal)
            .ToList();

    /// <summary>
    /// The <c>content</c> and <c>text</c> values of the JSON in a recording, joined in their order with nothing between:
    /// a reply streamed in pieces (" celestial", " objects") as the window puts it together.
    /// </summary>
    public static string Streamed(string recording)
    {
        var joined = new StringBuilder();
        foreach (Match match in Regex.Matches(recording, "\"(?:content|text)\"\\s*:\\s*(\"(?:[^\"\\\\\n]|\\\\.)*\")"))
        {
            try
            {
                joined.Append(JsonSerializer.Deserialize<string>(match.Groups[1].Value));
            }
            catch (JsonException)
            {
                // Not a JSON string after all: passed over.
            }
        }

        return joined.ToString();
    }

    /// <summary>The kinds of file under <c>tests/fixtures</c> read for no words: pictures, sounds and raw terminal recordings (root CLAUDE.md rule 6).</summary>
    private static readonly HashSet<string> Wordless = new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".bmp", ".gif", ".wav", ".mp3", ".ico", ".vt" };

    /// <summary>Whether a text holds two letters or more: a piece of words, and no number, mark or typed character.</summary>
    private static bool Worded(string text) => text.Count(char.IsLetter) >= 2;

    /// <summary>A menu's text as it is shown: a single <c>&amp;</c> taken away, a doubled one made single.</summary>
    internal static string Unmarked(string text) => text.Replace("&&", "\u0001", StringComparison.Ordinal).Replace("&", string.Empty, StringComparison.Ordinal).Replace('\u0001', '&');

    /// <summary>Whether a file lies under a bin or obj folder of the repository.</summary>
    private static bool Built(string root, string file)
    {
        var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
        return relative.Contains("/bin/", StringComparison.Ordinal) || relative.Contains("/obj/", StringComparison.Ordinal);
    }

    /// <summary>
    /// The string literals of a C# source, their escapes read: a plain, a verbatim and a raw string whole, and an
    /// interpolated one as its fixed parts, each on its own with the holes beside it (the strings inside its holes as
    /// well). Comments and characters are passed over.
    /// </summary>
    public static IReadOnlyList<CodeString> CodeStrings(string source)
    {
        var found = new List<CodeString>();
        var i = 0;
        while (i < source.Length)
        {
            i = Next(source, i, found);
        }

        return found;
    }

    /// <summary>The refusal a line holds, or null: the line trimmed, its <c>iffound</c> taken away, filled in as the engine fills it.</summary>
    private static Refused? Refusing(string line)
    {
        var text = line.Trim();
        while (text.StartsWith("iffound ", StringComparison.Ordinal))
        {
            text = text[8..].TrimStart();
        }

        if (!text.StartsWith("refuse ", StringComparison.Ordinal))
        {
            return null;
        }

        var rest = ScriptLines.Filled(text[7..], "\n");
        var space = rest.IndexOf(' ');
        return space < 0 ? null : new Refused(0, rest[..space], rest[(space + 1)..]);
    }

    /// <summary>
    /// One step of the reading from <paramref name="i"/>: a comment, a character or a string passed (a string's
    /// texts added to <paramref name="found"/>), else one character; the index after it.
    /// </summary>
    private static int Next(string s, int i, List<CodeString> found)
    {
        var c = s[i];
        if (c == '/' && i + 1 < s.Length && s[i + 1] == '/')
        {
            var end = s.IndexOf('\n', i);
            return end < 0 ? s.Length : end + 1;
        }

        if (c == '/' && i + 1 < s.Length && s[i + 1] == '*')
        {
            var end = s.IndexOf("*/", i + 2, StringComparison.Ordinal);
            return end < 0 ? s.Length : end + 2;
        }

        if (c == '\'')
        {
            // A character: past what it holds, then past its closing quote.
            var j = i + 1;
            j += j < s.Length && s[j] == '\\' ? 2 : 1;
            while (j < s.Length && s[j] != '\'' && s[j] != '\n')
            {
                j++;
            }

            return Math.Min(j + 1, s.Length);
        }

        if (c is '"' or '$' or '@')
        {
            var j = i;
            var dollars = 0;
            var verbatim = false;
            while (j < s.Length && (s[j] == '$' || s[j] == '@'))
            {
                dollars += s[j] == '$' ? 1 : 0;
                verbatim |= s[j] == '@';
                j++;
            }

            if (j < s.Length && s[j] == '"')
            {
                return Quoted(s, j, dollars, verbatim, found);
            }

            return j == i ? i + 1 : j;
        }

        return i + 1;
    }

    /// <summary>A string whose opening quote is at <paramref name="q"/>, read into <paramref name="found"/>; the index after its closing quote.</summary>
    private static int Quoted(string s, int q, int dollars, bool verbatim, List<CodeString> found)
    {
        var quotes = 0;
        while (q + quotes < s.Length && s[q + quotes] == '"')
        {
            quotes++;
        }

        if (quotes >= 3 && !verbatim)
        {
            return Raw(s, q + quotes, quotes, dollars, found);
        }

        if (quotes == 2)
        {
            // The empty string.
            return q + 2;
        }

        var part = new StringBuilder();
        var holeBefore = false;
        var i = q + 1;
        while (i < s.Length)
        {
            var c = s[i];
            if (verbatim && c == '"' && i + 1 < s.Length && s[i + 1] == '"')
            {
                part.Append('"');
                i += 2;
                continue;
            }

            if (c == '"' || (!verbatim && c == '\n'))
            {
                i++;
                break;
            }

            if (!verbatim && c == '\\' && i + 1 < s.Length)
            {
                i = Escape(s, i, part);
                continue;
            }

            if (dollars > 0 && c == '{')
            {
                if (i + 1 < s.Length && s[i + 1] == '{')
                {
                    part.Append('{');
                    i += 2;
                    continue;
                }

                Add(found, part, holeBefore, holeAfter: true);
                holeBefore = true;
                i = Hole(s, i + 1, 1, found);
                continue;
            }

            if (dollars > 0 && c == '}' && i + 1 < s.Length && s[i + 1] == '}')
            {
                part.Append('}');
                i += 2;
                continue;
            }

            part.Append(c);
            i++;
        }

        Add(found, part, holeBefore, holeAfter: false);
        return i;
    }

    /// <summary>A raw string from its first character after the <paramref name="quotes"/> opening quotes; the index after its closing quotes.</summary>
    private static int Raw(string s, int i, int quotes, int dollars, List<CodeString> found)
    {
        var closing = new string('"', quotes);
        var part = new StringBuilder();
        var holeBefore = false;
        while (i < s.Length)
        {
            if (string.CompareOrdinal(s, i, closing, 0, quotes) == 0)
            {
                Add(found, part, holeBefore, holeAfter: false);
                return i + quotes;
            }

            if (dollars > 0 && s[i] == '{')
            {
                var run = 0;
                while (i + run < s.Length && s[i + run] == '{')
                {
                    run++;
                }

                if (run >= dollars)
                {
                    part.Append('{', run - dollars);
                    Add(found, part, holeBefore, holeAfter: true);
                    holeBefore = true;
                    i = Hole(s, i + run, dollars, found);
                    continue;
                }

                part.Append('{', run);
                i += run;
                continue;
            }

            part.Append(s[i]);
            i++;
        }

        Add(found, part, holeBefore, holeAfter: false);
        return i;
    }

    /// <summary>
    /// A hole of an interpolated string from its first character: its expression read for the strings it holds, its
    /// format passed over, to the <paramref name="braces"/> closing braces at its own depth; the index after them.
    /// </summary>
    private static int Hole(string s, int i, int braces, List<CodeString> found)
    {
        var depth = 0;
        var format = false;
        while (i < s.Length)
        {
            var c = s[i];
            if (c == '}' && depth == 0)
            {
                var run = 0;
                while (run < braces && i + run < s.Length && s[i + run] == '}')
                {
                    run++;
                }

                return i + run;
            }

            if (format)
            {
                i++;
                continue;
            }

            switch (c)
            {
                case '(' or '[' or '{':
                    depth++;
                    i++;
                    continue;
                case ')' or ']' or '}':
                    depth--;
                    i++;
                    continue;
                case ':' when depth == 0 && !(i + 1 < s.Length && s[i + 1] == ':') && !(i > 0 && s[i - 1] == ':'):
                    format = true;
                    i++;
                    continue;
                default:
                    i = Next(s, i, found);
                    continue;
            }
        }

        return i;
    }

    /// <summary>A backslash escape of a plain string at <paramref name="i"/> read into <paramref name="part"/>; the index after it.</summary>
    private static int Escape(string s, int i, StringBuilder part)
    {
        var e = s[i + 1];
        switch (e)
        {
            case 'n':
                part.Append('\n');
                return i + 2;
            case 'r':
                part.Append('\r');
                return i + 2;
            case 't':
                part.Append('\t');
                return i + 2;
            case '0':
                return i + 2;
            case 'u' when i + 5 < s.Length && int.TryParse(s.AsSpan(i + 2, 4), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out var code):
                part.Append((char)code);
                return i + 6;
            case 'x':
                var j = i + 2;
                while (j < s.Length && j < i + 6 && Uri.IsHexDigit(s[j]))
                {
                    j++;
                }

                if (j > i + 2)
                {
                    part.Append((char)Convert.ToInt32(s[(i + 2)..j], 16));
                }

                return j;
            default:
                part.Append(e);
                return i + 2;
        }
    }

    /// <summary>A part read, added with the holes beside it when it holds anything, and emptied.</summary>
    private static void Add(List<CodeString> found, StringBuilder part, bool holeBefore, bool holeAfter)
    {
        if (part.Length > 0)
        {
            found.Add(new CodeString(part.ToString(), holeBefore, holeAfter));
        }

        part.Clear();
    }
}
