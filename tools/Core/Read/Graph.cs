using System.Text;

namespace Core.Read;

/// <summary>
/// One thing of the core. Its name is its kind and its id; <paramref name="Called"/> are the other ways a table names it.
/// <paramref name="Parts"/> are its words, member by member. One that is not <paramref name="Always"/> there is a node only
/// where something names it.
/// </summary>
public sealed record Node(
    string Kind, string Id, string File, bool Always, IReadOnlyList<string> Called, IReadOnlyDictionary<string, string> Parts, IReadOnlyDictionary<string, string> Facts,
    IReadOnlyList<Said> Says)
{
    public string Name => $"{Kind} {Id}";

    /// <summary>Whether each fact asked for is one of those; of a kind that has no such fact it is not asked.</summary>
    public bool Is(IReadOnlyDictionary<string, IReadOnlyList<string>> where) =>
        where.All(one => !Facts.TryGetValue(one.Key, out var fact) || one.Value.Contains(fact, StringComparer.Ordinal));
}

/// <summary>What a node says of another: the link of its kind, and the words that may name it, the whole first.</summary>
public sealed record Said(LinkRow Link, IReadOnlyList<string> Words);

/// <summary>One link that leads somewhere, labelled with the kind and the member that says it.</summary>
public sealed record Edge(int From, int To, string Label);

/// <summary>One link whose words name nothing.</summary>
public sealed record Broken(int From, string Label, Said Said);

/// <summary>The core as one graph, read from the files at each run and written nowhere.</summary>
public sealed class Graph
{
    public required IReadOnlyList<KindRow> Kinds { get; init; }
    public required IReadOnlyList<Node> Nodes { get; init; }
    public required IReadOnlyList<Edge> Edges { get; init; }
    public required IReadOnlyList<Broken> Broken { get; init; }

    /// <summary>The number of each node by its name.</summary>
    public required IReadOnlyDictionary<string, int> Numbers { get; init; }

    /// <summary>The name of everything that was read, what nothing names among it.</summary>
    public required IReadOnlySet<string> Known { get; init; }

    public int Count(string kind) => Nodes.Count(node => node.Kind == kind);

    public static Graph Of(Texts texts, IReadOnlyList<KindRow> kinds)
    {
        var found = kinds.SelectMany(kind => kind.Reader switch
        {
            "json" => JsonRows.Read(texts, kind),
            "contract" => ContractRows.Read(texts, kind),
            "headings" => Headings.Read(texts, kind),
            "tests" => TestClasses.Read(texts, kind),
            "projects" => Projects.Read(texts, kind),
            "files" => Files.Read(texts, kind),
            "tables" => ContractRows.Tables(texts, kind),
            "tree" => Tree.Read(texts, kind),
            "apps" => Apps.Read(texts, kind),
            "answers" => Apps.ReadAnswers(texts, kind),
            _ => throw new FormatException($"kinds.json gives {kind.Kind} the reader '{kind.Reader}', which is none"),
        }).ToList();

        // By kind and by each name a node has. A name several have (a class of two test projects) leads to all of them.
        var named = new Dictionary<(string, string), List<int>>();
        for (var number = 0; number < found.Count; number++)
        {
            foreach (var name in found[number].Called.Append(found[number].Id).Distinct(StringComparer.Ordinal))
            {
                if (!named.TryGetValue((found[number].Kind, name), out var list))
                {
                    named[(found[number].Kind, name)] = list = [];
                }

                list.Add(number);
            }
        }

        var edges = new HashSet<Edge>();
        var broken = new List<Broken>();
        var isNode = found.Select(node => node.Always).ToArray();
        var toRead = new Queue<int>(Enumerable.Range(0, found.Count).Where(number => isNode[number]));
        while (toRead.TryDequeue(out var from))
        {
            foreach (var said in found[from].Says)
            {
                var label = $"{found[from].Kind}.{said.Link.Member}";
                var to = said.Words.SelectMany(words => said.Link.To.Select(kind => named.GetValueOrDefault((kind, words)))).FirstOrDefault(list => list is not null);
                if (to is null)
                {
                    broken.Add(new Broken(from, label, said));
                    continue;
                }

                foreach (var one in to)
                {
                    edges.Add(new Edge(from, one, label));
                    if (!isNode[one])
                    {
                        isNode[one] = true;
                        toRead.Enqueue(one);
                    }
                }
            }
        }

        // What nothing names is left out, and the nodes are numbered again.
        var nodes = new List<Node>();
        var now = new int[found.Count];
        var numbers = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var number = 0; number < found.Count; number++)
        {
            now[number] = nodes.Count;
            if (!isNode[number])
            {
                continue;
            }

            if (!numbers.TryAdd(found[number].Name, nodes.Count))
            {
                throw new FormatException($"{found[number].Name} stands twice in {found[number].File}");
            }

            nodes.Add(found[number]);
        }

        return new Graph
        {
            Kinds = kinds,
            Nodes = nodes,
            Edges = [.. edges.Select(edge => edge with { From = now[edge.From], To = now[edge.To] })],
            Broken = [.. broken.Select(one => one with { From = now[one.From] })],
            Numbers = numbers,
            Known = found.Select(node => node.Name).ToHashSet(StringComparer.Ordinal),
        };
    }

    /// <summary>The words that say there is no link, in every table alike.</summary>
    public static bool SaysNone(string words) =>
        words.Length == 0 || words == "unbuilt" || words.StartsWith("none:", StringComparison.Ordinal) || words.StartsWith("unheld", StringComparison.Ordinal);

    /// <summary>The words of a link and, where the link has a cut, what stands before it.</summary>
    public static Said SaidOf(LinkRow link, string words)
    {
        var cut = link.Cut.Length == 0 ? -1 : words.IndexOf(link.Cut, StringComparison.Ordinal);
        return new Said(link, cut > 0 ? [words, words[..cut]] : [words]);
    }

    /// <summary>A link that its reader fills by itself ("in", "references"), where the kind has it.</summary>
    public static IEnumerable<Said> SaidBy(KindRow kind, string member, IEnumerable<string> words) =>
        kind.Links.Where(link => link.Member == member).SelectMany(link => words.Select(one => SaidOf(link, one)));

    /// <summary>The other names of a node: {path}, {rel} (from docs/axKit), {folder} (the folder of {rel}), {stem}, and what its reader gives.</summary>
    public static List<string> Called(KindRow kind, string path, Func<string, string> member)
    {
        var rel = path.StartsWith("docs/axKit/", StringComparison.Ordinal) ? path["docs/axKit/".Length..] : path;
        var slash = rel.LastIndexOf('/');
        return [.. kind.Called.Select(form => Fill(form, word => word switch
        {
            "path" => path,
            "rel" => rel,
            "folder" => slash < 0 ? "" : rel[..slash],
            "stem" => Path.GetFileNameWithoutExtension(path),
            _ => member(word),
        })).Where(name => name.Length > 0)];
    }

    /// <summary>A form with each {word} filled in.</summary>
    public static string Fill(string form, Func<string, string> member)
    {
        var filled = new StringBuilder();
        for (var at = 0; at < form.Length; at++)
        {
            var end = form[at] == '{' ? form.IndexOf('}', at) : -1;
            filled.Append(end < 0 ? form[at].ToString() : member(form[(at + 1)..end]));
            at = end < 0 ? at : end;
        }

        return filled.ToString();
    }
}
