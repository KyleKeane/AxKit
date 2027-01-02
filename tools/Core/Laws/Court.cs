using Core.Read;

namespace Core.Laws;

/// <summary>One thing that does not hold: the law, the thing by its name, and why. A waiting one stands in waiting.json.</summary>
public sealed record Fault(string Law, string Id, string Why, bool Waits);

/// <summary>
/// One judgement of the whole core: the graph as it is, the graph of the trusted commit, and the laws. A method says what
/// does not hold; here it is held against what waits by name.
/// </summary>
public sealed class Court
{
    private readonly Tables _tables;
    private readonly List<Fault> _faults = [];
    private readonly Dictionary<string, int> _looked = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _hangs = new(StringComparer.Ordinal);
    private readonly HashSet<(string, string)> _needed = [];

    private Court(Graph now, Graph? was, Tables tables)
    {
        Now = now;
        Was = was ?? now;
        Compares = was is not null;
        _tables = tables;
    }

    public Graph Now { get; }

    public Graph Was { get; }

    /// <summary>Whether there is a trusted commit to compare with. Without one the laws between two commits are not judged.</summary>
    public bool Compares { get; }

    public IReadOnlyList<Fault> Faults => _faults;

    /// <summary>How many nodes each law looked at; a law that could not be judged here is not in it.</summary>
    public IReadOnlyDictionary<string, int> Looked => _looked;

    /// <summary>What falls with each check that holds something alone.</summary>
    public IReadOnlyDictionary<string, List<string>> Falls => _hangs;

    /// <summary>What comes to no check at all, of the kinds the method one-check looks at.</summary>
    public List<string> Unchecked { get; } = [];

    /// <summary>The evidence the second checker was given, all of it right.</summary>
    public int Proofs { get; private set; }

    /// <summary>The waiting lines of a law between two commits that nothing needs any more: they may go.</summary>
    public IReadOnlyList<(string Law, string Id)> Idle { get; private set; } = [];

    /// <summary>The waiting lines that name what holds: waiting.json is not true while they stand.</summary>
    public IReadOnlyList<(string Law, string Id)> Stale { get; private set; } = [];

    /// <summary>Whether a law holds the core of now against the trusted commit, and has nothing to say without one.</summary>
    public static bool IsBetween(LawRow law) => law.Method is "accounted" or "same" && law.Form is not ("fewest" or "waiting");

    /// <summary>
    /// The laws of the tables held over the graph. An earlier judge (<paramref name="isEarlier"/>) does not know the laws that
    /// came after it, so a waiting line that none of its own laws needs says nothing to it.
    /// </summary>
    public static Court Hold(Graph now, Graph? was, Tables tables, bool isEarlier = false)
    {
        var court = new Court(now, was, tables);
        foreach (var law in tables.Laws)
        {
            if ((IsBetween(law) && !court.Compares)
                || (law.Of.Count > 0 && law.Of.All(kind => now.Kinds.Any(row => row.Kind == kind && row.IsOutside) && now.Count(kind) == 0)))
            {
                continue;
            }

            court.Look(law, 0);
            switch (law.Method)
            {
                case "link": Link.Judge(court, law); break;
                case "reach": Reach.Judge(court, law); break;
                case "circle": Circle.Judge(court, law); break;
                case "alone": Alone.Judge(court, law); break;
                case "one-check": OneCheck.Judge(court, law); break;
                case "accounted": Accounted.Judge(court, law); break;
                case "same": Same.Judge(court, law); break;
                default: throw new FormatException($"laws.json gives {law.Id} the method '{law.Method}', which is none");
            }
        }

        var unneeded = tables.Waiting.Keys.Where(line => !court._needed.Contains(line)).ToList();
        bool Between((string Law, string Id) line) => tables.Laws.Any(law => law.Id == line.Law && IsBetween(law));
        court.Idle = court.Compares ? [.. unneeded.Where(Between)] : [];
        court.Stale = isEarlier ? [] : [.. unneeded.Where(line => !Between(line))];
        foreach (var law in tables.Laws.Where(law => law.Form == "waiting"))
        {
            foreach (var (of, id) in court.Stale)
            {
                court.Refuse(law, $"waiting-line {of}: {id}", "waits, and it holds now: take the line out (check --mend does)");
            }
        }

        return court;
    }

    /// <summary>The nodes a law looks at, counted.</summary>
    public List<int> LookedAt(LawRow law)
    {
        var all = Enumerable.Range(0, Now.Nodes.Count).Where(number => law.Of.Contains(Now.Nodes[number].Kind) && Now.Nodes[number].Is(law.Where)).ToList();
        Look(law, all.Count);
        return all;
    }

    public void Look(LawRow law, int count) => _looked[law.Id] = count;

    /// <summary>The bare graph of the links a law names: "rule.decisions" forward, "&lt;rule.decisions" backward.</summary>
    public Web WebOf(IReadOnlyList<string> via)
    {
        var from = new List<int>();
        var to = new List<int>();
        foreach (var edge in Now.Edges)
        {
            if (via.Contains(edge.Label))
            {
                from.Add(edge.From);
                to.Add(edge.To);
            }

            if (via.Contains("<" + edge.Label))
            {
                from.Add(edge.To);
                to.Add(edge.From);
            }
        }

        return new Web(Now.Nodes.Count, [.. from], [.. to]);
    }

    public void Refuse(LawRow law, string id, string why)
    {
        // Between two commits a waiting line excuses one change: the one it was written with.
        var waits = law.MayWait && _tables.Waiting.ContainsKey((law.Id, id)) && (!IsBetween(law) || IsFresh($"waiting-line {law.Id}: {id}"));
        if (waits)
        {
            _needed.Add((law.Id, id));
        }

        _faults.Add(new Fault(law.Id, id, why, waits));
    }

    /// <summary>Whether a waiting line is new since the trusted commit, or has another reason than it had there.</summary>
    public bool IsFresh(string line) => !Was.Numbers.TryGetValue(line, out var was)
        || (Now.Numbers.TryGetValue(line, out var now) && Was.Nodes[was].Parts["reason"] != Now.Nodes[now].Parts["reason"]);

    public void Hangs(string check, string what)
    {
        if (!_hangs.TryGetValue(check, out var list))
        {
            _hangs[check] = list = [];
        }

        list.Add(what);
    }

    /// <summary>The second checker's word on one piece of evidence. Where it says no the tool itself is wrong, and no answer of it counts.</summary>
    public void Prove(LawRow law, bool proven)
    {
        if (!proven)
        {
            throw new InvalidOperationException($"the second checker does not find the evidence of {law.Id} right: the tool is wrong, and nothing it says counts");
        }

        Proofs++;
    }

    public string Names(int[] numbers) => string.Join(", ", numbers.Take(6).Select(number => Now.Nodes[number].Name)) + (numbers.Length > 6 ? $" and {numbers.Length - 6} more" : "");
}
