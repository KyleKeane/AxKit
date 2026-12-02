using System.Text;
using System.Text.Json;
using AxJSON.Core;

namespace AxJSON.Tests;

/// <summary>
/// axJSON's moves against a model (docs/axJSON/SPEC.md AJ-6; the second look at c819ad0e, L5): generated JSON and JSONC
/// documents (nested objects and arrays on one line and on many, strings full of brackets and commas, comments beside
/// values and at colons, trailing commas, blank lines, both line endings, three indentations), every move and every
/// Alt+Shift move at every value, the caret on its key, at its line's start and at its line's end. Each move is either
/// refused cleanly (the edge, no characters, the caret where it was; a move the model can make is refused only for a
/// comment beside it) or gives a text that System.Text.Json reads as the model's tree, with every comment kept, a
/// strict document staying strict, the caret inside the moved value and the undo exact. Built with explicit line
/// breaks, so that nothing hangs on the file's own.
/// </summary>
public sealed class JsonMovePropertyTests
{
    private static readonly string[] Ops = ["up", "down", "first", "last", "into", "out"];

    [Fact]
    public void Every_move_of_every_value_of_generated_documents_is_the_model_s_or_a_clean_refusal()
    {
        var random = new Random(20261201);
        var failures = new List<string>();
        var moves = 0;
        for (var d = 0; d < 300 && failures.Count < 5; d++)
        {
            var text = new Generator(random).Document();
            var tree = JsonParser.Parse(text);
            Assert.True(tree.Problem is null && tree.Root is not null, "The generator wrote no JSON: " + Escape(text));
            var before = Model.Parse(text);
            var strict = Model.Strict(text);
            var comments = Model.Comments(text);
            foreach (var (caret, path) in Carets(text, tree.Root!))
            {
                foreach (var parent in new[] { false, true })
                {
                    var unitPath = parent ? path.Take(path.Count - 1).ToList() : path;
                    foreach (var op in Ops)
                    {
                        moves++;
                        var edit = Move(text, caret, op, parent);
                        var (expected, newPath) = unitPath.Count == 0 ? (null, null) : Model.Apply(before, unitPath, op);
                        var where = $"{op}{(parent ? "+shift" : string.Empty)} at {caret} in {Escape(text)}";
                        var why = Check(text, tree, caret, edit, expected, newPath, strict, comments);
                        if (why is not null)
                        {
                            failures.Add($"{why}: {where} :: {edit.Said}");
                        }
                    }
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        Assert.True(moves > 20000, $"Only {moves} moves were made");
    }

    /// <summary>
    /// The carets the test above leaves out (the second look at 3923521d, L7): on every line, its start, its middle and
    /// its end, so on the bracket lines, the blank lines, the comment lines and inside keys, strings and comments too.
    /// Wherever the unit is found there, each move is a clean refusal or the model's move of some value, with every
    /// comment kept, a strict document staying strict and the undo exact; and each jump goes to a value's start, after
    /// the caret going forward and before it going back, or nowhere.
    /// </summary>
    [Fact]
    public void Every_move_and_jump_from_any_place_of_a_line_is_some_values_move_or_a_clean_refusal()
    {
        var random = new Random(20261202);
        var failures = new List<string>();
        var moves = 0;
        for (var d = 0; d < 160 && failures.Count < 5; d++)
        {
            var text = new Generator(random).Document();
            var tree = JsonParser.Parse(text);
            Assert.True(tree.Problem is null && tree.Root is not null, "The generator wrote no JSON: " + Escape(text));
            var before = Model.Parse(text);
            var strict = Model.Strict(text);
            var comments = Model.Comments(text);
            var nodes = Nodes(tree.Root!, []).Where(pair => pair.Path.Count > 0).ToList();
            var starts = nodes.SelectMany(pair => new[] { pair.Node.KeyStart, pair.Node.Start }).ToHashSet();
            var possible = Ops.ToDictionary(op => op, op => nodes.Select(pair => Model.Apply(before, pair.Path, op).Result).OfType<Value>().Select(Canon).ToHashSet(StringComparer.Ordinal));
            foreach (var caret in LineCarets(text))
            {
                foreach (var parent in new[] { false, true })
                {
                    foreach (var op in Ops)
                    {
                        moves++;
                        var edit = Move(text, caret, op, parent);
                        var why = CheckAny(text, caret, edit, possible[op], strict, comments);
                        if (why is not null)
                        {
                            failures.Add($"{why}: {op}{(parent ? "+shift" : string.Empty)} at {caret} in {Escape(text)} :: {edit.Said}");
                        }
                    }
                }

                foreach (var (name, jump, forward) in Jumps)
                {
                    if (jump(text, caret) is { } element && (!starts.Contains(element.Start) || (forward is true && element.Start <= caret) || (forward is false && element.Start >= caret)))
                    {
                        failures.Add($"{name} went to {element.Start}, no value's start the right way: at {caret} in {Escape(text)}");
                    }
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        Assert.True(moves > 20000, $"Only {moves} moves were made");
    }

    /// <summary>The six jumps, each with whether it goes forward (true), back (false) or either way (null).</summary>
    private static readonly (string Name, Func<string, int, AxKit.Core.Element?> Jump, bool? Forward)[] Jumps =
    [
        ("Next sibling", JsonMove.NextSibling, true),
        ("Previous sibling", JsonMove.PreviousSibling, false),
        ("Next parent sibling", JsonMove.NextParentSibling, true),
        ("Previous parent sibling", JsonMove.PreviousParentSibling, false),
        ("First sibling", JsonMove.FirstSibling, null),
        ("Last sibling", JsonMove.LastSibling, null),
    ];

    /// <summary>Every line's start, middle and end (before its "\r").</summary>
    private static IEnumerable<int> LineCarets(string text)
    {
        var start = 0;
        while (start <= text.Length)
        {
            var feed = text.IndexOf('\n', start);
            var end = feed < 0 ? text.Length : feed;
            end = end > start && text[end - 1] == '\r' ? end - 1 : end;
            foreach (var caret in new[] { start, (start + end) / 2, end }.Distinct())
            {
                yield return caret;
            }

            if (feed < 0)
            {
                break;
            }

            start = feed + 1;
        }
    }

    /// <summary>What is wrong with a move from any caret, or null: a clean refusal, or one of the model's moves of that kind with the comments, the strictness and the undo kept.</summary>
    private static string? CheckAny(string text, int caret, JsonEdit edit, HashSet<string> possible, bool strict, List<string> comments)
    {
        if (edit.Length == 0 && edit.Text.Length == 0 && edit.Edge)
        {
            return edit.Caret == caret ? null : "a refusal moved the caret";
        }

        if (edit.Edge)
        {
            return "a move came with the edge";
        }

        var result = text[..edit.Start] + edit.Text + text[(edit.Start + edit.Length)..];
        try
        {
            if (!possible.Contains(Canon(Model.Parse(result))))
            {
                return "the result is no move of the model's";
            }
        }
        catch (JsonException)
        {
            return "the result is no JSON to System.Text.Json";
        }

        if (strict && !Model.Strict(result))
        {
            return "a strict document lost its strictness";
        }

        if (!comments.SequenceEqual(Model.Comments(result)))
        {
            return "a comment changed";
        }

        var undone = result[..edit.Start] + text.Substring(edit.Start, edit.Length) + result[(edit.Start + edit.Text.Length)..];
        return undone == text ? null : "the undo is not exact";
    }

    /// <summary>A value of the model written as one text, so that two trees are compared by their texts.</summary>
    private static string Canon(Value value) =>
        value.Kind == 's' ? $"{value.Raw.Length}#{value.Raw}"
            : value.Kind + "(" + string.Concat(value.Children.Select(child => $"{child.Key?.Length ?? -1}#{child.Key}{Canon(child.Value)}")) + ")";

    private static JsonEdit Move(string text, int caret, string op, bool parent) => op switch
    {
        "up" => JsonMove.Step(text, caret, -1, parent),
        "down" => JsonMove.Step(text, caret, 1, parent),
        "first" => JsonMove.ToEdge(text, caret, toEnd: false, parent),
        "last" => JsonMove.ToEdge(text, caret, toEnd: true, parent),
        "into" => JsonMove.Into(text, caret, parent),
        _ => JsonMove.Out(text, caret, parent),
    };

    /// <summary>What is wrong with one move, or null.</summary>
    private static string? Check(string text, JsonTree tree, int caret, JsonEdit edit, Value? expected, List<int>? newPath, bool strict, List<string> comments)
    {
        var nothing = edit.Length == 0 && edit.Text.Length == 0;
        if (nothing && edit.Edge)
        {
            if (edit.Caret != caret)
            {
                return "a refusal moved the caret";
            }

            return expected is not null && !edit.Said.Contains("comment", StringComparison.Ordinal) ? "a possible move was refused" : null;
        }

        if (expected is null)
        {
            return "an impossible move was made";
        }

        if (edit.Edge)
        {
            return "a move came with the edge";
        }

        var result = text[..edit.Start] + edit.Text + text[(edit.Start + edit.Length)..];
        var resultTree = JsonParser.Parse(result);
        if (resultTree.Problem is not null || resultTree.Root is null)
        {
            return "the result is no JSON to axJSON";
        }

        if (resultTree.Repairs.Count(repair => repair == RepairKind.MissingComma) > tree.Repairs.Count(repair => repair == RepairKind.MissingComma))
        {
            return "the result lacks a comma";
        }

        Value after;
        try
        {
            after = Model.Parse(result);
        }
        catch (JsonException)
        {
            return "the result is no JSON to System.Text.Json";
        }

        if (!Value.Same(expected, after))
        {
            return "the result is not the model's";
        }

        if (strict && !Model.Strict(result))
        {
            return "a strict document lost its strictness";
        }

        if (!comments.SequenceEqual(Model.Comments(result)))
        {
            return "a comment changed";
        }

        var moved = Node(resultTree.Root, newPath!);
        if (moved is null || edit.Caret < moved.KeyStart || edit.Caret > moved.End)
        {
            return "the caret is outside the moved value";
        }

        var undone = result[..edit.Start] + text.Substring(edit.Start, edit.Length) + result[(edit.Start + edit.Text.Length)..];
        return undone == text ? null : "the undo is not exact";
    }

    /// <summary>
    /// The carets of a document with the value each one names (its path of places from the document's value): every
    /// value's key; the start of a line where a value is the first thing; the end of a line where a value is the last
    /// thing but its comma (AJ-6: the unit is the value on the caret's line).
    /// </summary>
    private static IEnumerable<(int Caret, List<int> Path)> Carets(string text, JsonNode root)
    {
        foreach (var (node, path) in Nodes(root, []))
        {
            if (path.Count == 0)
            {
                continue;
            }

            yield return (node.KeyStart, path);
            var lineStart = node.KeyStart == 0 ? 0 : text.LastIndexOf('\n', node.KeyStart - 1) + 1;
            if (text[lineStart..node.KeyStart].Trim().Length == 0 && lineStart != node.KeyStart)
            {
                yield return (lineStart, path);
            }

            var lineEnd = text.IndexOf('\n', node.End);
            lineEnd = lineEnd < 0 ? text.Length : lineEnd;
            lineEnd = lineEnd > node.End && text[lineEnd - 1] == '\r' ? lineEnd - 1 : lineEnd;
            if (lineEnd > node.End && text[node.End..lineEnd].Trim() is "," or "")
            {
                yield return (lineEnd, path);
            }
        }
    }

    private static IEnumerable<(JsonNode Node, List<int> Path)> Nodes(JsonNode node, List<int> path)
    {
        yield return (node, path);
        for (var i = 0; i < node.Children.Count; i++)
        {
            foreach (var inner in Nodes(node.Children[i], [.. path, i]))
            {
                yield return inner;
            }
        }
    }

    private static JsonNode? Node(JsonNode root, List<int> path)
    {
        var node = root;
        foreach (var i in path)
        {
            if (!node.IsContainer || i >= node.Children.Count)
            {
                return null;
            }

            node = node.Children[i];
        }

        return node;
    }

    private static string Escape(string text) => text.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");

    /// <summary>A value of the model: 'o' an object, 'a' an array, 's' anything else by its raw text.</summary>
    private sealed class Value
    {
        public char Kind { get; init; }

        public string Raw { get; init; } = string.Empty;

        public List<(string? Key, Value Value)> Children { get; } = [];

        public Value Copy()
        {
            var copy = new Value { Kind = Kind, Raw = Raw };
            copy.Children.AddRange(Children.Select(child => (child.Key, child.Value.Copy())));
            return copy;
        }

        public static bool Same(Value a, Value b) =>
            a.Kind == b.Kind && a.Raw == b.Raw && a.Children.Count == b.Children.Count
            && a.Children.Zip(b.Children).All(pair => pair.First.Key == pair.Second.Key && Same(pair.First.Value, pair.Second.Value));
    }

    /// <summary>The model: the values' tree as System.Text.Json reads it, and each move made on it.</summary>
    private static class Model
    {
        public static Value Parse(string text)
        {
            using var document = JsonDocument.Parse(text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            return From(document.RootElement);
        }

        public static bool Strict(string text)
        {
            try
            {
                using var document = JsonDocument.Parse(text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        /// <summary>The document's comments without their spacing, in order of their text.</summary>
        public static List<string> Comments(string text)
        {
            var list = new List<string>();
            var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(text), new JsonReaderOptions { CommentHandling = JsonCommentHandling.Allow, AllowTrailingCommas = true });
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.Comment)
                {
                    list.Add(new string(reader.GetComment().Where(c => !char.IsWhiteSpace(c)).ToArray()));
                }
            }

            list.Sort(StringComparer.Ordinal);
            return list;
        }

        private static Value From(JsonElement element)
        {
            var value = new Value
            {
                Kind = element.ValueKind switch { JsonValueKind.Object => 'o', JsonValueKind.Array => 'a', _ => 's' },
                Raw = element.ValueKind is JsonValueKind.Object or JsonValueKind.Array ? string.Empty : element.GetRawText(),
            };
            if (element.ValueKind == JsonValueKind.Object)
            {
                value.Children.AddRange(element.EnumerateObject().Select(member => ((string?)member.Name, From(member.Value))));
            }
            else if (element.ValueKind == JsonValueKind.Array)
            {
                value.Children.AddRange(element.EnumerateArray().Select(item => ((string?)null, From(item))));
            }

            return value;
        }

        /// <summary>The move made on the model, with the moved value's new path; nulls where it cannot be made.</summary>
        public static (Value? Result, List<int>? Path) Apply(Value root, List<int> path, string op)
        {
            var result = root.Copy();
            var containerPath = path.Take(path.Count - 1).ToList();
            var container = At(result, containerPath);
            var i = path[^1];
            var count = container.Children.Count;
            var child = container.Children[i];
            switch (op)
            {
                case "up":
                case "down":
                {
                    var j = i + (op == "up" ? -1 : 1);
                    if (j < 0 || j >= count)
                    {
                        return (null, null);
                    }

                    (container.Children[i], container.Children[j]) = (container.Children[j], container.Children[i]);
                    return (result, [.. containerPath, j]);
                }

                case "first":
                case "last":
                {
                    var j = op == "first" ? 0 : count - 1;
                    if (j == i)
                    {
                        return (null, null);
                    }

                    container.Children.RemoveAt(i);
                    container.Children.Insert(j, child);
                    return (result, [.. containerPath, j]);
                }

                case "into":
                {
                    if (i == 0)
                    {
                        return (null, null);
                    }

                    var target = container.Children[i - 1].Value;
                    if (target.Kind != container.Kind || (child.Key is not null && target.Children.Any(other => other.Key == child.Key)))
                    {
                        return (null, null);
                    }

                    container.Children.RemoveAt(i);
                    target.Children.Add(child);
                    return (result, [.. containerPath, i - 1, target.Children.Count - 1]);
                }

                default:
                {
                    if (containerPath.Count == 0)
                    {
                        return (null, null);
                    }

                    var grandPath = containerPath.Take(containerPath.Count - 1).ToList();
                    var grand = At(result, grandPath);
                    if (grand.Kind != container.Kind || (child.Key is not null && grand.Children.Any(other => other.Key == child.Key)))
                    {
                        return (null, null);
                    }

                    container.Children.RemoveAt(i);
                    grand.Children.Insert(containerPath[^1] + 1, child);
                    return (result, [.. grandPath, containerPath[^1] + 1]);
                }
            }
        }

        private static Value At(Value root, List<int> path)
        {
            var value = root;
            foreach (var i in path)
            {
                value = value.Children[i].Value;
            }

            return value;
        }
    }

    /// <summary>The look's generator: random documents of up to five levels, written as people write them.</summary>
    private sealed class Generator(Random random)
    {
        private static readonly string[] Keys = ["a", "b", "c", "model", "x", "k[]{},:", "q\\\"]", "\\u0062", "é漢"];
        private static readonly string[] Strings = ["\"[\"", "\"{\\\"}\"", "\"a,b\"", "\"\\\\\\\"]\"", "\"é漢😀\"", "\"\\u005B\"", "\"\"", "\"} ] , :\"", "\"// not a comment\"", "\"/* nor */\""];
        private static readonly string[] Others = ["0", "42", "-1.5e3", "true", "false", "null", "3.25"];

        private bool _jsonc;
        private string _newline = "\n";
        private string _step = "  ";

        public string Document()
        {
            _jsonc = random.Next(2) == 0;
            _newline = random.Next(2) == 0 ? "\n" : "\r\n";
            _step = random.Next(3) switch { 0 => "  ", 1 => "    ", _ => "\t" };
            var root = Container(0, string.Empty, random.Next(4) == 0);
            var lead = _jsonc && random.Next(4) == 0 ? "// head" + _newline : string.Empty;
            return lead + root + (random.Next(2) == 0 ? _newline : string.Empty);
        }

        private string Value(int depth, string indent, bool oneLine) =>
            depth >= 4 || random.Next(10) < 4
                ? (random.Next(2) == 0 ? Strings[random.Next(Strings.Length)] : Others[random.Next(Others.Length)])
                : Container(depth, indent, oneLine || random.Next(3) == 0);

        private string BlockComment() => random.Next(2) == 0 ? "/* c */" : "/* [x], {y} */";

        private string Container(int depth, string indent, bool oneLine)
        {
            var isObject = random.Next(2) == 0;
            var (open, close) = isObject ? ("{", "}") : ("[", "]");
            var count = random.Next(6) == 0 ? 0 : random.Next(5);
            if (count == 0)
            {
                return random.Next(3) switch
                {
                    0 => open + close,
                    1 => open + " " + close,
                    _ => oneLine ? open + close : open + _newline + indent + close,
                };
            }

            var used = new HashSet<string>();
            var items = new List<string>();
            var inner = indent + _step;
            for (var i = 0; i < count; i++)
            {
                var value = Value(depth + 1, inner, oneLine);
                if (isObject)
                {
                    string key;
                    do
                    {
                        key = Keys[random.Next(Keys.Length)];
                    }
                    while (!used.Add(key == "\\u0062" ? "b" : key));

                    var colon = _jsonc && random.Next(12) == 0 ? ": " + BlockComment() + " " : ": ";
                    value = "\"" + key + "\"" + colon + value;
                }

                items.Add(value);
            }

            var trailing = _jsonc && random.Next(4) == 0;
            var built = new StringBuilder(open);
            if (oneLine)
            {
                built.Append(random.Next(4) == 0 ? " " : string.Empty);
                for (var i = 0; i < count; i++)
                {
                    if (_jsonc && random.Next(10) == 0)
                    {
                        built.Append(BlockComment()).Append(' ');
                    }

                    built.Append(items[i]);
                    if (i < count - 1 || trailing)
                    {
                        built.Append(',');
                    }

                    if (_jsonc && random.Next(10) == 0)
                    {
                        built.Append(' ').Append(BlockComment());
                    }

                    if (i < count - 1)
                    {
                        built.Append(' ');
                    }
                }

                return built.Append(close).ToString();
            }

            built.Append(_newline);
            for (var i = 0; i < count; i++)
            {
                if (_jsonc && random.Next(10) == 0)
                {
                    built.Append(inner).Append("// note [").Append(_newline);
                }

                built.Append(inner).Append(items[i]);
                if (i < count - 1 || trailing)
                {
                    built.Append(',');
                }

                if (_jsonc && random.Next(10) == 0)
                {
                    built.Append(random.Next(2) == 0 ? " // tail }" : " " + BlockComment());
                }

                built.Append(_newline);
                if (random.Next(15) == 0)
                {
                    built.Append(_newline);
                }
            }

            return built.Append(indent).Append(close).ToString();
        }
    }
}
