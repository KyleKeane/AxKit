using Core.Read;

namespace Core.Laws;

/// <summary>
/// The method "circle": no way along the links comes back to where it began. Found by the strongly connected components
/// (Tarjan's method, without recursion). Its evidence is one circle, or an order of all nodes in which every link goes forward.
/// </summary>
public static class Circle
{
    public static (bool Has, int[] Evidence) Find(Web web)
    {
        var circles = All(web);

        // Each component was closed after all it leads to, so the order is theirs turned round.
        return circles.Count > 0 ? (true, circles[0].Circle) : (false, [.. Components(web).Select(component => component[0]).Reverse()]);
    }

    /// <summary>Every knot of nodes that lead to each other: one circle of it, and how many nodes it has in all.</summary>
    public static List<(int[] Circle, int Nodes)> All(Web web) => [.. Components(web)
        .Where(component => component.Length > 1 || web.Next(component[0]).Contains(component[0]))
        .Select(component => (One(web, component), component.Length))];

    /// <summary>A shortest circle through the first node of a component: from it, inside the component, back to it.</summary>
    private static int[] One(Web web, int[] component)
    {
        var start = component.Min();
        var inside = component.ToHashSet();
        var before = new Dictionary<int, int>();
        var toWalk = new Queue<int>([start]);
        while (toWalk.TryDequeue(out var at))
        {
            foreach (var next in web.Next(at).Where(inside.Contains))
            {
                if (next == start)
                {
                    var circle = new List<int> { at };
                    while (circle[0] != start)
                    {
                        circle.Insert(0, before[circle[0]]);
                    }

                    return [.. circle];
                }

                if (before.TryAdd(next, at))
                {
                    toWalk.Enqueue(next);
                }
            }
        }

        throw new InvalidOperationException("a component of several nodes has no circle");
    }

    private static List<int[]> Components(Web web)
    {
        var components = new List<int[]>();
        var index = Enumerable.Repeat(-1, web.Count).ToArray();
        var low = new int[web.Count];
        var onStack = new bool[web.Count];
        var stack = new Stack<int>();
        var next = 0;
        for (var root = 0; root < web.Count; root++)
        {
            if (index[root] >= 0)
            {
                continue;
            }

            var calls = new Stack<(int Node, int At)>([(root, 0)]);
            while (calls.TryPop(out var call))
            {
                var (node, at) = call;
                if (at == 0)
                {
                    index[node] = low[node] = next++;
                    stack.Push(node);
                    onStack[node] = true;
                }
                else
                {
                    low[node] = Math.Min(low[node], low[web.Next(node)[at - 1]]);
                }

                while (at < web.Next(node).Length && index[web.Next(node)[at]] >= 0)
                {
                    if (onStack[web.Next(node)[at]])
                    {
                        low[node] = Math.Min(low[node], index[web.Next(node)[at]]);
                    }

                    at++;
                }

                if (at < web.Next(node).Length)
                {
                    calls.Push((node, at + 1));
                    calls.Push((web.Next(node)[at], 0));
                    continue;
                }

                if (low[node] != index[node])
                {
                    continue;
                }

                var component = new List<int>();
                do
                {
                    component.Add(stack.Pop());
                    onStack[component[^1]] = false;
                }
                while (component[^1] != node);
                components.Add([.. component]);
            }
        }

        return components;
    }

    public static void Judge(Court court, LawRow law)
    {
        var web = court.WebOf(law.Via);
        court.Look(law, web.Count);
        var circles = All(web);
        if (circles.Count == 0)
        {
            court.Prove(law, Proof.IsOrder(web, Find(web).Evidence));
        }

        foreach (var (circle, nodes) in circles)
        {
            court.Prove(law, Proof.IsCircle(web, circle));
            court.Refuse(law, court.Now.Nodes[circle[0]].Name, $"stands in a circle: {court.Names(circle)}, and back{(nodes > circle.Length ? $"; {nodes - circle.Length} more lead to it and from it" : "")}");
        }
    }
}
