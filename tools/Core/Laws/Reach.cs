using Core.Read;

namespace Core.Laws;

/// <summary>
/// The method "reach": every node the law looks at comes to one of the kinds it names, along the links it names. The walk is
/// of everything that can be reached. Its evidence is the path, or the closed set that no link leaves.
/// </summary>
public static class Reach
{
    /// <summary>
    /// From a start to the nearest goal: whether there is one, and the path to it, or else every node that can be reached. The
    /// start is no goal of its own, and <paramref name="without"/> is walked around.
    /// </summary>
    public static (bool Found, int[] Evidence) Search(Web web, int start, bool[] goal, int without = -1)
    {
        var before = new Dictionary<int, int> { [start] = -1 };
        var toWalk = new Queue<int>([start]);
        while (toWalk.TryDequeue(out var at))
        {
            foreach (var next in web.Next(at))
            {
                if (next == without || !before.TryAdd(next, at))
                {
                    continue;
                }

                if (goal[next])
                {
                    var path = new List<int>();
                    for (var step = next; step >= 0; step = before[step])
                    {
                        path.Insert(0, step);
                    }

                    return (true, [.. path]);
                }

                toWalk.Enqueue(next);
            }
        }

        return (false, [.. before.Keys]);
    }

    public static void Judge(Court court, LawRow law)
    {
        var web = court.WebOf(law.Via);
        var goal = court.Now.Nodes.Select(node => law.To.Contains(node.Kind) && node.Is(law.ToWhere)).ToArray();
        foreach (var number in court.LookedAt(law))
        {
            var (found, evidence) = Search(web, number, goal);
            court.Prove(law, found ? Proof.IsPath(web, number, goal, evidence) : Proof.IsClosed(web, number, goal, evidence, -1));
            if (!found)
            {
                court.Refuse(law, court.Now.Nodes[number].Name, $"comes to no {string.Join(", ", law.To)}; what it comes to: {court.Names(evidence)}");
            }
        }
    }
}
