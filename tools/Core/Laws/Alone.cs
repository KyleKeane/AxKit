using Core.Read;

namespace Core.Laws;

/// <summary>
/// The method "alone": the core is one piece. Every node is joined with the node that has the most links, in whichever
/// direction the links go; a node with none, and a few that know only each other, are not.
/// The form names a kind that is left out, since another law asks for its place.
/// </summary>
public static class Alone
{
    public static void Judge(Court court, LawRow law)
    {
        var graph = court.Now;
        if (graph.Edges.Count == 0)
        {
            court.Refuse(law, "the whole core", "has no link at all");
            return;
        }

        var both = new Web(graph.Nodes.Count, [.. graph.Edges.Select(edge => edge.From), .. graph.Edges.Select(edge => edge.To)],
            [.. graph.Edges.Select(edge => edge.To), .. graph.Edges.Select(edge => edge.From)]);
        var middle = Enumerable.Range(0, graph.Nodes.Count).MaxBy(number => both.Next(number).Length);
        var goal = new bool[graph.Nodes.Count];
        goal[middle] = true;
        var looked = Enumerable.Range(0, graph.Nodes.Count).Where(number => number != middle && graph.Nodes[number].Kind != law.Form).ToList();
        court.Look(law, looked.Count);

        // One walk from the middle says who is joined with it. What is not is proven by the set it is closed in.
        var joined = Reach.Search(both, middle, new bool[graph.Nodes.Count]).Evidence;
        court.Prove(law, Proof.IsClosed(both, middle, goal, joined, -1));
        var isJoined = new bool[graph.Nodes.Count];
        foreach (var number in joined)
        {
            isJoined[number] = true;
        }

        foreach (var number in looked)
        {
            if (isJoined[number])
            {
                continue;
            }

            var (_, set) = Reach.Search(both, number, goal);
            court.Prove(law, Proof.IsClosed(both, number, goal, set, -1));
            court.Refuse(law, graph.Nodes[number].Name, set.Length == 1 ? "stands alone" : $"is joined with these alone: {court.Names(set)}");
        }
    }
}
