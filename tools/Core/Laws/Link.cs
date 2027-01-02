using Core.Read;

namespace Core.Laws;

/// <summary>
/// The method "link": every link leads to something that is there ("ends"), is named back where kinds.json says so ("back"),
/// goes the way the map allows between two places ("way"), or joins two that are both there or both planned,
/// but for the one page of a planned app ("state"). The
/// forms of the names of folders are in <see cref="Names"/>.
/// </summary>
public static class Link
{
    public static void Judge(Court court, LawRow law)
    {
        var nodes = court.Now.Nodes;
        var looked = court.LookedAt(law).ToHashSet();
        switch (law.Form)
        {
            case "ends":
                foreach (var broken in court.Now.Broken.Where(one => looked.Contains(one.From)))
                {
                    // Looked for again by every name of every node, apart from the reading's own index.
                    court.Prove(law, !nodes.Any(node => node.Always && broken.Said.Link.To.Contains(node.Kind)
                        && broken.Said.Words.Any(words => words == node.Id || node.Called.Contains(words))));
                    court.Refuse(law, $"{nodes[broken.From].Name} > {broken.Said.Words[0]}", $"{broken.Label} names what is no {string.Join(", ", broken.Said.Link.To)}");
                }

                break;
            case "back":
                var has = court.Now.Edges.Select(edge => (edge.From, edge.To)).ToHashSet();
                foreach (var edge in court.Now.Edges.Where(edge => looked.Contains(edge.From) && IsNamedBack(court.Now, edge) && !has.Contains((edge.To, edge.From))))
                {
                    court.Prove(law, !court.Now.Edges.Any(other => other.From == edge.To && other.To == edge.From));
                    court.Refuse(law, $"{nodes[edge.From].Name} > {nodes[edge.To].Name}", $"{edge.Label} names it, and it does not name it back");
                }

                break;
            case "way":
                foreach (var edge in court.Now.Edges.Where(edge => looked.Contains(edge.From) && law.Via.Contains(edge.Label)))
                {
                    var (from, to) = (PlaceOf(court.Now, nodes[edge.From]), PlaceOf(court.Now, nodes[edge.To]));
                    if (from != to && !(from >= 0 && to >= 0 && court.Now.Edges.Any(allowed => allowed.From == from && allowed.To == to && allowed.Label == "place.mayRefer")))
                    {
                        court.Refuse(law, $"{nodes[edge.From].Name} > {nodes[edge.To].Name}",
                            $"{(from < 0 ? "no place" : nodes[from].Id)} refers to {(to < 0 ? "no place" : nodes[to].Id)}, and the map does not allow it");
                    }
                }

                break;
            case "state":
                foreach (var edge in court.Now.Edges.Where(edge => looked.Contains(edge.From) && law.Via.Contains(edge.Label)))
                {
                    var (from, to) = (nodes[edge.From], nodes[edge.To]);
                    if (from.Facts["state"] != to.Facts["state"] && !(from.Facts["state"] == "planned" && to.Id == from.Facts["page"]))
                    {
                        court.Refuse(law, $"{from.Name} > {to.Name}", from.Facts["state"] == "planned" ? "is planned, and this is there" : "is being built, and this is not there");
                    }
                }

                foreach (var app in looked.Select(number => nodes[number]))
                {
                    foreach (var file in app.Facts["others"].Split('\n', StringSplitOptions.RemoveEmptyEntries))
                    {
                        court.Refuse(law, $"{app.Name} > {file}", "is planned, and its one page is the only file it may have");
                    }
                }

                break;
            case "once" or "ending" or "dot":
                Names.Judge(court, law);
                break;
            default:
                throw new FormatException($"laws.json gives {law.Id} the form '{law.Form}', which the method link has not");
        }
    }

    private static bool IsNamedBack(Graph graph, Edge edge)
    {
        var dot = edge.Label.IndexOf('.');
        return graph.Kinds.First(kind => kind.Kind == edge.Label[..dot]).Links.Any(link => link.Member == edge.Label[(dot + 1)..] && link.Back.Contains(graph.Nodes[edge.To].Kind));
    }

    /// <summary>The place a thing stands in: the longest path of the map that is its file or holds it. A place stands in itself.</summary>
    private static int PlaceOf(Graph graph, Node node)
    {
        var path = node.Kind == "place" ? node.Id : node.File;
        var best = -1;
        for (var number = 0; number < graph.Nodes.Count; number++)
        {
            var place = graph.Nodes[number];
            if (place.Kind == "place" && (path == place.Id || path.StartsWith(place.Id + "/", StringComparison.Ordinal)) && (best < 0 || place.Id.Length > graph.Nodes[best].Id.Length))
            {
                best = number;
            }
        }

        return best;
    }
}
