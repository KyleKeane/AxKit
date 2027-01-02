using Core.Read;

namespace Core.Laws;

/// <summary>
/// The method "same": what stands at the trusted commit says the same now. "words": the words of a row do not change at all.
/// "decision": they change only where an approved decision that is new since then is linked with the row. "not-higher": a
/// number does not rise. "stays": what was approved is approved or replaced. "not-lighter": a weight does not fall.
/// "waiting": a new waiting line stands under a reason that was written with it.
/// </summary>
public static class Same
{
    private static readonly string[] Weights = ["low", "normal", "high"];

    public static void Judge(Court court, LawRow law)
    {
        if (law.Form == "waiting")
        {
            Waiting(court, law);
            return;
        }

        var before = court.Was.Nodes.Where(node => law.Of.Contains(node.Kind) && node.Is(law.Where) && court.Now.Numbers.ContainsKey(node.Name)).ToList();
        court.Look(law, before.Count);
        var decided = NewDecisions(court).Select(decision => court.Now.Numbers[decision.Name]).ToHashSet();
        foreach (var was in before)
        {
            var number = court.Now.Numbers[was.Name];
            var now = court.Now.Nodes[number];
            if (law.Form == "stays")
            {
                if (now.Facts["state"] is not ("approved" or "replaced"))
                {
                    court.Refuse(law, was.Name, $"was approved at the trusted commit, and is '{now.Facts["state"]}' now: an approved decision stays or is replaced");
                }

                continue;
            }

            if (law.Form == "not-lighter")
            {
                if (Array.IndexOf(Weights, now.Facts["weight"]) < Array.IndexOf(Weights, was.Facts["weight"]))
                {
                    court.Refuse(law, was.Name, $"had the weight {was.Facts["weight"]} at the trusted commit, and has '{now.Facts["weight"]}' now");
                }

                continue;
            }

            var moves = court.Now.Kinds.First(kind => kind.Kind == was.Kind).Moves;
            var changed = was.Parts.Where(part => now.Parts.GetValueOrDefault(part.Key) != part.Value && !HasMoved(court, was, now, part.Key, moves)).Select(part => part.Key).ToList();
            if (changed.Count == 0)
            {
                continue;
            }

            var held = law.Form switch
            {
                "words" => false,
                "decision" => court.Now.Edges.Any(edge => (edge.From == number && decided.Contains(edge.To)) || (edge.To == number && decided.Contains(edge.From))),
                "not-higher" => changed.All(part => double.Parse(now.Parts[part], System.Globalization.CultureInfo.InvariantCulture) <= double.Parse(was.Parts[part], System.Globalization.CultureInfo.InvariantCulture)),
                _ => throw new FormatException($"laws.json gives {law.Id} the form '{law.Form}', which the method same has not"),
            };
            if (!held)
            {
                court.Refuse(law, was.Name, $"has another {string.Join(", ", changed)} than at the trusted commit{(law.Form == "decision" ? ", and no new decision is linked with it" : "")}");
            }
        }
    }

    /// <summary>The approved decisions that are new since the trusted commit: not there then, or only a candidate.</summary>
    public static IEnumerable<Node> NewDecisions(Court court) =>
        court.Now.Nodes.Where(node => node.Kind == "decision" && node.Facts["state"] == "approved"
            && (!court.Was.Numbers.TryGetValue(node.Name, out var was) || court.Was.Nodes[was].Facts["state"] == "candidate"));

    /// <summary>
    /// An answer goes where a link comes in its place. It comes back only where every place the link led to is gone: as long as
    /// one is there, it is the answer, and other words in the row would be another decision.
    /// </summary>
    private static bool HasMoved(Court court, Node was, Node now, string part, IReadOnlyDictionary<string, string> moves)
    {
        if (!moves.TryGetValue(part, out var to))
        {
            return false;
        }

        static bool IsEmpty(Node node, string part) => node.Parts.GetValueOrDefault(part) is null or "\"\"" or "";
        if (IsEmpty(now, part))
        {
            return now.Facts[to] == "some" && was.Facts[to] == "";
        }

        var number = court.Was.Numbers[was.Name];
        return IsEmpty(was, part) && was.Facts[to] == "some" && now.Facts[to] == ""
            && !court.Was.Edges.Any(edge => edge.From == number && edge.Label == $"{was.Kind}.{to}" && court.Now.Known.Contains(court.Was.Nodes[edge.To].Name));
    }

    private static void Waiting(Court court, LawRow law)
    {
        var lines = court.LookedAt(law);
        var reasons = court.Was.Nodes.Where(node => node.Kind == "waiting-line").Select(node => node.Parts["reason"]).ToHashSet(StringComparer.Ordinal);
        foreach (var line in lines.Select(number => court.Now.Nodes[number]))
        {
            if (line.Parts["reason"].Trim('"', ' ').Length == 0 || line.Parts["item"].Trim('"', ' ').Length == 0)
            {
                court.Refuse(law, line.Name, "waits without a reason or an item");
            }
            else if (court.Compares && court.IsFresh(line.Name) && reasons.Contains(line.Parts["reason"]))
            {
                court.Refuse(law, line.Name, "is new under a reason that was there before: write its own reason");
            }
        }
    }
}
