using Core.Laws;

namespace Core;

/// <summary>
/// The second checker, small enough to be read whole. It is given the bare graph, what was claimed and the evidence for it,
/// and says whether the evidence proves the claim. It walks nothing and searches nothing, and it shares no line with the
/// methods it checks: each answer is a look at every edge, once.
/// </summary>
public static class Proof
{
    /// <summary>A path: it begins at the start, each step is an edge, and it ends at a goal.</summary>
    public static bool IsPath(Web web, int start, bool[] goal, int[] path)
    {
        if (path.Length < 2 || path[0] != start || !goal[path[^1]])
        {
            return false;
        }

        for (var step = 1; step < path.Length; step++)
        {
            if (!HasEdge(web, path[step - 1], path[step]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>A closed set: the start is in it, no goal but the start is, and no edge leaves it but into the node taken out.</summary>
    public static bool IsClosed(Web web, int start, bool[] goal, int[] set, int without)
    {
        var inside = new bool[web.Count];
        foreach (var node in set)
        {
            inside[node] = true;
        }

        if (!inside[start] || set.Any(node => (goal[node] && node != start) || node == without))
        {
            return false;
        }

        for (var edge = 0; edge < web.From.Length; edge++)
        {
            if (inside[web.From[edge]] && !inside[web.To[edge]] && web.To[edge] != without)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>An order: every node stands in it once, and every edge goes forward in it. Then there is no circle.</summary>
    public static bool IsOrder(Web web, int[] order)
    {
        var place = Enumerable.Repeat(-1, web.Count).ToArray();
        for (var at = 0; at < order.Length; at++)
        {
            if (place[order[at]] >= 0)
            {
                return false;
            }

            place[order[at]] = at;
        }

        for (var edge = 0; edge < web.From.Length; edge++)
        {
            if (place[web.From[edge]] >= place[web.To[edge]])
            {
                return false;
            }
        }

        return order.Length == web.Count;
    }

    /// <summary>A circle: each step is an edge, and so is the one from the last back to the first.</summary>
    public static bool IsCircle(Web web, int[] circle)
    {
        for (var at = 0; at < circle.Length; at++)
        {
            if (!HasEdge(web, circle[at], circle[(at + 1) % circle.Length]))
            {
                return false;
            }
        }

        return circle.Length > 0;
    }

    private static bool HasEdge(Web web, int from, int to)
    {
        for (var edge = 0; edge < web.From.Length; edge++)
        {
            if (web.From[edge] == from && web.To[edge] == to)
            {
                return true;
            }
        }

        return false;
    }
}
