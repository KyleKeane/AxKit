using System.Globalization;
using System.Text.RegularExpressions;

namespace Core.Read;

/// <summary>
/// The rows of the contract tables in C#, read as text: a row begins on its own line with new( and ends at the bracket that
/// closes it. Its id is its first argument without a name. Its notes are left out, and rows of one id are one node. A text
/// in a row that has the form of a place or of a decision is a link. The tables themselves are nodes too ("tables"), each
/// with its rows counted twice: as they are read, and as plain lines; the law read-whole refuses a difference and a table
/// without a row.
/// </summary>
public static partial class ContractRows
{
    public static IEnumerable<Node> Read(Texts texts, KindRow kind)
    {
        foreach (var path in texts.Of(kind))
        {
            var rows = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (name, words) in Rows(texts.Of(path)))
            {
                var id = $"{Path.GetFileNameWithoutExtension(path)}:{name}";
                rows[id] = rows.TryGetValue(id, out var before) ? $"{before}; {words}" : words;
            }

            foreach (var (id, words) in rows)
            {
                var quoted = Quoted().Matches(words).Select(found => found.Groups[1].Value).ToList();
                yield return new Node(
                    kind.Kind, id, path, !kind.WhenNamed, Graph.Called(kind, path, _ => ""), new Dictionary<string, string> { ["row"] = words }, new Dictionary<string, string>(),
                    [
                        .. Graph.SaidBy(kind, "in", [path]),
                        // That an app has no row somewhere is an answer and holds nothing: its decision is its reason alone.
                        .. Graph.SaidBy(kind, path == Apps.AnswerTable ? "reason" : "decision", quoted.Where(one => Decision().IsMatch(one))),
                        .. Graph.SaidBy(kind, "place", quoted.Where(one => Place().IsMatch(one))),
                    ]);
            }
        }
    }

    /// <summary>The files of the tables: one named so, or one that has rows, is always there; another only where it is named.</summary>
    public static IEnumerable<Node> Tables(Texts texts, KindRow kind)
    {
        foreach (var path in texts.Of(kind))
        {
            var (read, plain) = (Rows(texts.Of(path)).Count, Plain(texts.Of(path)));
            yield return new Node(
                kind.Kind, path, path, read + plain > 0 || path.EndsWith("Table.cs", StringComparison.Ordinal), Graph.Called(kind, path, _ => ""), new Dictionary<string, string>(),
                new Dictionary<string, string> { ["rows"] = read.ToString(CultureInfo.InvariantCulture), ["lines"] = plain.ToString(CultureInfo.InvariantCulture) }, []);
        }
    }

    /// <summary>Each row with its id and its words, in order.</summary>
    public static List<(string Id, string Words)> Rows(string text)
    {
        var bare = Note().Replace(text, "");
        var rows = new List<(string, string)>();
        var after = 0;
        foreach (Match begin in Begin().Matches(bare))
        {
            var open = begin.Index + begin.Length - 1;
            if (open < after)
            {
                continue;
            }

            var (end, arguments) = Arguments(bare, open);
            after = end;
            var id = arguments.Where(one => !Named().IsMatch(one)).Select(one => Id().Match(one)).FirstOrDefault();
            if (id is { Success: true })
            {
                rows.Add((id.Groups[1].Value, Spaces().Replace(bare[(open - 3)..end], " ")));
            }
        }

        return rows;
    }

    /// <summary>The second count: the lines that begin with new( at the smallest indent there is, whatever the row says.</summary>
    private static int Plain(string text)
    {
        var indents = text.Split('\n').Where(line => line.TrimStart(' ', '[').StartsWith("new(", StringComparison.Ordinal)).Select(line => line.Length - line.TrimStart().Length).ToList();
        return indents.Count(indent => indent == indents.Min());
    }

    /// <summary>From an open bracket to behind the one that closes it, and the arguments between; a bracket in a text is none.</summary>
    private static (int End, List<string> Arguments) Arguments(string text, int open)
    {
        var arguments = new List<string>();
        var (depth, from) = (0, open + 1);
        for (var at = open; at < text.Length; at++)
        {
            if (text[at] is '"' or '\'')
            {
                var mark = text[at];
                for (at++; at < text.Length && text[at] != mark; at++)
                {
                    at += text[at] == '\\' ? 1 : 0;
                }
            }
            else if (text[at] is '(' or '[' or '{')
            {
                depth++;
            }
            else if (text[at] is ')' or ']' or '}' && --depth == 0)
            {
                arguments.Add(text[from..at].Trim());
                return (at + 1, arguments);
            }
            else if (text[at] == ',' && depth == 1)
            {
                arguments.Add(text[from..at].Trim());
                from = at + 1;
            }
        }

        return (text.Length, []);
    }

    [GeneratedRegex(@"^[ \t]+\[?new\(", RegexOptions.Multiline)]
    private static partial Regex Begin();

    [GeneratedRegex(@"^\w+:(?!:)")]
    private static partial Regex Named();

    [GeneratedRegex(@"^(?:\w+\.)?(\w+)$")]
    private static partial Regex Id();

    [GeneratedRegex(@"^\s*//.*$", RegexOptions.Multiline)]
    private static partial Regex Note();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex("\"([^\"]+)\"")]
    private static partial Regex Quoted();

    [GeneratedRegex(@"^D-\d+$")]
    private static partial Regex Decision();

    [GeneratedRegex(@"^(?:[A-Z][A-Za-z]+:[A-Za-z]\w*|[A-Za-z0-9/-]+\.md#\S.*|[A-Za-z0-9/-]+\.json:\S.*)$")]
    private static partial Regex Place();
}
