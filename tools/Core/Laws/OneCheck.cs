using Core.Read;

namespace Core.Laws;

/// <summary>
/// The method "one-check": nothing hangs on one check alone. For each node each check it comes to is taken out in turn and
/// the walk made again; a flow through the checks, one unit each, is computed beside it, and the two must agree: a node
/// hangs on one check exactly when the greatest flow is one. What comes to no check at all is another law's.
/// </summary>
public static class OneCheck
{
    /// <summary>The one check a start hangs on, or -1 where there are two or none.</summary>
    public static int ByTakingOut(Web web, int start, bool[] isCheck)
    {
        var (found, path) = Reach.Search(web, start, isCheck);
        if (!found)
        {
            return -1;
        }

        // Only a check on this path can be the one: taking out any other leaves the path.
        foreach (var check in path.Where(node => node != start && isCheck[node]))
        {
            if (!Reach.Search(web, start, isCheck, check).Found)
            {
                return check;
            }
        }

        return -1;
    }

    /// <summary>
    /// The greatest flow from a start to the checks, counted no further than two. Each node but the start is two, its way in
    /// (2n) and its way out (2n + 1); a check lets one unit through to the end, or on to what it leads to.
    /// </summary>
    public static int ByFlow(Web web, int start, bool[] isCheck)
    {
        var used = new Dictionary<(int From, int To), int>();
        var end = 2 * web.Count;
        int Room(int from, int to, int most) => most - used.GetValueOrDefault((from, to));
        for (var flow = 0; ; flow++)
        {
            if (flow == 2)
            {
                return 2;
            }

            var source = (2 * start) + 1;
            var before = new Dictionary<int, int> { [source] = -1 };
            var toWalk = new Queue<int>([source]);
            while (!before.ContainsKey(end) && toWalk.TryDequeue(out var at))
            {
                var node = at / 2;
                var ways = new List<(int To, int Most)>();
                if (at % 2 == 0)
                {
                    ways.Add((at + 1, isCheck[node] ? 1 : int.MaxValue));
                }
                else
                {
                    ways.AddRange(web.Next(node).Where(next => next != start).Select(next => (2 * next, int.MaxValue)));
                    if (isCheck[node] && node != start)
                    {
                        ways.Add((end, 1));
                    }
                }

                // A way back along what flows already.
                ways.AddRange(used.Where(one => one.Key.To == at && one.Value > 0).Select(one => (one.Key.From, int.MinValue)));
                foreach (var (to, most) in ways)
                {
                    if ((most == int.MinValue || Room(at, to, most) > 0) && before.TryAdd(to, at))
                    {
                        toWalk.Enqueue(to);
                    }
                }
            }

            if (!before.ContainsKey(end))
            {
                return flow;
            }

            for (var to = end; before[to] >= 0; to = before[to])
            {
                var from = before[to];
                if (used.GetValueOrDefault((to, from)) > 0)
                {
                    used[(to, from)]--;
                }
                else
                {
                    used[(from, to)] = used.GetValueOrDefault((from, to)) + 1;
                }
            }
        }
    }

    public static void Judge(Court court, LawRow law)
    {
        var web = court.WebOf(law.Via);
        var nodes = court.Now.Nodes;
        var isCheck = nodes.Select(node => law.To.Contains(node.Kind)).ToArray();
        // A kind the law only names hangs where a rule it stands on hangs, which is refused or waits for itself.
        var named = law.Form.Split(' ');
        var lead = new List<(int Node, int Check)>();
        var follow = new List<(int Node, int Check)>();
        foreach (var number in court.LookedAt(law))
        {
            var check = ByTakingOut(web, number, isCheck);
            var flow = ByFlow(web, number, isCheck);
            if (check < 0)
            {
                // Two checks, each found with the other taken out, or none at all.
                var (found, path) = Reach.Search(web, number, isCheck);
                if (!found)
                {
                    court.Unchecked.Add(nodes[number].Name);
                }

                var second = found ? Reach.Search(web, number, isCheck, path[^1]) : default;
                court.Prove(law, found
                    ? flow == 2 && Proof.IsPath(web, number, isCheck, path) && second.Found && !second.Evidence.Contains(path[^1]) && Proof.IsPath(web, number, isCheck, second.Evidence)
                    : flow == 0 && Proof.IsClosed(web, number, isCheck, path, -1));
                continue;
            }

            var (_, left) = Reach.Search(web, number, isCheck, check);
            court.Prove(law, flow == 1 && Proof.IsPath(web, number, isCheck, Reach.Search(web, number, isCheck).Evidence) && Proof.IsClosed(web, number, isCheck, left, check));
            court.Hangs(nodes[check].Name, nodes[number].Name);
            (named.Contains(nodes[number].Kind) ? follow : lead).Add((number, check));
        }

        foreach (var (number, check) in lead.Concat(follow.Where(one => !lead.Any(rule => rule.Check == one.Check))))
        {
            court.Refuse(law, nodes[number].Name, $"hangs on one check alone: {nodes[check].Name}");
        }
    }
}
